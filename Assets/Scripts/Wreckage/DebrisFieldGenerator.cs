using UnityEngine;
using System.Collections.Generic;
using System.Numerics;
using EditorAttributes;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

public class DebrisFieldGenerator : MonoBehaviour
{
    public List<DebrisFieldBlueprintSO> allBlueprints;
    
    public GameObject GenerateField(Vector3 position)
    {
        var blueprint = PickWeighted(allBlueprints, b => b.spawnWeight);
        if (blueprint == null) return null;

        var container = new GameObject($"Wreckage_{blueprint.fieldName}");
        container.tag = "RareField";
        container.layer = LayerMask.NameToLayer("WreckageUI");
        container.transform.position = position;
        SphereCollider containerCollider = container.AddComponent<SphereCollider>();
        containerCollider.isTrigger = true;
        containerCollider.radius = 100;
        

        int pieceCount = Random.Range(blueprint.minPieces, blueprint.maxPieces + 1);
        for (int i = 0; i < pieceCount; i++)
        {
            bool spawnNeutral = Random.value <= blueprint.neutralRatio;

            if (spawnNeutral && blueprint.neutralPieces.Count > 0)
            {
                var neutral = PickWeighted(blueprint.neutralPieces, n => n.weight);
                SpawnDebris(neutral.prefab, neutral.scaleVariation, container.transform, position);
            }
            else if (blueprint.wreckComponents.Count > 0)
            {
                var comp = PickWeighted(blueprint.wreckComponents, c => c.weight);
                SpawnDebris(comp.prefab, comp.scaleVariation, container.transform, position);
            }
        }

        return container;
    }

    private void SpawnDebris(GameObject prefab, Vector2 scaleVar, Transform parent, Vector3 center)
    {
        Vector3 randomPos = center + Random.insideUnitSphere * Random.Range(5f, 15f);
        var obj = Instantiate(prefab, randomPos, Random.rotation, parent);
        obj.transform.localScale *= Random.Range(scaleVar.x, scaleVar.y);
    }


    private T PickWeighted<T>(List<T> list, System.Func<T, float> weightSelector)
    {
        float total = 0f;
        foreach (var item in list) total += weightSelector(item);

        float r = Random.Range(0f, total);
        foreach (var item in list)
        {
            float w = weightSelector(item);
            if (r < w) return item;
            r -= w;
        }
        return default;
    }
}