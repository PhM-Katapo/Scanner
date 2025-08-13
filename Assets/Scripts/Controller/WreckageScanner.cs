using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class WreckageScanner : MonoBehaviour
{
    [Header("Scan Settings")]
    public float scanRange = 1000f; // portée du scanner
    public LayerMask wreckageLayer; // layer des Wreckages
    public float timeBeforeRemove;

    [Header("UI Settings")]
    public Canvas mainCanvas; // Canvas en Screen Space
    public GameObject indicatorPrefab; // Prefab avec Image + TMP_Text

    private List<GameObject> currentIndicators = new List<GameObject>();
    private List<Transform> currentTargets = new List<Transform>();
    private Camera mainCam;
    private Controls _controls;
    private float currentTime = 0;

    void Awake()
    {
        mainCam = Camera.main;
        _controls = new Controls();
    }

    void OnEnable()
    {
        _controls.PlayerActions.Enable();
        _controls.PlayerActions.Scan.performed += ScanForWreckages;
    }

    private void OnDisable()
    {
        _controls.PlayerActions.Scan.performed -= ScanForWreckages;
        _controls.PlayerActions.Disable();
    }

    void Update()
    {
        UpdateIndicators();

        if (currentTime < timeBeforeRemove)
        {
            currentTime += Time.deltaTime;
        }
        else
        {
            foreach (var ind in currentIndicators)
            {
                Destroy(ind);
            }
            currentIndicators.Clear();
            currentTargets.Clear();
        }
    }

    void ScanForWreckages(InputAction.CallbackContext context)
    {
        // On nettoie les anciens indicateurs
        foreach (var ind in currentIndicators)
        {
            Destroy(ind);
        }
        currentIndicators.Clear();
        currentTargets.Clear();
        currentTime = 0f;

        // Trouver tous les wreckages dans la range
        Collider[] hits = Physics.OverlapSphere(transform.position, scanRange, wreckageLayer);

        foreach (var hit in hits)
        {
            Transform target = hit.transform;
            currentTargets.Add(target);
            
            Debug.Log("Found a Wreckage");

            // Créer un nouvel indicateur UI
            GameObject newInd = Instantiate(indicatorPrefab, mainCanvas.transform);
            currentIndicators.Add(newInd);
        }
    }

    void UpdateIndicators()
    {
        for (int i = 0; i < currentTargets.Count; i++)
        {
            if (currentTargets[i] == null)
                continue;
            
            Vector3 screenPos = mainCam.WorldToScreenPoint(currentTargets[i].position);
            Vector3 dirToTarget = (currentTargets[i].position - mainCam.transform.position).normalized;
            bool isInFront = Vector3.Dot(mainCam.transform.forward, dirToTarget) > 0;
            
            if (isInFront)
            {
                currentIndicators[i].SetActive(true);
                currentIndicators[i].transform.position = screenPos;

                // Calcul distance
                float dist = Vector3.Distance(transform.position, currentTargets[i].position);

                // Mettre à jour le texte
                TMP_Text textComp = currentIndicators[i].GetComponentInChildren<TMP_Text>();
                if (textComp != null)
                {
                    textComp.text = $"{dist:0} m";
                }
            }
            else
            {
                currentIndicators[i].SetActive(false);
            }
        }
    }
}
