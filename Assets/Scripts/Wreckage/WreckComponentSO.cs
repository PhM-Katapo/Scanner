using UnityEngine;

[CreateAssetMenu(fileName = "WreckComponent", menuName = "SpaceGame/Wreck Component")]
public class WreckComponentSO : DebrisSO
{
    [Header("Spécificités gameplay")]
    public bool isFunctional; // Peut être utilisé par le joueur
    public Vector2 scaleVariation = new Vector2(1f, 1f);
}

