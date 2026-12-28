using System.Collections.Generic;
using UnityEngine;

public class WorldScroller : MonoBehaviour
{
    [Header("РЎСЃС‹Р»РєРё")]
    public Transform player;
    public GameObject[] chunkPrefabs = new GameObject[6];
    public int[] poolSizes = { 5, 2, 2, 1, 2, 2 };

    [Header("РџРѕС‚РѕРє РјРёСЂР°")]
    public float chunkLength = 32f;
    public float startZ = 48f;
    public float recycleBehind = -48f;
    public float[] spawnWeights = { 30f, 20f, 16f, 16f, 8f, 10f };
    public ChunkKind[] introSequence =
    {
        ChunkKind.Straight,
        ChunkKind.LowBridge,
        ChunkKind.Straight,
        ChunkKind.Wire,
        ChunkKind.Straight,
        ChunkKind.Tunnel,
        ChunkKind.Oncoming,
        ChunkKind.Station,
        ChunkKind.Straight,
        ChunkKind.LowBridge,
        ChunkKind.Wire,
        ChunkKind.Oncoming,
        ChunkKind.Straight,
        ChunkKind.Station
    };

    [Header("РЎРєРѕСЂРѕСЃС‚СЊ СЃРѕСЃС‚Р°РІР°")]
    public float startSpeed = 18f;
    public float maxSpeed = 34f;
    public float stationSpeed = 11f;
    public float acceleration = 3.2f;
    public float braking = 5f;
    public float stationBrakeDistance = 140f;

    private class ActiveChunk
    {
        public ChunkKind kind;
        public GameObject go;
        public OncomingTrainMover oncoming;
        public StationZone station;
    }

    private readonly Queue<GameObject>[] pools = new Queue<GameObject>[6];
    private readonly List<ActiveChunk> activeChunks = new List<ActiveChunk>();
    private readonly List<ChunkKind> recycledKinds = new List<ChunkKind>();
    private readonly List<ChunkKind> plannedKinds = new List<ChunkKind>();

    private System.Random random;
    private float speed;
    private float distanceMeters;
    private float nextSpawnZ;
    private float turnIntensity;
    private float gustIntensity;
    private int spawnCounter;
    private int stationCooldown;
    private int lastKind = -1;
    private float lastKindRepeat;
    private bool initialized;
    private bool frozen;

    public float CurrentSpeed { get { return speed; } }
    public float SpeedKmh { get { return speed * 3.6f; } }
    public float SpeedNormalized { get { return maxSpeed > 0.01f ? Mathf.Clamp01(speed / maxSpeed) : 0f; } }
    public float DistanceMeters { get { return distanceMeters; } }
    public float TurnIntensity { get { return turnIntensity; } }
    public float GustIntensity { get { return gustIntensity; } }
    public bool IsFrozen { get { return frozen; } }

    private void Awake()
    {
        speed = startSpeed;
        distanceMeters = 0f;
        random = new System.Random(48271);

        if (poolSizes == null || poolSizes.Length != 6)
        {
            poolSizes = new int[] { 5, 2, 2, 1, 2, 2 };
        }

        if (chunkPrefabs == null || chunkPrefabs.Length != 6)
        {
            GameObject[] resized = new GameObject[6];
            if (chunkPrefabs != null)
            {
                for (int i = 0; i < chunkPrefabs.Length && i < 6; i++)
                {
                    resized[i] = chunkPrefabs[i];
                }
            }

            chunkPrefabs = resized;
        }

        if (spawnWeights == null || spawnWeights.Length != 6)
        {
            spawnWeights = new float[] { 30f, 20f, 16f, 16f, 8f, 10f };
        }

        for (int i = 0; i < 6; i++)
        {
            pools[i] = new Queue<GameObject>();
            GameObject prefab = chunkPrefabs[i];
            int count = Mathf.Max(0, poolSizes[i]);

            if (prefab == null)
            {
                Debug.LogError("WorldScroller: РЅРµ РЅР°Р·РЅР°С‡РµРЅ РїСЂРµС„Р°Р± С‡Р°РЅРєР° " + (ChunkKind)i);
                continue;
            }

            for (int c = 0; c < count; c++)
            {
                GameObject instance = Instantiate(prefab, transform);
                instance.name = prefab.name + "_Pool_" + c;
                instance.SetActive(false);
                pools[i].Enqueue(instance);
            }
        }
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        int totalSlots = 0;
        for (int i = 0; i < 6; i++)
        {
            totalSlots += pools[i].Count;
        }

        nextSpawnZ = startZ;
        for (int i = 0; i < totalSlots; i++)
        {
            SpawnNext(nextSpawnZ);
            nextSpawnZ += chunkLength;
        }

        initialized = true;
    }

