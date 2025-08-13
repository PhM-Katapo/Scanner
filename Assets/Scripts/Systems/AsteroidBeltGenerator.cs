using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AsteroidBeltGenerator : MonoBehaviour
{
    [Header("Asteroid Settings")]
    public GameObject[] asteroidPrefabs;
    public int asteroidsPerChunk = 50;
    public float asteroidMinScale = 0.5f;
    public float asteroidMaxScale = 3f;

    [Header("Belt Settings")]
    public Vector3 beltCenter = Vector3.zero;
    public float innerRadius = 500f;
    public float outerRadius = 1000f;
    public float maxExtraWidth = 300f;
    [Range(0f, 1f)] public float edgeVariationStrength = 0.3f;
    public float beltNoiseScale = 0.001f;
    [Space]
    public float beltHeight = 50f;
    public float beltHeightVariation = 10f;
    public float beltHeightNoiseScale = 0.002f;

    [Header("Chunk Streaming")]
    public float chunkSize = 200f;
    public int chunkRenderRadius = 1;
    public int preloadExtraChunks = 1;
    public int unloadDistance = 3; // nombre de chunks au-delà duquel on décharge
    public int seed;

    [Header("Async Settings")]
    public int chunksPerFrame = 1; // combien de chunks à charger par frame
    public bool useCoroutines = true; // désactiver si tu veux du load direct (moins smooth)

    [Header("Rare Gameplay Fields")]
    public DebrisFieldGenerator debrisFieldGenerator;
    [Range(0f, 1f)] public float rareFieldDensity = 0.01f;
    public float rareFieldMinDistance = 500f;

    [Header("Noise Control")]
    public float noiseScale = 0.05f;
    public float rareNoiseScale = 0.005f;

    [Header("Other Parameters")]
    public Transform avatar;

    private Vector3 playerPos;
    private Dictionary<Vector2Int, GameObject> loadedChunks = new Dictionary<Vector2Int, GameObject>();
    private Queue<Vector2Int> chunksToLoad = new Queue<Vector2Int>();

    void Start()
    {
        if (seed == 0)
            seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);

        if (useCoroutines)
            StartCoroutine(ChunkLoaderLoop());
    }

    void Update()
    {
        playerPos = avatar.position;

        // Ajoute les chunks à charger dans la file d'attente
        QueueChunksForLoading();

        // Supprime les chunks trop loin
        UnloadFarChunks();

        // Mode sans coroutine : load direct
        if (!useCoroutines)
            ProcessChunkQueue(chunksPerFrame);
    }

    void QueueChunksForLoading()
    {
        Vector2Int centerChunk = WorldToChunk(playerPos);
        int loadRadius = chunkRenderRadius + preloadExtraChunks;

        for (int x = -loadRadius; x <= loadRadius; x++)
        {
            for (int z = -loadRadius; z <= loadRadius; z++)
            {
                Vector2Int chunkCoord = centerChunk + new Vector2Int(x, z);
                if (!loadedChunks.ContainsKey(chunkCoord) && !chunksToLoad.Contains(chunkCoord))
                {
                    chunksToLoad.Enqueue(chunkCoord);
                }
            }
        }
    }

    void UnloadFarChunks()
    {
        Vector2Int centerChunk = WorldToChunk(playerPos);
        List<Vector2Int> toUnload = new List<Vector2Int>();

        foreach (var kvp in loadedChunks)
        {
            float dist = Vector2Int.Distance(kvp.Key, centerChunk);
            if (dist > unloadDistance)
                toUnload.Add(kvp.Key);
        }

        foreach (var coord in toUnload)
        {
            Destroy(loadedChunks[coord]);
            loadedChunks.Remove(coord);
        }
    }

    IEnumerator ChunkLoaderLoop()
    {
        while (true)
        {
            ProcessChunkQueue(chunksPerFrame);
            yield return null;
        }
    }

    void ProcessChunkQueue(int maxChunks)
    {
        int processed = 0;
        while (chunksToLoad.Count > 0 && processed < maxChunks)
        {
            Vector2Int chunkCoord = chunksToLoad.Dequeue();
            LoadChunk(chunkCoord);
            processed++;
        }
    }

    void LoadChunk(Vector2Int chunkCoord)
    {
        GameObject chunkParent = new GameObject($"Chunk_{chunkCoord.x}_{chunkCoord.y}");
        chunkParent.transform.parent = transform;
        chunkParent.transform.position = ChunkToWorld(chunkCoord);

        GenerateChunkContents(chunkCoord, chunkParent);
        loadedChunks[chunkCoord] = chunkParent;
    }

    void GenerateChunkContents(Vector2Int chunkCoord, GameObject parent)
    {
        Vector3 chunkWorldPos = ChunkToWorld(chunkCoord);
        int chunkSeed = seed + chunkCoord.x * 73856093 ^ chunkCoord.y * 19349663;
        System.Random chunkRng = new System.Random(chunkSeed);

        for (int i = 0; i < asteroidsPerChunk; i++)
        {
            float heightNoise = Mathf.PerlinNoise(
                (chunkWorldPos.x + (float)chunkRng.NextDouble()) * beltHeightNoiseScale,
                (chunkWorldPos.z + (float)chunkRng.NextDouble()) * beltHeightNoiseScale
            ) - 0.5f;
            heightNoise *= 2f;

            float localMaxHeight = beltHeight + heightNoise * beltHeightVariation;

            Vector3 pos = chunkWorldPos + new Vector3(
                (float)chunkRng.NextDouble() * chunkSize,
                ((float)chunkRng.NextDouble() - 0.5f) * localMaxHeight,
                (float)chunkRng.NextDouble() * chunkSize
            );

            float distFromCenter = Vector2.Distance(
                new Vector2(pos.x, pos.z),
                new Vector2(beltCenter.x, beltCenter.z)
            );

            float innerNoise = Mathf.PerlinNoise(pos.x * beltNoiseScale, pos.z * beltNoiseScale) - 0.5f;
            innerNoise *= 2f;
            float variedInner = innerRadius + (innerNoise * edgeVariationStrength * maxExtraWidth);

            float outerNoise = Mathf.PerlinNoise((pos.x + 1000f) * beltNoiseScale, (pos.z + 1000f) * beltNoiseScale) - 0.5f;
            outerNoise *= 2f;
            float variedOuter = outerRadius + (outerNoise * edgeVariationStrength * maxExtraWidth);

            if (variedOuter < variedInner)
                (variedOuter, variedInner) = (variedInner, variedOuter);

            if (distFromCenter < variedInner || distFromCenter > variedOuter)
                continue;

            float density = Mathf.PerlinNoise(pos.x * noiseScale, pos.z * noiseScale);
            if (density > 0.3f)
                SpawnAsteroid(pos, parent, chunkRng);

            float rareNoise = Mathf.PerlinNoise(pos.x * rareNoiseScale, pos.z * rareNoiseScale);
            if (rareNoise > 0.8f && chunkRng.NextDouble() < rareFieldDensity)
            {
                if (!IsRareFieldNearby(pos))
                {
                    var field = debrisFieldGenerator.GenerateField(pos);
                    field.transform.SetParent(parent.transform);
                }
            }
        }
    }

    void SpawnAsteroid(Vector3 pos, GameObject parent, System.Random rng)
    {
        var prefab = asteroidPrefabs[rng.Next(asteroidPrefabs.Length)];
        var asteroid = Instantiate(prefab, pos, Random.rotation, parent.transform);
        asteroid.transform.localScale = Vector3.one *
            Mathf.Lerp(asteroidMinScale, asteroidMaxScale, (float)rng.NextDouble());
    }

    bool IsRareFieldNearby(Vector3 pos)
    {
        foreach (Transform child in transform)
        {
            if (Vector3.Distance(child.position, pos) < rareFieldMinDistance)
                return true;
        }
        return false;
    }

    Vector2Int WorldToChunk(Vector3 pos)
    {
        return new Vector2Int(
            Mathf.FloorToInt(pos.x / chunkSize),
            Mathf.FloorToInt(pos.z / chunkSize)
        );
    }

    Vector3 ChunkToWorld(Vector2Int chunkCoord)
    {
        return new Vector3(chunkCoord.x * chunkSize, 0f, chunkCoord.y * chunkSize);
    }
}
