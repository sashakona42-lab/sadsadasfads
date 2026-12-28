using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TrainSurfSceneBuilder
{
    private const string RootFolder = "Assets/TrainSurf";
    private const string ModelFolder = RootFolder + "/Models/KenneyTrainKit";
    private const string MaterialFolder = RootFolder + "/Materials";
    private const string PrefabFolder = RootFolder + "/Prefabs/Chunks";
    private const string SceneFolder = RootFolder + "/Scenes";
    private const string ScenePath = SceneFolder + "/TrainSurfPrototype.unity";

    private const float ChunkLength = 32f;
    private const float TrackPieceLength = 16f;
    private const float TrackTopY = 0.4f;
    private const float TrainRoofHeight = 6.732f;
    private const float TrainRoofY = TrackTopY + TrainRoofHeight;
    private const float HazardClearance = 1.12f;
    private const float CarLength = 10.8f;
    private const float LocoLength = 9.6f;
    private const float CarHalfWidth = 2.2f;
    private const float AdjacentTrackX = -5.6f;
    private const float PlayerStandHeight = 1.8f;
    private const float PlayerCrouchHeight = 1.0f;

    private static readonly Color SkyColor = new Color(0.48f, 0.63f, 0.78f, 1f);

    private static Material matKenney;
    private static Material matGround;
    private static Material matBallast;
    private static Material matConcrete;
    private static Material matBridge;
    private static Material matHazardYellow;
    private static Material matMetal;
    private static Material matGrip;
    private static Material matPlatform;
    private static Material matBuildingA;
    private static Material matBuildingB;
    private static Material matBuildingC;
    private static Material matTreeTrunk;
    private static Material matTreeCrown;
    private static Material matStationSign;
    private static Material matWhite;
    private static Material matGuard;
    private static Material matGuardVest;
    private static Material matWire;
    private static Material matParticles;

    private static int layerPlayer;
    private static int layerTrain;
    private static int layerGrip;
    private static int layerHazard;
    private static int layerWorld;

    [MenuItem("Train Surf/1. Build Prototype Scene")]
    public static void BuildPrototypeScene()
    {
        BuildPrototypeSceneInternal(true);
    }

    public static bool BuildPrototypeSceneInternal(bool showDialogs)
    {
        if (showDialogs && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return false;
        }

        ConfigureProjectInternal();

        layerPlayer = LayerMask.NameToLayer("Player");
        layerTrain = LayerMask.NameToLayer("Train");
        layerGrip = LayerMask.NameToLayer("GripPoints");
        layerHazard = LayerMask.NameToLayer("Hazard");
        layerWorld = LayerMask.NameToLayer("World");

        if (layerPlayer < 0 || layerTrain < 0 || layerGrip < 0 || layerHazard < 0 || layerWorld < 0)
        {
            const string layerError = "Не удалось настроить слои Player/Train/GripPoints/Hazard/World. Проверьте Project Settings > Tags and Layers.";
            if (showDialogs)
            {
                EditorUtility.DisplayDialog("Train Surf", layerError, "OK");
            }
            else
            {
                Debug.LogError("Train Surf: " + layerError);
            }

            return false;
        }

        if (!TrainSurfUrpSetup.EnsureUrp())
        {
            Debug.LogWarning("Train Surf: не удалось автоматически создать/назначить URP Asset. Назначьте URP Asset в Project Settings > Graphics вручную.");
        }

        EnsureFolder(PrefabFolder);
        EnsureFolder(SceneFolder);
        BuildMaterials();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Dictionary<ChunkKind, GameObject> chunkPrefabs = BuildChunkPrefabs();

        ConfigureEnvironment();
        BuildStaticWorld();
        BuildTrain();

        GameObject systemsObject = new GameObject("Systems");
        WorldScroller world = systemsObject.AddComponent<WorldScroller>();
        world.chunkPrefabs = new GameObject[]
        {
            chunkPrefabs[ChunkKind.Straight],
            chunkPrefabs[ChunkKind.LowBridge],
            chunkPrefabs[ChunkKind.Tunnel],
            chunkPrefabs[ChunkKind.Wire],
            chunkPrefabs[ChunkKind.Oncoming],
            chunkPrefabs[ChunkKind.Station]
        };
        world.poolSizes = new int[] { 5, 2, 2, 1, 2, 2 };
        world.introSequence = new ChunkKind[]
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
        world.chunkLength = ChunkLength;
        world.startZ = 48f;
        world.recycleBehind = -48f;
        world.startSpeed = 18f;
        world.maxSpeed = 34f;
        world.stationSpeed = 11f;
        world.acceleration = 3.2f;
        world.braking = 5f;
        world.stationBrakeDistance = 140f;

        BuildPlayer(systemsObject, world, out FirstPersonTrainController player, out GripSystem grip, out CameraEffects cameraEffects);
        world.player = player.transform;

        GameManager gameManager = systemsObject.AddComponent<GameManager>();
        gameManager.world = world;
        gameManager.player = player;
        gameManager.grip = grip;
        gameManager.cameraEffects = cameraEffects;
        gameManager.fallKillY = TrackTopY + 1.8f;

        UIManager ui = systemsObject.AddComponent<UIManager>();
        gameManager.ui = ui;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null)
        {
            Debug.LogWarning("Train Surf: в проекте не назначен URP Render Pipeline Asset. Сцена собрана, но материалы URP будут выглядеть некорректно, пока вы не назначите URP Asset в Project Settings > Graphics (или не создадите проект из шаблона 3D (URP)).");
        }

        if (showDialogs)
        {
            EditorUtility.DisplayDialog("Train Surf", "Прототип собран!\n\nСцена: " + ScenePath + "\nНажмите Play. Если в проекте не настроен URP, назначьте URP Asset в Project Settings > Graphics.", "OK");
        }
        else
        {
            Debug.Log("Train Surf: прототип собран. Сцена: " + ScenePath);
        }

        return true;
    }

    [MenuItem("Train Surf/2. Configure Project (Layers, Tags, Input)")]
    public static void ConfigureProjectMenu()
    {
        ConfigureProjectInternal();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Train Surf", "Теги, слои (Player, Train, GripPoints, Hazard, World) и Active Input Handling настроены. Если Unity попросит перезапуск — согласитесь.", "OK");
    }

    private static void ConfigureProjectInternal()
    {
        EnsureTag("GripPoint");
        EnsureTag("Hazard");
        EnsureTag("Station");
        EnsureTag("Patrol");
        EnsureLayer(6, "Player");
        EnsureLayer(7, "Train");
        EnsureLayer(8, "GripPoints");
        EnsureLayer(9, "Hazard");
        EnsureLayer(10, "World");

        Object[] settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (settingsAssets != null && settingsAssets.Length > 0)
        {
            SerializedObject settings = new SerializedObject(settingsAssets[0]);
            SerializedProperty handler = settings.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue == 1)
            {
                handler.intValue = 2;
                settings.ApplyModifiedPropertiesWithoutUndo();
                Debug.LogWarning("Train Surf: Active Input Handling переключён на Both, чтобы работал стандартный Input Manager.");
            }
        }

        AssetDatabase.SaveAssets();
    }

    private static void EnsureTag(string tag)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0)
        {
            return;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
            {
                return;
            }
        }

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureLayer(int index, string layerName)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0)
        {
            return;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        if (layers == null || index >= layers.arraySize)
        {
            return;
        }

        SerializedProperty layer = layers.GetArrayElementAtIndex(index);
        if (layer.stringValue != layerName)
        {
            if (!string.IsNullOrEmpty(layer.stringValue))
            {
                Debug.LogWarning("Train Surf: слой " + index + " ранее назывался '" + layer.stringValue + "' и будет переименован в '" + layerName + "'.");
            }

            layer.stringValue = layerName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
        {
            return;
        }

        string normalized = assetPath.Replace('\\', '/');
        string parent = Path.GetDirectoryName(normalized).Replace('\\', '/');
        string leaf = Path.GetFileName(normalized);

        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, leaf);
    }

    private static void BuildMaterials()
    {
        EnsureFolder(MaterialFolder);

        matKenney = CreateLit("KenneyTrainColor", Color.white, ModelFolder + "/colormap.png", false, 0.05f, 0.35f);
        matGround = CreateLit("Ground", new Color(0.22f, 0.27f, 0.19f, 1f), null, false, 0f, 0.05f);
        matBallast = CreateLit("Ballast", new Color(0.27f, 0.27f, 0.3f, 1f), null, false, 0f, 0.08f);
        matConcrete = CreateLit("Concrete", new Color(0.46f, 0.47f, 0.5f, 1f), null, false, 0f, 0.2f);
        matBridge = CreateLit("Bridge", new Color(0.34f, 0.35f, 0.39f, 1f), null, false, 0.05f, 0.25f);
        matHazardYellow = CreateLit("HazardYellow", new Color(1f, 0.7f, 0.08f, 1f), null, true, 0f, 0.3f);
        matMetal = CreateLit("Metal", new Color(0.18f, 0.21f, 0.26f, 1f), null, false, 0.55f, 0.45f);
        matGrip = CreateLit("GripYellow", new Color(1f, 0.78f, 0.12f, 1f), null, true, 0.2f, 0.4f);
        matPlatform = CreateLit("Platform", new Color(0.52f, 0.5f, 0.46f, 1f), null, false, 0f, 0.18f);
        matBuildingA = CreateLit("BuildingBlue", new Color(0.34f, 0.44f, 0.56f, 1f), null, false, 0f, 0.2f);
        matBuildingB = CreateLit("BuildingWarm", new Color(0.62f, 0.48f, 0.36f, 1f), null, false, 0f, 0.2f);
        matBuildingC = CreateLit("BuildingGray", new Color(0.55f, 0.56f, 0.58f, 1f), null, false, 0f, 0.2f);
        matTreeTrunk = CreateLit("TreeTrunk", new Color(0.3f, 0.21f, 0.14f, 1f), null, false, 0f, 0.1f);
        matTreeCrown = CreateLit("TreeCrown", new Color(0.16f, 0.38f, 0.2f, 1f), null, false, 0f, 0.1f);
        matStationSign = CreateLit("StationSign", new Color(0.08f, 0.32f, 0.62f, 1f), null, true, 0f, 0.3f);
        matWhite = CreateLit("WhitePaint", new Color(0.9f, 0.9f, 0.86f, 1f), null, false, 0f, 0.25f);
        matGuard = CreateLit("GuardUniform", new Color(0.1f, 0.15f, 0.3f, 1f), null, false, 0f, 0.25f);
        matGuardVest = CreateLit("GuardVest", new Color(1f, 0.52f, 0.08f, 1f), null, true, 0f, 0.3f);
        matWire = CreateUnlit("ContactWire", new Color(0.08f, 0.07f, 0.06f, 1f));
        matParticles = CreateParticleMaterial("Sparks");
    }

    private static Material CreateLit(string materialName, Color color, string texturePath, bool emission, float metallic, float smoothness)
    {
        string path = MaterialFolder + "/" + materialName + ".mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);

        if (!string.IsNullOrEmpty(texturePath))
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTexture("_MainTex", texture);
            }
        }

        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Glossiness", smoothness);

        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.35f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material CreateUnlit(string materialName, Color color)
    {
        string path = MaterialFolder + "/" + materialName + ".mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material CreateParticleMaterial(string materialName)
    {
        string path = MaterialFolder + "/" + materialName + ".mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Particles/Standard Unlit");
        }

        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_BaseColor", Color.white);
        material.SetColor("_Color", Color.white);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Dictionary<ChunkKind, GameObject> BuildChunkPrefabs()
    {
        Dictionary<ChunkKind, GameObject> result = new Dictionary<ChunkKind, GameObject>();
        result[ChunkKind.Straight] = BuildChunkPrefab("Chunk_Straight", BuildStraightChunk);
        result[ChunkKind.LowBridge] = BuildChunkPrefab("Chunk_LowBridge", BuildLowBridgeChunk);
        result[ChunkKind.Tunnel] = BuildChunkPrefab("Chunk_Tunnel", BuildTunnelChunk);
        result[ChunkKind.Wire] = BuildChunkPrefab("Chunk_Wire", BuildWireChunk);
        result[ChunkKind.Oncoming] = BuildChunkPrefab("Chunk_Oncoming", BuildOncomingChunk);
        result[ChunkKind.Station] = BuildChunkPrefab("Chunk_Station", BuildStationChunk);
        return result;
    }

    private static GameObject BuildChunkPrefab(string prefabName, System.Action<Transform> builder)
    {
        GameObject root = new GameObject(prefabName);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;
        root.layer = layerWorld;

        builder(root.transform);

        string path = PrefabFolder + "/" + prefabName + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void BuildStraightChunk(Transform root)
    {
        AddChunkBase(root);
        AddBox(root, "TracksideShed", new Vector3(13.8f, 1.8f, -6.5f), new Vector3(4.2f, 3.6f, 5.0f), matBuildingC, false, layerWorld);
        AddBox(root, "TracksideShedRoof", new Vector3(13.8f, 3.8f, -6.5f), new Vector3(4.8f, 0.3f, 5.6f), matMetal, false, layerWorld);
    }

    private static void BuildLowBridgeChunk(Transform root)
    {
        AddChunkBase(root);

        float hazardBottom = TrainRoofY + HazardClearance;
        float deckHeight = 1.3f;
        float deckTop = hazardBottom + deckHeight;
        float deckCenterX = -2.6f;
        float deckWidth = 13.6f;

        AddBox(root, "BridgeDeck", new Vector3(deckCenterX, hazardBottom + deckHeight * 0.5f, 0f), new Vector3(deckWidth, deckHeight, 3.0f), matBridge, false, layerWorld);
        AddBox(root, "BridgeWarnStripLow", new Vector3(deckCenterX, hazardBottom + 0.16f, -1.54f), new Vector3(deckWidth, 0.3f, 0.08f), matHazardYellow, false, layerWorld);
        AddBox(root, "BridgeWarnStripHigh", new Vector3(deckCenterX, hazardBottom + 0.7f, -1.54f), new Vector3(deckWidth, 0.14f, 0.08f), matHazardYellow, false, layerWorld);
        AddBox(root, "BridgeWarnStripBack", new Vector3(deckCenterX, hazardBottom + 0.16f, 1.54f), new Vector3(deckWidth, 0.3f, 0.08f), matHazardYellow, false, layerWorld);

        AddBox(root, "BridgePillarLeft", new Vector3(-9.2f, deckTop * 0.5f, 0f), new Vector3(0.6f, deckTop, 1.8f), matBridge, false, layerWorld);
        AddBox(root, "BridgePillarRight", new Vector3(4.2f, deckTop * 0.5f, 0f), new Vector3(0.6f, deckTop, 1.8f), matBridge, false, layerWorld);
        AddBox(root, "BridgeRailing", new Vector3(deckCenterX, deckTop + 0.55f, -1.35f), new Vector3(deckWidth, 1.1f, 0.12f), matMetal, false, layerWorld);
        AddBox(root, "BridgeRailingTop", new Vector3(deckCenterX, deckTop + 1.12f, -1.35f), new Vector3(deckWidth, 0.14f, 0.22f), matMetal, false, layerWorld);

        AddHazard(root, "Hazard_LowBridge", HazardType.LowBridge, "НИЗКИЙ МОСТ", new Vector3(0f, hazardBottom + 0.4f, 0f), new Vector3(6.4f, 0.8f, 1.8f), 60f, false);
    }

    private static void BuildTunnelChunk(Transform root)
    {
        AddChunkBase(root);

        float hazardBottom = TrainRoofY + HazardClearance;
        float slabHeight = 1.7f;
        float totalTop = hazardBottom + slabHeight;
        float wallHeight = totalTop;

        AddBox(root, "TunnelWallLeft", new Vector3(-8.9f, wallHeight * 0.5f, 0f), new Vector3(1.0f, wallHeight, 4.0f), matConcrete, false, layerWorld);
        AddBox(root, "TunnelWallRight", new Vector3(4.3f, wallHeight * 0.5f, 0f), new Vector3(1.0f, wallHeight, 4.0f), matConcrete, false, layerWorld);
        AddBox(root, "TunnelRoof", new Vector3(-2.3f, hazardBottom + slabHeight * 0.5f, 0f), new Vector3(14.2f, slabHeight, 4.2f), matBridge, false, layerWorld);
        AddBox(root, "TunnelWarnStrip", new Vector3(-2.3f, hazardBottom + 0.2f, -2.14f), new Vector3(12.2f, 0.34f, 0.08f), matHazardYellow, false, layerWorld);
        AddBox(root, "TunnelWarnStripBack", new Vector3(-2.3f, hazardBottom + 0.2f, 2.14f), new Vector3(12.2f, 0.34f, 0.08f), matHazardYellow, false, layerWorld);
        AddBox(root, "TunnelLampLeft", new Vector3(-8.2f, 8.1f, -2.12f), new Vector3(0.4f, 0.25f, 0.1f), matHazardYellow, false, layerWorld);
        AddBox(root, "TunnelLampRight", new Vector3(3.5f, 8.1f, -2.12f), new Vector3(0.4f, 0.25f, 0.1f), matHazardYellow, false, layerWorld);

        AddHazard(root, "Hazard_Tunnel", HazardType.Tunnel, "ТОННЕЛЬ — ПРИГНИТЕСЬ", new Vector3(0f, hazardBottom + 0.55f, 0f), new Vector3(6.6f, 1.1f, 3.6f), 65f, false);
    }

    private static void BuildWireChunk(Transform root)
    {
        AddChunkBase(root);

        AddCylinder(root, "WirePoleLeft", new Vector3(-9.8f, 5.25f, 0f), 0.34f, 10.5f, matMetal, Quaternion.identity);
        AddCylinder(root, "WirePoleRight", new Vector3(4.6f, 4.925f, 0f), 0.34f, 9.85f, matMetal, Quaternion.identity);
        AddBox(root, "WireArmLeft", new Vector3(-9.0f, 10.2f, 0f), new Vector3(1.6f, 0.14f, 0.14f), matMetal, false, layerWorld);
        AddBox(root, "WireArmRight", new Vector3(3.9f, 9.55f, 0f), new Vector3(1.4f, 0.14f, 0.14f), matMetal, false, layerWorld);

        const float wireVertexX = -1.8f;
        const float wireCurvature = 0.030f;
        float minWireY = TrainRoofY + 1.06f;
        float wireLeftX = -10.0f;
        float wireRightX = 4.8f;

        GameObject wireObject = AddEmpty(root, "ContactWire");
        LineRenderer line = wireObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = 33;
        line.startWidth = 0.11f;
        line.endWidth = 0.11f;
        line.sharedMaterial = matWire;
        line.numCapVertices = 2;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        for (int i = 0; i < line.positionCount; i++)
        {
            float t = i / (float)(line.positionCount - 1);
            float x = Mathf.Lerp(wireLeftX, wireRightX, t);
            float dx = x - wireVertexX;
            float y = minWireY + wireCurvature * dx * dx;
            line.SetPosition(i, new Vector3(x, y, 0f));
        }

        AddHazard(root, "Hazard_Wire", HazardType.Wire, "КОНТАКТНЫЙ ПРОВОД", new Vector3(0f, TrainRoofY + 1.355f, 0f), new Vector3(4.8f, 0.55f, 0.55f), 65f, true);
    }

    private static void BuildOncomingChunk(Transform root)
    {
        AddChunkBase(root);

        GameObject train = AddEmpty(root, "OncomingTrain");
        train.transform.localPosition = new Vector3(AdjacentTrackX, TrackTopY, 30f);

        OncomingTrainMover mover = train.AddComponent<OncomingTrainMover>();
        mover.startLocalPosition = train.transform.localPosition;
        mover.endLocalZ = -42f;
        mover.extraSpeed = 24f;

        float visualHeight;
        CreateModelWrapper("Visual", train.transform, Vector3.zero, 180f, "train-electric-city-c", CarLength, matKenney, out visualHeight);

        GameObject hazardObject = AddEmpty(train.transform, "Hazard_OncomingTrain");
        hazardObject.transform.localPosition = new Vector3(0f, 3.85f, 0f);
        hazardObject.tag = "Hazard";
        hazardObject.layer = layerHazard;

        BoxCollider box = hazardObject.AddComponent<BoxCollider>();
        box.size = new Vector3(4.4f, 7.6f, 11.2f);
        box.isTrigger = true;

        HazardZone hazard = hazardObject.AddComponent<HazardZone>();
        hazard.type = HazardType.OncomingTrain;
        hazard.displayName = "ВСТРЕЧНЫЙ ПОЕЗД";
        hazard.zoneCollider = box;
        hazard.warningDistance = 120f;

        AudioSource audio = hazardObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.minDistance = 12f;
        audio.maxDistance = 150f;
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.volume = 0.9f;
        audio.dopplerLevel = 0f;
        hazard.audioSource = audio;
    }

    private static void BuildStationChunk(Transform root)
    {
        AddChunkBase(root);

        const float platformTop = 1.0f;
        float platformCenterX = 6.2f;

        AddBox(root, "Platform", new Vector3(platformCenterX, platformTop * 0.5f, 0f), new Vector3(5.8f, platformTop, 27f), matPlatform, false, layerWorld);
        AddBox(root, "PlatformEdge", new Vector3(3.42f, platformTop + 0.01f, 0f), new Vector3(0.24f, 0.04f, 27f), matHazardYellow, false, layerWorld);

        for (int i = -2; i <= 2; i++)
        {
            AddBox(root, "PlatformMarker_" + i, new Vector3(3.95f, platformTop + 0.012f, i * 5.2f), new Vector3(0.14f, 0.024f, 2.2f), matWhite, false, layerWorld);
        }

        AddBox(root, "PlatformCanopy", new Vector3(7.8f, 4.6f, 0f), new Vector3(3.4f, 0.25f, 24f), matMetal, false, layerWorld);
        AddBox(root, "PlatformBench", new Vector3(7.4f, platformTop + 0.45f, 4.5f), new Vector3(0.7f, 0.9f, 3.4f), matBuildingB, false, layerWorld);
        AddBox(root, "StationSign", new Vector3(8.95f, 3.85f, 0f), new Vector3(0.12f, 0.95f, 5.4f), matStationSign, false, layerWorld);

        float[] columnZ = { -10f, 0f, 10f };
        for (int i = 0; i < columnZ.Length; i++)
        {
            AddCylinder(root, "CanopyColumn_" + i, new Vector3(8.8f, 2.8f, columnZ[i]), 0.28f, 3.6f, matMetal, Quaternion.identity);
            AddBox(root, "CanopyLamp_" + i, new Vector3(7.6f, 4.4f, columnZ[i]), new Vector3(0.8f, 0.12f, 0.35f), matHazardYellow, false, layerWorld);
        }

        Transform guardA = BuildGuard(root, "Guard_A", new Vector3(4.45f, platformTop, -8f));
        Transform guardB = BuildGuard(root, "Guard_B", new Vector3(4.45f, platformTop, 0f));
        Transform guardC = BuildGuard(root, "Guard_C", new Vector3(4.45f, platformTop, 8f));

        StationZone station = root.gameObject.AddComponent<StationZone>();
        station.guards = new Transform[] { guardA, guardB, guardC };
        station.range = 24f;
        station.fovDegrees = 100f;
        station.detectionTime = 0.9f;
        station.decayRate = 0.7f;
        station.crouchHideThreshold = 0.6f;
    }

    private static Transform BuildGuard(Transform parent, string guardName, Vector3 localPosition)
    {
        GameObject guard = AddEmpty(parent, guardName);
        guard.transform.localPosition = localPosition;
        guard.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        guard.tag = "Patrol";
        guard.layer = layerWorld;

        AddCapsule(guard.transform, "Body", new Vector3(0f, 0.95f, 0f), 0.62f, 1.9f, matGuard);
        AddBox(guard.transform, "Vest", new Vector3(0f, 1.15f, 0.02f), new Vector3(0.66f, 0.5f, 0.4f), matGuardVest, false, layerWorld);
        AddSphere(guard.transform, "Head", new Vector3(0f, 1.94f, 0f), 0.42f, matGuard);
        AddBox(guard.transform, "Cap", new Vector3(0f, 2.16f, 0.05f), new Vector3(0.5f, 0.12f, 0.58f), matGuard, false, layerWorld);
        AddBox(guard.transform, "Torch", new Vector3(0.26f, 1.35f, 0.26f), new Vector3(0.12f, 0.12f, 0.34f), matHazardYellow, false, layerWorld);
        return guard.transform;
    }

    private static void AddChunkBase(Transform root)
    {
        AddBox(root, "Ground", new Vector3(0f, -0.15f, 0f), new Vector3(110f, 0.3f, ChunkLength + 0.25f), matGround, false, layerWorld);
        AddBox(root, "Ballast_Main", new Vector3(0f, 0.02f, 0f), new Vector3(5.4f, 0.08f, ChunkLength + 0.15f), matBallast, false, layerWorld);
        AddBox(root, "Ballast_Adjacent", new Vector3(AdjacentTrackX, 0.02f, 0f), new Vector3(5.4f, 0.08f, ChunkLength + 0.15f), matBallast, false, layerWorld);

        float height;
        CreateModelWrapper("Track_Main_A", root, new Vector3(0f, 0f, -ChunkLength * 0.25f), 0f, "railroad-straight", TrackPieceLength, matKenney, out height);
        CreateModelWrapper("Track_Main_B", root, new Vector3(0f, 0f, ChunkLength * 0.25f), 0f, "railroad-straight", TrackPieceLength, matKenney, out height);
        CreateModelWrapper("Track_Adjacent_A", root, new Vector3(AdjacentTrackX, 0f, -ChunkLength * 0.25f), 0f, "railroad-straight", TrackPieceLength, matKenney, out height);
        CreateModelWrapper("Track_Adjacent_B", root, new Vector3(AdjacentTrackX, 0f, ChunkLength * 0.25f), 0f, "railroad-straight", TrackPieceLength, matKenney, out height);

        AddCatenaryPole(root, -9.9f, -8f);
        AddCatenaryPole(root, -9.9f, 8f);

        AddBox(root, "Building_Right_A", new Vector3(17f, 4f, -9f), new Vector3(7f, 8f, 9f), matBuildingA, false, layerWorld);
        AddBox(root, "Building_Right_A_Roof", new Vector3(17f, 8.25f, -9f), new Vector3(7.5f, 0.3f, 9.5f), matMetal, false, layerWorld);
        AddBox(root, "Building_Right_B", new Vector3(21.5f, 2.5f, 8.5f), new Vector3(6f, 5f, 8f), matBuildingB, false, layerWorld);
        AddBox(root, "Building_Left_A", new Vector3(-21f, 5.5f, 9f), new Vector3(8f, 11f, 10f), matBuildingC, false, layerWorld);

        AddTree(root, new Vector3(-17f, 0f, -7f), 1.1f, 8.5f);
        AddTree(root, new Vector3(-24f, 0f, -3f), 1.25f, 10f);
        AddTree(root, new Vector3(14f, 0f, 12f), 1.0f, 8f);
    }

    private static void AddCatenaryPole(Transform root, float x, float z)
    {
        AddCylinder(root, "CatenaryPole", new Vector3(x, 5.5f, z), 0.32f, 11f, matMetal, Quaternion.identity);
        AddBox(root, "CatenaryArm", new Vector3(x + 1.9f, 10.75f, z), new Vector3(4.4f, 0.14f, 0.14f), matMetal, false, layerWorld);
        AddBox(root, "CatenaryBrace", new Vector3(x + 0.7f, 10.1f, z), new Vector3(2.0f, 0.1f, 0.1f), matMetal, false, layerWorld).transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
    }

    private static void AddTree(Transform root, Vector3 position, float radius, float height)
    {
        AddCylinder(root, "TreeTrunk", new Vector3(position.x, height * 0.2f, position.z), radius * 0.28f, height * 0.4f, matTreeTrunk, Quaternion.identity);
        AddCylinder(root, "TreeCrownLow", new Vector3(position.x, height * 0.52f, position.z), radius, height * 0.55f, matTreeCrown, Quaternion.identity);
        AddCylinder(root, "TreeCrownHigh", new Vector3(position.x, height * 0.8f, position.z), radius * 0.68f, height * 0.4f, matTreeCrown, Quaternion.identity);
    }

    private static void ConfigureEnvironment()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.56f, 0.64f, 0.74f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 110f;
        RenderSettings.fogEndDistance = 360f;
        RenderSettings.fogColor = SkyColor;

        GameObject sunObject = new GameObject("Directional Light");
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.94f, 0.84f, 1f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
    }

    private static void BuildStaticWorld()
    {
        GameObject worldObject = new GameObject("World_Static");
        Transform root = worldObject.transform;

        AddBox(root, "BaseGround", new Vector3(0f, -0.5f, -16f), new Vector3(190f, 1f, 100f), matGround, false, layerWorld);
        AddBox(root, "BaseBallast_Main", new Vector3(0f, 0.02f, -16f), new Vector3(5.4f, 0.08f, 100f), matBallast, false, layerWorld);
        AddBox(root, "BaseBallast_Adjacent", new Vector3(AdjacentTrackX, 0.02f, -16f), new Vector3(5.4f, 0.08f, 100f), matBallast, false, layerWorld);

        float height;
        int index = 0;
        for (float z = -56f; z <= 24f; z += 16f)
        {
            CreateModelWrapper("BaseTrack_Main_" + index, root, new Vector3(0f, 0f, z), 0f, "railroad-straight", TrackPieceLength, matKenney, out height);
            CreateModelWrapper("BaseTrack_Adjacent_" + index, root, new Vector3(AdjacentTrackX, 0f, z), 0f, "railroad-straight", TrackPieceLength, matKenney, out height);
            index++;
        }

        for (float z = -56f; z <= 24f; z += 16f)
        {
            AddCatenaryPole(root, -9.9f, z);
        }

        AddBox(root, "BaseBuilding_Right", new Vector3(18f, 5f, -28f), new Vector3(8f, 10f, 12f), matBuildingA, false, layerWorld);
        AddBox(root, "BaseBuilding_Left", new Vector3(-21f, 4f, -18f), new Vector3(9f, 8f, 14f), matBuildingB, false, layerWorld);
        AddBox(root, "BaseWarehouse", new Vector3(19f, 3.5f, -6f), new Vector3(10f, 7f, 14f), matBuildingC, false, layerWorld);
        AddTree(root, new Vector3(-18f, 0f, -34f), 1.2f, 10f);
        AddTree(root, new Vector3(15f, 0f, -40f), 1.0f, 8f);
        AddTree(root, new Vector3(-25f, 0f, -52f), 1.2f, 9f);
    }

    private static void BuildTrain()
    {
        GameObject trainObject = new GameObject("Train");
        Transform root = trainObject.transform;

        float[] carZ = { -22.4f, -11.2f, 0f, 11.2f };

        for (int i = 0; i < carZ.Length; i++)
        {
            float z = carZ[i];
            float height;
            CreateModelWrapper("Car_" + i, root, new Vector3(0f, TrackTopY, z), 0f, "train-electric-city-c", CarLength, matKenney, out height);
            AddBoxCollider(root, "CarCollider_" + i, new Vector3(0f, TrackTopY + height * 0.5f, z), new Vector3(4.3f, height, CarLength - 0.3f), layerTrain, false);
            AddGripSet(root, i, z, CarLength, height);
        }

        const float locoZ = 21.8f;
        float locoHeight;
        CreateModelWrapper("Loco_0", root, new Vector3(0f, TrackTopY, locoZ), 0f, "train-electric-city-a", LocoLength, matKenney, out locoHeight);
        AddBoxCollider(root, "LocoCollider_0", new Vector3(0f, TrackTopY + locoHeight * 0.5f, locoZ), new Vector3(4.3f, locoHeight, LocoLength - 0.2f), layerTrain, false);
        AddGripSet(root, 4, locoZ, LocoLength, locoHeight);

        float[] gaps = { -16.8f, -5.6f, 5.6f, 16.8f };
        for (int i = 0; i < gaps.Length; i++)
        {
            AddBox(root, "ConnectorPlatform_" + i, new Vector3(0f, TrainRoofY - 0.08f, gaps[i]), new Vector3(1.6f, 0.16f, 0.95f), matMetal, true, layerTrain);
        }

    }

    private static void AddGripSet(Transform trainRoot, int carIndex, float centerZ, float carLength, float carHeight)
    {
        float halfWidth = CarHalfWidth;
        float ladderY = TrackTopY + 4.8f;

        for (int sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            float side = sideIndex == 0 ? -1f : 1f;
            float railX = side * (halfWidth + 0.15f);

            for (int endIndex = 0; endIndex < 2; endIndex++)
            {
                float railZ = centerZ + (endIndex == 0 ? -carLength * 0.3f : carLength * 0.3f);
                GameObject ladder = AddGripObject(trainRoot, "GripLadder_" + carIndex + "_" + sideIndex + "_" + endIndex, new Vector3(railX, ladderY, railZ), new Vector3(0.16f, 4.2f, 0.16f));
                AddBox(ladder.transform, "RailBar", Vector3.zero, new Vector3(0.1f, 4.1f, 0.1f), matGrip, false, layerWorld);
                for (int rung = 0; rung < 5; rung++)
                {
                    AddBox(ladder.transform, "Rung_" + rung, new Vector3(-side * 0.06f, -1.6f + rung * 0.8f, 0f), new Vector3(0.18f, 0.07f, 0.07f), matGrip, false, layerWorld);
                }
            }

            float edgeLength = Mathf.Max(4.5f, carLength - 5.0f);
            GameObject edgeRail = AddGripObject(trainRoot, "GripRoofEdge_" + carIndex + "_" + sideIndex, new Vector3(side * 2.02f, TrainRoofY + 0.24f, centerZ), new Vector3(0.12f, 0.12f, edgeLength));
            AddBox(edgeRail.transform, "EdgeBar", Vector3.zero, new Vector3(0.08f, 0.08f, edgeLength), matGrip, false, layerWorld);
        }

        if (carIndex < 4)
        {
            float archZ = centerZ + 3.0f;
            GameObject arch = AddGripObject(trainRoot, "GripArch_" + carIndex, new Vector3(0f, TrainRoofY + 1.52f, archZ), new Vector3(2.9f, 0.14f, 0.14f));
            AddBox(arch.transform, "Crossbar", Vector3.zero, new Vector3(2.9f, 0.12f, 0.12f), matGrip, false, layerWorld);
            AddBox(arch.transform, "PostLeft", new Vector3(-1.38f, -0.76f, 0f), new Vector3(0.11f, 1.52f, 0.11f), matGrip, false, layerWorld);
            AddBox(arch.transform, "PostRight", new Vector3(1.38f, -0.76f, 0f), new Vector3(0.11f, 1.52f, 0.11f), matGrip, false, layerWorld);
        }
    }

    private static GameObject AddGripObject(Transform parent, string objectName, Vector3 localPosition, Vector3 colliderSize)
    {
        GameObject go = AddEmpty(parent, objectName);
        go.transform.localPosition = localPosition;
        go.layer = layerGrip;
        go.tag = "GripPoint";

        BoxCollider collider = go.AddComponent<BoxCollider>();
        collider.size = colliderSize;
        collider.isTrigger = false;
        go.AddComponent<GripPoint>();
        return go;
    }

    private static void BuildPlayer(GameObject systemsObject, WorldScroller world, out FirstPersonTrainController player, out GripSystem grip, out CameraEffects cameraEffects)
    {
        GameObject playerObject = new GameObject("Player");
        playerObject.tag = "Player";
        playerObject.layer = layerPlayer;
        playerObject.transform.position = new Vector3(0f, TrainRoofY + 0.08f, -4.2f);

        CharacterController characterController = playerObject.AddComponent<CharacterController>();
        characterController.height = PlayerStandHeight;
        characterController.radius = 0.32f;
        characterController.center = new Vector3(0f, PlayerStandHeight * 0.5f, 0f);
        characterController.stepOffset = 0.35f;
        characterController.slopeLimit = 45f;
        characterController.skinWidth = 0.03f;
        characterController.minMoveDistance = 0.0001f;

        Transform cameraPivot = AddEmpty(playerObject.transform, "CameraPivot").transform;
        cameraPivot.localPosition = new Vector3(0f, 1.62f, 0f);
        cameraPivot.localRotation = Quaternion.identity;

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.layer = layerPlayer;
        cameraObject.transform.SetParent(cameraPivot, false);
        cameraObject.transform.localPosition = Vector3.zero;
        cameraObject.transform.localRotation = Quaternion.identity;

        Camera cameraComponent = cameraObject.AddComponent<Camera>();
        cameraComponent.fieldOfView = 72f;
        cameraComponent.nearClipPlane = 0.08f;
        cameraComponent.farClipPlane = 520f;
        cameraComponent.clearFlags = CameraClearFlags.SolidColor;
        cameraComponent.backgroundColor = SkyColor;
        cameraComponent.allowHDR = true;
        cameraObject.AddComponent<AudioListener>();

        player = playerObject.AddComponent<FirstPersonTrainController>();
        player.characterController = characterController;
        player.cameraPivot = cameraPivot;
        player.world = world;
        player.standHeight = PlayerStandHeight;
        player.crouchHeight = PlayerCrouchHeight;
        player.standEyeHeight = 1.62f;
        player.crouchEyeHeight = 0.9f;
        player.standBlockMask = 1 << layerTrain;

        grip = playerObject.AddComponent<GripSystem>();
        grip.controller = player;
        grip.cameraTransform = cameraObject.transform;
        grip.world = world;
        grip.gripMask = 1 << layerGrip;
        player.gripSystem = grip;

        cameraEffects = cameraObject.AddComponent<CameraEffects>();
        cameraEffects.targetCamera = cameraComponent;
        cameraEffects.controller = player;
        cameraEffects.world = world;
        cameraEffects.baseFov = 72f;
        cameraEffects.speedFovBonus = 10f;
    }

    private static Bounds GetRenderBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return new Bounds(root.transform.position, Vector3.zero);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    private static float NormalizeModel(GameObject wrapper, string modelName, float targetLength, Material material)
    {
        string modelPath = ModelFolder + "/" + modelName + ".fbx";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (prefab == null)
        {
            Debug.LogError("Train Surf: не найдена модель " + modelPath);
            return 0f;
        }

        GameObject model = Object.Instantiate(prefab, wrapper.transform);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Bounds bounds = GetRenderBounds(model);
        if (bounds.size.x > bounds.size.z)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            bounds = GetRenderBounds(model);
        }

        float scale = targetLength / Mathf.Max(0.0001f, bounds.size.z);
        model.transform.localScale = Vector3.one * scale;
        bounds = GetRenderBounds(model);

        Vector3 anchor = wrapper.transform.position;
        Vector3 offset = new Vector3(anchor.x - bounds.center.x, anchor.y - bounds.min.y, anchor.z - bounds.center.z);
        model.transform.position += offset;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] materials = renderers[i].sharedMaterials;
            if (materials == null || materials.Length == 0)
            {
                materials = new Material[] { material };
            }
            else
            {
                for (int m = 0; m < materials.Length; m++)
                {
                    materials[m] = material;
                }
            }

            renderers[i].sharedMaterials = materials;
        }

        Collider[] colliders = model.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Object.DestroyImmediate(colliders[i]);
        }

        SetLayerRecursive(model, layerWorld);
        bounds = GetRenderBounds(model);
        return bounds.size.y;
    }

    private static GameObject CreateModelWrapper(string objectName, Transform parent, Vector3 localPosition, float yawDegrees, string modelName, float targetLength, Material material, out float normalizedHeight)
    {
        GameObject wrapper = AddEmpty(parent, objectName);
        wrapper.transform.localPosition = Vector3.zero;
        wrapper.transform.localRotation = Quaternion.identity;
        normalizedHeight = NormalizeModel(wrapper, modelName, targetLength, material);
        wrapper.transform.localPosition = localPosition;
        wrapper.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
        return wrapper;
    }

    private static GameObject AddEmpty(Transform parent, string objectName)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go;
    }

    private static GameObject AddBox(Transform parent, string objectName, Vector3 localPosition, Vector3 size, Material material, bool keepCollider, int layer)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = objectName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = size;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        Collider collider = go.GetComponent<Collider>();
        if (keepCollider)
        {
            go.layer = layer;
        }
        else
        {
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            go.layer = layerWorld;
        }

        return go;
    }

    private static GameObject AddCylinder(Transform parent, string objectName, Vector3 localPosition, float diameter, float height, Material material, Quaternion localRotation)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = objectName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = localRotation;
        go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        go.layer = layerWorld;
        return go;
    }

    private static GameObject AddSphere(Transform parent, string objectName, Vector3 localPosition, float diameter, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = objectName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * diameter;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        go.layer = layerWorld;
        return go;
    }

    private static GameObject AddCapsule(Transform parent, string objectName, Vector3 localPosition, float diameter, float height, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = objectName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        go.layer = layerWorld;
        return go;
    }

    private static BoxCollider AddBoxCollider(Transform parent, string objectName, Vector3 localPosition, Vector3 size, int layer, bool trigger)
    {
        GameObject go = AddEmpty(parent, objectName);
        go.transform.localPosition = localPosition;
        go.layer = layer;

        BoxCollider collider = go.AddComponent<BoxCollider>();
        collider.size = size;
        collider.isTrigger = trigger;
        return collider;
    }

    private static HazardZone AddHazard(Transform parent, string objectName, HazardType type, string label, Vector3 localCenter, Vector3 size, float warningDistance, bool withSparks)
    {
        GameObject go = AddEmpty(parent, objectName);
        go.transform.localPosition = localCenter;
        go.tag = "Hazard";
        go.layer = layerHazard;

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = size;
        box.isTrigger = true;

        HazardZone hazard = go.AddComponent<HazardZone>();
        hazard.type = type;
        hazard.displayName = label;
        hazard.zoneCollider = box;
        hazard.warningDistance = warningDistance;

        AudioSource audioSource = go.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 10f;
        audioSource.maxDistance = 150f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.volume = 0.9f;
        audioSource.dopplerLevel = 0f;
        hazard.audioSource = audioSource;

        if (withSparks)
        {
            hazard.sparks = CreateSparkSystem(go.transform, size);
        }

        return hazard;
    }

    private static ParticleSystem CreateSparkSystem(Transform parent, Vector3 size)
    {
        GameObject sparksObject = AddEmpty(parent, "Sparks");
        sparksObject.transform.localPosition = new Vector3(0f, -0.16f, 0f);
        sparksObject.layer = layerWorld;

        ParticleSystem particles = sparksObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.32f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.4f, 1f), new Color(1f, 0.48f, 0.08f, 1f));
        main.gravityModifier = 1.1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = 90f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(size.x * 0.62f, 0.04f, 0.2f);

        ParticleSystemRenderer renderer = sparksObject.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 2.2f;
        renderer.velocityScale = 0.07f;
        renderer.sharedMaterial = matParticles;

        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return particles;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
        {
            SetLayerRecursive(child.gameObject, layer);
        }
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool found = false;

        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == scenePath)
            {
                scenes[i] = new EditorBuildSettingsScene(scenePath, true);
                found = true;
                break;
            }
        }

        if (!found)
        {
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