    private void Update()
    {
        if (!initialized || frozen)
        {
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Running)
        {
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        bool stationAhead = false;
        for (int i = 0; i < activeChunks.Count; i++)
        {
            ActiveChunk chunk = activeChunks[i];
            if (chunk.station != null)
            {
                float z = chunk.go.transform.localPosition.z;
                if (z > 12f && z < stationBrakeDistance)
                {
                    stationAhead = true;
                    break;
                }
            }
        }

        float targetSpeed = stationAhead ? stationSpeed : maxSpeed;
        float rate = targetSpeed > speed ? acceleration : braking;
        speed = Mathf.MoveTowards(speed, targetSpeed, rate * dt);
        distanceMeters += speed * dt;

        recycledKinds.Clear();
        float step = speed * dt;

        for (int i = activeChunks.Count - 1; i >= 0; i--)
        {
            ActiveChunk chunk = activeChunks[i];
            Vector3 position = chunk.go.transform.localPosition;
            position.z -= step;
            chunk.go.transform.localPosition = position;

            if (position.z < recycleBehind)
            {
                chunk.go.SetActive(false);
                pools[(int)chunk.kind].Enqueue(chunk.go);
                recycledKinds.Add(chunk.kind);
                activeChunks.RemoveAt(i);
            }
        }

        for (int i = 0; i < recycledKinds.Count; i++)
        {
            SpawnNext(nextSpawnZ);
            nextSpawnZ += chunkLength;
        }

        UpdateTurnAndGust(dt);
    }

    private void UpdateTurnAndGust(float dt)
    {
        float perlin = Mathf.PerlinNoise(distanceMeters * 0.0022f, 3.7f);
        float amount = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.56f, 0.76f, perlin));
        float direction = Mathf.PerlinNoise(distanceMeters * 0.0009f, 8.3f) > 0.5f ? 1f : -1f;
        float targetTurn = amount * direction;
        turnIntensity = Mathf.MoveTowards(turnIntensity, targetTurn, dt * 1.3f);

