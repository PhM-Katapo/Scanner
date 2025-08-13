using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DebrisFieldBlueprint", menuName = "SpaceGame/Debris Field Blueprint")]
public class DebrisFieldBlueprintSO : ScriptableObject
{
    public string fieldName;

    [Header("Taille et densité")]
    public int minPieces = 5;
    public int maxPieces = 20;

    [Header("Composition")]
    [Range(0f, 1f)] public float neutralRatio = 0.7f; // % de pièces neutres
    public List<NeutralDebrisSO> neutralPieces;
    public List<WreckComponentSO> wreckComponents;

    [Header("SpawnWeight")]
    public float spawnWeight = 1f; // Pondération pour choisir ce blueprint
}

