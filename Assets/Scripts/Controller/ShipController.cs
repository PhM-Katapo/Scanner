using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class ShipController : MonoBehaviour
{
    [Header("Translation")]
    public float acceleration = 40f;
    public float maxSpeed = 60f;
    public float brakeForce = 60f;

    [Header("Rotation")]
    public float rotationSpeed = 12f;
    public float rollSpeed = 20f;
    public float maxPitchYawAngularSpeed = 2f;
    public float maxRollSpeed = 5f;
    public float angularDamping = 8f;
    public float deadZone = 0.05f;
    public AnimationCurve rotationCurve;

    private Controls _controls;
    private Rigidbody _rb;
    private bool _isBraking;

    private void Awake()
    {
        _controls = new Controls();
        _rb = GetComponent<Rigidbody>();
        _rb.maxAngularVelocity = Mathf.Max(maxPitchYawAngularSpeed, maxRollSpeed);
    }

    private void OnEnable()
    {
        _controls.ShipControls.Enable();
        _controls.ShipControls.Brake.performed += ToggleBrake;
        _controls.ShipControls.Brake.canceled += ToggleBrake;
    }

    private void OnDisable()
    {
        _controls.ShipControls.Brake.performed -= ToggleBrake;
        _controls.ShipControls.Brake.canceled -= ToggleBrake;
        _controls.ShipControls.Disable();
    }

    private void FixedUpdate()
    {
        HandleRotation();

        if (_isBraking)
        {
            ApplyBraking();
            DampRotation(); // Optional: brake also stops turning
        }
        else
        {
            ApplyMovement();
        }
    }

    private void ApplyMovement()
    {
        Vector2 move = _controls.ShipControls.Move.ReadValue<Vector2>();
        float vertical = _controls.ShipControls.VerticalMove.ReadValue<float>();

        Vector3 input = new Vector3(move.x, vertical, move.y);
        float speedInInputDir = Vector3.Dot(_rb.linearVelocity, transform.TransformDirection(input.normalized));

        if (speedInInputDir < maxSpeed)
        {
            _rb.AddRelativeForce(input * acceleration, ForceMode.Acceleration);
        }
    }

    private void ApplyBraking()
    {
        if (_rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            Vector3 brakeForceVec = -_rb.linearVelocity.normalized * brakeForce;
            _rb.AddForce(brakeForceVec, ForceMode.Acceleration);
        }
    }

    private void DampRotation()
    {
        _rb.angularVelocity *= 0.9f;
    }

    private void ToggleBrake(InputAction.CallbackContext context)
    {
        _isBraking = !_isBraking;
    }

    private void HandleRotation()
    {
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector2 offset = (mousePos - screenCenter) / screenCenter;
        offset = Vector2.ClampMagnitude(offset, 1f);

        bool isDead = offset.magnitude < deadZone;

        if (isDead)
        {
            offset = Vector2.zero;
        }
        else
        {
            float t = Mathf.InverseLerp(deadZone, 1f, offset.magnitude);
            offset = offset.normalized * rotationCurve.Evaluate(t);
        }

        Vector3 pitchYawInput = new Vector3(-offset.y, offset.x, 0f);
        Vector3 localAngVel = transform.InverseTransformDirection(_rb.angularVelocity);

        Vector3 torque = Vector3.zero;

        // Pitch/Yaw control with angular limits
        if (Mathf.Abs(localAngVel.x) < maxPitchYawAngularSpeed || Mathf.Sign(pitchYawInput.x) != Mathf.Sign(localAngVel.x))
            torque.x = pitchYawInput.x;

        if (Mathf.Abs(localAngVel.y) < maxPitchYawAngularSpeed || Mathf.Sign(pitchYawInput.y) != Mathf.Sign(localAngVel.y))
            torque.y = pitchYawInput.y;

        _rb.AddRelativeTorque(torque * rotationSpeed, ForceMode.Acceleration);

        // Roll control (separate speed cap)
        float rollInput = _controls.ShipControls.Roll.ReadValue<float>();
        if (Mathf.Abs(localAngVel.z) < maxRollSpeed || Mathf.Sign(rollInput) != Mathf.Sign(localAngVel.z))
        {
            _rb.AddRelativeTorque(Vector3.back * rollInput * rollSpeed, ForceMode.Acceleration);
        }
        
        // Auto-stabilize when no input
        if (isDead && Mathf.Abs(rollInput) < 0.01f)
        {
            AutoStabilize();
        }
        
        // Soft kill micro roll velocity if no input and roll is very small
        float rollAngularVelocity = transform.InverseTransformDirection(_rb.angularVelocity).z;
        
        if (Mathf.Abs(rollInput) < 0.01f && Mathf.Abs(rollAngularVelocity) < 0.2f)
        {
            Vector3 rollBrake = Vector3.forward * -rollAngularVelocity * angularDamping * 2f;
            _rb.AddRelativeTorque(rollBrake, ForceMode.Acceleration);
        }
    }

    private void AutoStabilize()
    {
        Vector3 localAngVel = transform.InverseTransformDirection(_rb.angularVelocity);
        Vector3 counterTorque = -localAngVel * angularDamping;
        _rb.AddRelativeTorque(counterTorque, ForceMode.Acceleration);
    }
}