        float gustNoise = Mathf.PerlinNoise(distanceMeters * 0.011f, 5.1f);
        float targetGust = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.64f, 0.84f, gustNoise));

        if (player != null)
        {
            float playerZ = player.position.z;
            for (int i = 0; i < activeChunks.Count; i++)
            {
                OncomingTrainMover mover = activeChunks[i].oncoming;
                if (mover == null || !mover.gameObject.activeInHierarchy)
                {
                    continue;
                }

                float trainZ = mover.transform.position.z;
                float dz = Mathf.Abs(trainZ - playerZ);
                if (dz < 20f)
                {
                    targetGust += (1f - dz / 20f) * 0.9f;
                }
            }
        }

        gustIntensity = Mathf.MoveTowards(gustIntensity, Mathf.Clamp01(targetGust), dt * 1.8f);
    }

    private ChunkKind ChooseNextKind()
    {
        if (introSequence != null && spawnCounter < introSequence.Length)
        {
            ChunkKind introKind = introSequence[spawnCounter];
            if (PoolAvailable(introKind))
            {
                RegisterChosenKind(introKind);
                return introKind;
            }
        }

        float totalWeight = 0f;
        for (int i = 0; i < 6; i++)
        {
            if (!PoolAvailable((ChunkKind)i))
            {
                continue;
            }

            totalWeight += GetWeight(i);
        }

        if (totalWeight <= 0f)
        {
            for (int i = 0; i < 6; i++)
            {
                if (PoolAvailable((ChunkKind)i))
                {
                    ChunkKind fallback = (ChunkKind)i;
                    RegisterChosenKind(fallback);
                    return fallback;
                }
            }

            return ChunkKind.Straight;
        }

        float roll = (float)random.NextDouble() * totalWeight;
        for (int i = 0; i < 6; i++)
        {
            if (!PoolAvailable((ChunkKind)i))
            {
                continue;
            }

            float weight = GetWeight(i);
            if (roll <= weight)
            {
                ChunkKind chosen = (ChunkKind)i;
                RegisterChosenKind(chosen);
                return chosen;
            }

            roll -= weight;
        }

        ChunkKind last = ChunkKind.Straight;
        RegisterChosenKind(last);
        return last;
    }

    private float GetWeight(int kindIndex)
    {
        float weight = spawnWeights[kindIndex];

        if (kindIndex == (int)ChunkKind.Station && stationCooldown > 0)
        {
            return 0f;
        }

        if (kindIndex == lastKind && lastKindRepeat > 0)
        {
            weight = 0f;
        }
        else if (kindIndex == lastKind)
        {
            weight *= 0.25f;
        }

        return Mathf.Max(0f, weight);
    }

    private void RegisterChosenKind(ChunkKind kind)
    {
        int index = (int)kind;

        if (index == lastKind)
        {
            lastKindRepeat++;
        }
        else
        {
            lastKind = index;
            lastKindRepeat = 0;
        }

        if (kind == ChunkKind.Station)
        {
            stationCooldown = 3;
        }
        else if (stationCooldown > 0)
        {
            stationCooldown--;
        }
    }

    private bool PoolAvailable(ChunkKind kind)
    {
        Queue<GameObject> pool = pools[(int)kind];
        return pool != null && pool.Count > 0;
    }

    private void SpawnNext(float z)
    {
        ChunkKind kind = ChooseNextKind();
        if (!PoolAvailable(kind))
        {
            Debug.LogError("WorldScroller: РїСѓР» С‡Р°РЅРєР° " + kind + " РёСЃС‡РµСЂРїР°РЅ. РЈРІРµР»РёС‡СЊС‚Рµ poolSizes.");
            return;
        }

        GameObject instance = pools[(int)kind].Dequeue();
        instance.transform.localPosition = new Vector3(0f, 0f, z);
        instance.transform.localRotation = Quaternion.identity;
        instance.SetActive(true);

        ActiveChunk chunk = new ActiveChunk();
        chunk.kind = kind;
        chunk.go = instance;
        chunk.oncoming = instance.GetComponentInChildren<OncomingTrainMover>(true);
        chunk.station = instance.GetComponentInChildren<StationZone>(true);
        activeChunks.Add(chunk);
        spawnCounter++;
    }

    public bool TryGetNearestThreat(Vector3 playerPosition, out string label, out float distance, out float severity)
    {
        label = null;
        distance = 0f;
        severity = 0f;
        bool found = false;

        for (int i = 0; i < HazardZone.Active.Count; i++)
        {
            HazardZone hazard = HazardZone.Active[i];
            if (hazard == null || !hazard.isActiveAndEnabled || hazard.zoneCollider == null)
            {
                continue;
            }

            float ahead = hazard.zoneCollider.bounds.center.z - playerPosition.z;
            if (ahead < -4f || ahead > hazard.warningDistance)
            {
                continue;
            }

            float candidateSeverity = 1f - Mathf.Clamp01(ahead / Mathf.Max(1f, hazard.warningDistance));
            if (!found || candidateSeverity > severity)
            {
                found = true;
                severity = candidateSeverity;
                label = hazard.displayName;
                distance = Mathf.Max(0f, ahead);
            }
        }

        return found;
    }

    public void SetFrozen(bool value)
    {
        frozen = value;
    }
}

