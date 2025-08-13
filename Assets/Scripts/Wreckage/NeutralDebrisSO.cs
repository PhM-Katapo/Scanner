using UnityEngine;

[CreateAssetMenu(fileName = "NeutralDebris", menuName = "SpaceGame/Neutral Debris")]
public class NeutralDebrisSO : DebrisSO
{
    [Header("Visuel")]
    public Vector2 scaleVariation = new Vector2(1f, 1f);
}

