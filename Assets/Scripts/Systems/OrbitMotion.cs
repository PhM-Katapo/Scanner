using UnityEngine;

public class OrbitMotion : MonoBehaviour
{
    public Transform center;
    public float orbitSpeed = 10f;

    void Update()
    {
        if (center == null) return;
        transform.RotateAround(center.position, Vector3.up, orbitSpeed * Time.deltaTime);
    }
}