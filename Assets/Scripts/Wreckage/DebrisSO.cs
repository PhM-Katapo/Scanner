using UnityEngine;

public abstract class DebrisSO : ScriptableObject
{
    public string displayName;
    public GameObject prefab;

    [Header("Rarity Parameters")] 
    public Rarity rarity;
    public float weight = 1f;
}

public enum Rarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

