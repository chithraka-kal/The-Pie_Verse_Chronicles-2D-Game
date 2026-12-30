using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class Level5DigitalRealmBuilder
{
    private const string Level5ScenePath = "Assets/Scenes/Level 5 - DIgital Relm.unity";
    private const string Level3ScenePath = "Assets/Scenes/Level 3 - Forest.unity";
    private const string Level2ScenePath = "Assets/Scenes/Level 2 - Underground Tunnels.unity";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string CyberTilesFolder = "Assets/Art/pi/Paletts/CityLevel/indusrialTiles2";
    private const string DigitalArtFolder = "Assets/Art/pi/Paletts/DigitalLevel";
    private const string AlienArtFolder = "Assets/Art/pi/Paletts/AlienLevel";

    [MenuItem("Tools/Pie-Verse/Build ALL Levels (3, 4 & 5)")]
    public static void BuildAllLevels345()
    {
        Level3JungleBuilder.BuildLevel3Jungle();
        Level4AlienWorldBuilder.BuildLevel4AlienWorld();
        BuildLevel5DigitalRealm();
        Debug.Log("[Pie-Verse] Rebuilt Levels 3 (Jungle), 4 (Alien World), and 5 (Digital Realm) with distinct tilesets & backgrounds!");
    }

    [MenuItem("Tools/Pie-Verse/Build Level 5 (Digital Realm)")]
    public static void BuildLevel5DigitalRealm()
    {
        ConfigureCustomSpriteImporters();

        Scene level5 = EditorSceneManager.OpenScene(Level5ScenePath, OpenSceneMode.Single);

        // Level 5 starts as a near-empty scene (only Main Camera) — bootstrap full playable rig cleanly
        BootstrapSceneRigIfMissing(level5);
        CopyUiFromLevel2IfMissing(level5);

        int mainMenuBuildIndex = EnsureBuildSettings();
        var tiles = LoadTiles();

        GameObject gridObj = GameObject.Find("Grid");
        if (gridObj == null)
        {
            gridObj = new GameObject("Grid");
            gridObj.AddComponent<Grid>();
        }

        // Crisp vivid Cyber Mainframe & Crimson Firewall tiles from indusrialTiles2 (no muddy tint wash!)
        Tilemap groundMap = FindOrCreateTilemap(gridObj.transform, "Ground", "Ground", 0, true, Color.white);
        Tilemap bgMap = FindOrCreateTilemap(gridObj.transform, "Background", "Background", -2, false, new Color(0.65f, 0.72f, 0.85f, 1f));
        Tilemap decorMap = FindOrCreateTilemap(gridObj.transform, "NoCollision", "Ground", 2, false, Color.white);

        groundMap.ClearAllTiles();
        bgMap.ClearAllTiles();
        decorMap.ClearAllTiles();

        var existingRoot = GameObject.Find("Level5_DigitalRealmContent");
        if (existingRoot != null)
            Object.DestroyImmediate(existingRoot);

        ClearLegacyTemplateObjects();

        GameObject root = new GameObject("Level5_DigitalRealmContent");
        Transform propsParent = CreateGroup(root.transform, "Props");
        Transform lightsParent = CreateGroup(root.transform, "Lights");
        Transform hazardsParent = CreateGroup(root.transform, "Hazards");
        Transform movingParent = CreateGroup(root.transform, "MovingPlatforms");
        Transform checkpointsParent = CreateGroup(root.transform, "Checkpoints");
        Transform enemiesParent = CreateGroup(root.transform, "Enemies");
        Transform waypointsParent = CreateGroup(root.transform, "Waypoints");
        Transform dialogueParent = CreateGroup(root.transform, "DialogueTriggers");
        Transform audioParent = CreateGroup(root.transform, "AmbientAudio");
        Transform pickupsParent = CreateGroup(root.transform, "Pickups");

        // Paint 8-Chapter Grand Finale Digital Realm (x = -12 .. 660, y = -22 .. +26)
        PaintChapter1EntryNodeAndCircuitHighway(groundMap, bgMap, tiles);
        PaintChapter2DataStreamCavernsAndTrench(groundMap, bgMap, tiles);
        PaintChapter3CorruptedMemoryBanks(groundMap, bgMap, tiles);
        PaintChapter4FloatingLogicGates(groundMap, bgMap, tiles);
        PaintChapter5MainframeZigguratAndKernel(groundMap, bgMap, tiles);
        PaintChapter6PacketStreamSkyway(groundMap, bgMap, tiles);
        PaintChapter7CrimsonFirewallGauntlet(groundMap, bgMap, tiles);
        PaintChapter8ChanuxCoreArenaAndShutdown(groundMap, bgMap, tiles);

        var composite = groundMap.GetComponent<CompositeCollider2D>();
        if (composite != null)
            composite.GenerateGeometry();

        // Player arrives from Level 4 Digital Gateway
        GameObject startRespawn = new GameObject("StartRespawnPoint");
        startRespawn.transform.SetParent(checkpointsParent);
        startRespawn.transform.position = new Vector3(4.5f, 3.0f, 0f);
        ConfigurePlayerAndCamera(startRespawn.transform);

        ConfigureGlobalLight();
        SetupCyberParallaxBackgrounds();

        PlacePropsAndCoolingPool(propsParent, lightsParent);
        PlaceMovingPlatforms(movingParent);
        PlaceHazards(hazardsParent);
        PlaceCheckpoints(checkpointsParent, lightsParent);
        PlaceEnemies(enemiesParent, waypointsParent);
        PlacePickups(pickupsParent);
        PlaceDialogueTriggers(dialogueParent);
        PlaceChanuxHologramAndVictoryCore(root.transform, lightsParent, audioParent, mainMenuBuildIndex);
        ConfigureAudio(audioParent);

        EditorSceneManager.MarkSceneDirty(level5);
        EditorSceneManager.SaveScene(level5);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Level5DigitalRealmBuilder] Successfully built GRAND FINALE Level 5 (Digital Realm — 8 Chapters, ~670 tiles wide, Chanux Bro Core Arena, 12 Glitch Platforms, 7 Checkpoints) -> {Level5ScenePath}. Victory Core targets MainMenu (build index {mainMenuBuildIndex}).");
    }

    private static void ConfigureCustomSpriteImporters()
    {
        string[] files =
        {
            "server_tower.png",
            "data_pillar.png",
            "firewall_spikes.png",
            "cyber_gate.png",
            "glitch_block.png",
            "victory_core.png"
        };

        AssetDatabase.Refresh();
        foreach (string file in files)
        {
            string path = $"{DigitalArtFolder}/{file}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (Mathf.Abs(importer.spritePixelsPerUnit - 16f) > 0.01f) { importer.spritePixelsPerUnit = 16f; changed = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (changed) importer.SaveAndReimport();
        }
    }

    private static void BootstrapSceneRigIfMissing(Scene level5)
    {
        bool needsRig = Object.FindObjectOfType<PlayerController>(true) == null
                     || Object.FindObjectOfType<CinemachineVirtualCamera>(true) == null
                     || GameObject.Find("BG1") == null;
        if (!needsRig) return;

        // Disable any global light in Level 5 before additive load
        var existingGlobalLights = Object.FindObjectsOfType<Light2D>(true)
            .Where(l => l.lightType == Light2D.LightType.Global && l.enabled)
            .ToList();
        foreach (var l in existingGlobalLights) l.enabled = false;

        // Remove bare default Main Camera if we're copying the Cinemachine-wired Main Camera from Level 3
        foreach (var rootObj in level5.GetRootGameObjects())
        {
            if (rootObj.name == "Main Camera" && rootObj.GetComponent<CinemachineBrain>() == null)
                Object.DestroyImmediate(rootObj);
        }

        string[] rigObjectNames =
        {
            "Player", "Main Camera", "Virtual Camera", "GameCanvas", "UIManager",
            "Global Light 2D", "Background", "EventSystem", "Music"
        };

        Scene donor = EditorSceneManager.OpenScene(Level3ScenePath, OpenSceneMode.Additive);
        foreach (GameObject rootObj in donor.GetRootGameObjects())
        {
            if (!rigObjectNames.Contains(rootObj.name)) continue;
            if (GameObject.Find(rootObj.name) != null) continue;

            GameObject clone = Object.Instantiate(rootObj);
            clone.name = rootObj.name;
            SceneManager.MoveGameObjectToScene(clone, level5);
        }
        EditorSceneManager.CloseScene(donor, true);

        // Ensure only one Global Light 2D is active
        var allGlobals = Object.FindObjectsOfType<Light2D>(true)
            .Where(l => l.lightType == Light2D.LightType.Global)
            .ToList();
        for (int i = 0; i < allGlobals.Count; i++)
            allGlobals[i].enabled = (i == 0);
    }

    private static void CopyUiFromLevel2IfMissing(Scene level5)
    {
        bool hasDialogue = Object.FindObjectOfType<DialogueManager>(true) != null;
        bool hasPause = Object.FindObjectOfType<PauseMenu>(true) != null;
        if (hasDialogue && hasPause) return;

        var globalLights = Object.FindObjectsOfType<Light2D>(true)
            .Where(l => l.lightType == Light2D.LightType.Global && l.enabled)
            .ToList();
        foreach (var l in globalLights) l.enabled = false;

        Scene level2 = EditorSceneManager.OpenScene(Level2ScenePath, OpenSceneMode.Additive);
        foreach (GameObject rootObj in level2.GetRootGameObjects())
        {
            bool wantsCopy = (!hasDialogue && rootObj.GetComponentInChildren<DialogueManager>(true) != null)
                          || (!hasPause && rootObj.GetComponentInChildren<PauseMenu>(true) != null);
            if (!wantsCopy) continue;

            GameObject clone = Object.Instantiate(rootObj);
            clone.name = rootObj.name;
            SceneManager.MoveGameObjectToScene(clone, level5);
        }
        EditorSceneManager.CloseScene(level2, true);

        foreach (var l in globalLights) l.enabled = true;
    }

    private static int EnsureBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();
        void EnableOrAdd(string path)
        {
            int idx = list.FindIndex(s => s.path == path);
            if (idx >= 0) list[idx].enabled = true;
            else list.Add(new EditorBuildSettingsScene(path, true));
        }

        EnableOrAdd(MainMenuScenePath);
        EnableOrAdd(Level5ScenePath);
        EditorBuildSettings.scenes = list.ToArray();

        int enabledIdx = 0;
        foreach (var s in list)
        {
            if (!s.enabled) continue;
            if (s.path == MainMenuScenePath) return enabledIdx;
            enabledIdx++;
        }
        return 0;
    }

    private static Dictionary<int, TileBase> LoadTiles()
    {
        var dict = new Dictionary<int, TileBase>();
        for (int i = 0; i <= 78; i++)
        {
            var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{CyberTilesFolder}/Tileset2_{i}.asset");
            if (t != null) dict[i] = t;
        }
        return dict;
    }

    private static Tilemap FindOrCreateTilemap(Transform grid, string name, string sortingLayer, int orderInLayer, bool withCollider, Color tileTint)
    {
        Transform existing = grid.Find(name);
        GameObject go = existing != null ? existing.gameObject : new GameObject(name);
        if (existing == null) go.transform.SetParent(grid, false);

        Tilemap tm = go.GetComponent<Tilemap>();
        if (tm == null) tm = go.AddComponent<Tilemap>();
        tm.color = tileTint;

        TilemapRenderer tr = go.GetComponent<TilemapRenderer>();
        if (tr == null) tr = go.AddComponent<TilemapRenderer>();
        tr.sortingLayerName = sortingLayer;
        tr.sortingOrder = orderInLayer;

        if (withCollider)
        {
            go.layer = LayerMask.NameToLayer("Ground");
            var tc = go.GetComponent<TilemapCollider2D>();
            if (tc == null) tc = go.AddComponent<TilemapCollider2D>();
            tc.usedByComposite = true;

            var rb = go.GetComponent<Rigidbody2D>();
            if (rb == null) rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;

            if (go.GetComponent<CompositeCollider2D>() == null)
                go.AddComponent<CompositeCollider2D>();
        }
        return tm;
    }

    private static void ClearLegacyTemplateObjects()
    {
        string[] namesToClear = { "Enemies", "Waypoints", "LevelMove", "Interactions", "Level3_JungleContent", "Level4_AlienWorldContent" };
        foreach (string n in namesToClear)
        {
            var go = GameObject.Find(n);
            if (go != null) Object.DestroyImmediate(go);
        }
    }

    private static void ConfigurePlayerAndCamera(Transform startRespawn)
    {
        var player = Object.FindObjectOfType<PlayerController>();
        if (player == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Player/Player.prefab");
            if (prefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                player = inst.GetComponent<PlayerController>();
            }
        }
        if (player == null) return;

        player.transform.position = startRespawn.position;
        player.jumpImpulse = 6.5f;

        var respawn = player.GetComponent<PlayerRespawn>();
        if (respawn != null)
            respawn.respawnPoint = startRespawn;

        // Wire Cinemachine Virtual Camera + Parallax follow targets to Level 5's Player & Camera
        var vcam = Object.FindObjectOfType<CinemachineVirtualCamera>();
        if (vcam != null)
        {
            vcam.Follow = player.transform;
            EditorUtility.SetDirty(vcam);
        }

        Camera mainCam = Camera.main ?? Object.FindObjectOfType<Camera>();
        foreach (var parallax in Object.FindObjectsOfType<ParallaxEffect>())
        {
            if (mainCam != null) parallax.cam = mainCam;
            parallax.followTarget = player.transform;
            EditorUtility.SetDirty(parallax);
        }

        EditorUtility.SetDirty(player);
    }

    private static void ConfigureGlobalLight()
    {
        foreach (var light in Object.FindObjectsOfType<Light2D>())
        {
            if (light.lightType == Light2D.LightType.Global)
            {
                // Dark cyber-matrix emerald-obsidian ambient lighting
                light.color = new Color(0.42f, 0.85f, 0.72f, 1f);
                light.intensity = 0.48f;
                EditorUtility.SetDirty(light);
                return;
            }
        }
    }

    // ==================== TILEMAP PAINTING HELPERS ====================

    private static void FillCyberTile(Tilemap tm, Dictionary<int, TileBase> tiles, int xStart, int xEnd, int yTop, int depth = 6)
    {
        // Chapters 7-8 (x >= 516) automatically use vivid CRIMSON-RED HAZARD FIREWALL blocks (Tileset2_33..55)!
        // Chapters 1-6 use sleek bolted CYBER-STEEL mainframe plates (Tileset2_3..25, 60..62)!
        bool isFirewall = xStart >= 516;
        for (int x = xStart; x <= xEnd; x++)
        {
            if (depth == 1)
            {
                int idx = isFirewall
                    ? ((x == xStart) ? 63 : (x == xEnd ? 65 : 64))
                    : ((x == xStart) ? 60 : (x == xEnd ? 62 : 61));
                if (tiles.TryGetValue(idx, out var t)) tm.SetTile(new Vector3Int(x, yTop, 0), t);
                continue;
            }

            int topIdx = isFirewall ? ((x == xStart) ? 33 : (x == xEnd ? 35 : 34)) : ((x == xStart) ? 3 : (x == xEnd ? 5 : 4));
            int midIdx = isFirewall ? ((x == xStart) ? 43 : (x == xEnd ? 45 : 44)) : ((x == xStart) ? 13 : (x == xEnd ? 15 : 14));
            int botIdx = isFirewall ? ((x == xStart) ? 53 : (x == xEnd ? 55 : 54)) : ((x == xStart) ? 23 : (x == xEnd ? 25 : 24));

            if (tiles.TryGetValue(topIdx, out var tt)) tm.SetTile(new Vector3Int(x, yTop, 0), tt);
            for (int d = 1; d < depth; d++)
            {
                int idx = (d == depth - 1) ? botIdx : midIdx;
                if (tiles.TryGetValue(idx, out var mt)) tm.SetTile(new Vector3Int(x, yTop - d, 0), mt);
            }
        }
    }

    private static void FillDarkCircuitBlock(Tilemap tm, Dictionary<int, TileBase> tiles, int xStart, int xEnd, int yBottom, int yTop)
    {
        for (int x = xStart; x <= xEnd; x++)
        {
            for (int y = yBottom; y <= yTop; y++)
            {
                int idx = ((x + y) % 5 == 0) ? 1 : (((x + y) % 2 == 0) ? 11 : 12);
                if (tiles.TryGetValue(idx, out var t)) tm.SetTile(new Vector3Int(x, y, 0), t);
            }
        }
    }

    // ==================== CHAPTER 1: DIGITAL ENTRY NODE & CIRCUIT HIGHWAY (x = -12..80) ====================
    private static void PaintChapter1EntryNodeAndCircuitHighway(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillDarkCircuitBlock(ground, tiles, -12, -2, -16, 18);
        FillCyberTile(ground, tiles, -1, 18, 0, 12);
        FillCyberTile(ground, tiles, 21, 32, 1, 10);
        FillCyberTile(ground, tiles, 24, 29, 4, 1);
        FillCyberTile(ground, tiles, 35, 48, 0, 10);
        FillCyberTile(ground, tiles, 40, 45, 3, 1);
        FillCyberTile(ground, tiles, 51, 64, 1, 12);
        FillCyberTile(ground, tiles, 55, 61, 4, 1);
        FillCyberTile(ground, tiles, 67, 80, 2, 14);
    }

    // ==================== CHAPTER 2: DATA-STREAM CAVERNS & FIREWALL TRENCH (x = 81..162) ====================
    private static void PaintChapter2DataStreamCavernsAndTrench(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillDarkCircuitBlock(ground, tiles, 82, 152, -18, -12);
        FillDarkCircuitBlock(bg, tiles, 90, 144, -11, 2);

        FillCyberTile(ground, tiles, 84, 92, -6, 6);
        FillCyberTile(ground, tiles, 95, 108, -11, 2);
        FillCyberTile(ground, tiles, 112, 126, -10, 2);
        FillCyberTile(ground, tiles, 130, 138, -7, 5);
        FillCyberTile(ground, tiles, 141, 148, -4, 8);
        FillCyberTile(ground, tiles, 150, 162, 0, 12);

        FillCyberTile(ground, tiles, 85, 90, 2, 1);
        FillCyberTile(ground, tiles, 97, 104, 1, 1);
        FillCyberTile(ground, tiles, 112, 120, 2, 1);
        FillCyberTile(ground, tiles, 128, 135, 1, 1);
        FillCyberTile(ground, tiles, 141, 147, 2, 1);

        FillCyberTile(ground, tiles, 88, 93, 6, 1);
        FillCyberTile(ground, tiles, 97, 103, 8, 1);
        FillCyberTile(ground, tiles, 108, 116, 10, 1);
        FillCyberTile(ground, tiles, 120, 127, 8, 1);
        FillCyberTile(ground, tiles, 131, 137, 6, 1);
    }

    // ==================== CHAPTER 3: CORRUPTED MEMORY BANKS & COOLING POOL (x = 163..258) ====================
    private static void PaintChapter3CorruptedMemoryBanks(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillDarkCircuitBlock(ground, tiles, 163, 250, -20, -15);

        FillDarkCircuitBlock(ground, tiles, 182, 228, -14, -9);
        FillDarkCircuitBlock(bg, tiles, 184, 226, -8, -1);
        FillCyberTile(ground, tiles, 166, 173, -3, 10);
        FillCyberTile(ground, tiles, 176, 181, -6, 8);
        FillCyberTile(ground, tiles, 230, 236, -6, 8);
        FillCyberTile(ground, tiles, 239, 244, -3, 10);

        FillCyberTile(ground, tiles, 165, 172, 1, 1);
        FillCyberTile(ground, tiles, 178, 185, 2, 2);
        FillCyberTile(ground, tiles, 192, 202, 1, 2);
        FillCyberTile(ground, tiles, 210, 220, 2, 2);
        FillCyberTile(ground, tiles, 228, 235, 1, 1);
        FillCyberTile(ground, tiles, 241, 258, 2, 14);

        FillCyberTile(ground, tiles, 170, 175, 6, 1);
        FillCyberTile(ground, tiles, 179, 184, 9, 1);
        FillCyberTile(ground, tiles, 188, 195, 11, 1);
        FillCyberTile(ground, tiles, 199, 208, 14, 1);
        FillCyberTile(ground, tiles, 213, 220, 12, 1);
        FillCyberTile(ground, tiles, 224, 231, 9, 1);
        FillCyberTile(ground, tiles, 234, 239, 6, 1);
    }

    // ==================== CHAPTER 4: FLOATING LOGIC-GATE ARCHIPELAGOS (x = 259..342) ====================
    private static void PaintChapter4FloatingLogicGates(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillCyberTile(ground, tiles, 261, 272, 3, 4);
        FillCyberTile(ground, tiles, 264, 269, 6, 1);
        FillCyberTile(ground, tiles, 281, 290, 5, 4);
        FillCyberTile(ground, tiles, 298, 308, 2, 4);
        FillCyberTile(ground, tiles, 301, 306, 6, 1);
        FillCyberTile(ground, tiles, 316, 324, 4, 4);
        FillCyberTile(ground, tiles, 329, 342, 0, 14);
    }

    // ==================== CHAPTER 5: MAINFRAME ZIGGURAT & DEEP KERNEL (x = 343..440) ====================
    private static void PaintChapter5MainframeZigguratAndKernel(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillCyberTile(ground, tiles, 343, 352, 0, 12);

        // 2-level Deep Kernel Sub-Basement
        FillCyberTile(ground, tiles, 353, 426, -16, 5);
        FillDarkCircuitBlock(bg, tiles, 356, 422, -15, 1);
        FillCyberTile(ground, tiles, 354, 358, -3, 1);
        FillCyberTile(ground, tiles, 360, 376, -8, 1);
        FillCyberTile(ground, tiles, 381, 398, -8, 1);
        FillCyberTile(ground, tiles, 403, 420, -8, 1);
        FillCyberTile(ground, tiles, 422, 426, -4, 1);

        // 5-tier Mainframe Ziggurat
        FillCyberTile(ground, tiles, 356, 422, 1, 1);
        FillCyberTile(ground, tiles, 361, 417, 4, 3);
        FillCyberTile(ground, tiles, 366, 412, 7, 3);
        FillCyberTile(ground, tiles, 372, 406, 10, 3);
        FillCyberTile(ground, tiles, 378, 400, 13, 3);
        FillCyberTile(ground, tiles, 383, 395, 16, 3);
        FillCyberTile(bg, tiles, 380, 398, 21, 5);

        FillCyberTile(ground, tiles, 427, 440, 2, 14);
    }

    // ==================== CHAPTER 6: PACKET-STREAM SKYWAY (x = 441..515) ====================
    private static void PaintChapter6PacketStreamSkyway(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillCyberTile(ground, tiles, 443, 449, 3, 18);
        FillCyberTile(ground, tiles, 458, 465, 5, 20);
        FillCyberTile(ground, tiles, 460, 464, 9, 1);
        FillCyberTile(ground, tiles, 475, 482, 4, 19);
        FillCyberTile(ground, tiles, 492, 499, 6, 21);
        FillCyberTile(ground, tiles, 504, 516, 2, 16);
    }

    // ==================== CHAPTER 7: CRIMSON FIREWALL GAUNTLET (x = 517..592) ====================
    private static void PaintChapter7CrimsonFirewallGauntlet(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillCyberTile(ground, tiles, 516, 593, 16, 4);
        FillDarkCircuitBlock(bg, tiles, 516, 593, -12, 14);

        FillCyberTile(ground, tiles, 517, 530, 2, 14);

        FillCyberTile(ground, tiles, 531, 552, -6, 6);
        FillCyberTile(ground, tiles, 535, 540, 1, 1);
        FillCyberTile(ground, tiles, 544, 549, 2, 1);
        FillCyberTile(ground, tiles, 534, 550, 7, 1);

        FillCyberTile(ground, tiles, 553, 566, 0, 12);
        FillCyberTile(ground, tiles, 556, 563, 6, 1);

        FillCyberTile(ground, tiles, 567, 582, -6, 6);
        FillCyberTile(ground, tiles, 573, 576, 1, 1);
        FillCyberTile(ground, tiles, 583, 592, 0, 12);
    }

    // ==================== CHAPTER 8: CHANUX BRO'S CORE ARENA & SHUTDOWN (x = 593..660) ====================
    private static void PaintChapter8ChanuxCoreArenaAndShutdown(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillCyberTile(ground, tiles, 592, 660, 19, 4);
        FillCyberTile(ground, tiles, 655, 661, 19, 28);
        FillDarkCircuitBlock(bg, tiles, 592, 655, -4, 17);

        // Grand Multi-Tiered Final Boss / Core Arena
        FillCyberTile(ground, tiles, 593, 632, 0, 10);
        FillCyberTile(ground, tiles, 599, 605, 3, 1);
        FillCyberTile(ground, tiles, 609, 616, 6, 1);
        FillCyberTile(ground, tiles, 620, 626, 3, 1);

        // Victory Core Terminal Dais
        FillCyberTile(ground, tiles, 633, 655, 2, 12);
        FillCyberTile(ground, tiles, 638, 653, 4, 2);
    }

    // ==================== CYBER MATRIX PARALLAX BACKGROUNDS ====================
    private static void SetupCyberParallaxBackgrounds()
    {
        string[] bgNames = { "BG1", "BG2", "BG3" };
        string[] cyberBgPaths =
        {
            "Assets/Art/pi/backgrounds/City/BG1.png",
            "Assets/Art/pi/backgrounds/City/BG2.png",
            "Assets/Art/pi/backgrounds/City/BG3.png"
        };
        Color[] tints =
        {
            new Color(0.14f, 0.44f, 0.36f, 1f),
            new Color(0.12f, 0.32f, 0.42f, 0.95f),
            new Color(0.10f, 0.22f, 0.30f, 0.95f)
        };

        for (int i = 0; i < bgNames.Length; i++)
        {
            GameObject bg = GameObject.Find(bgNames[i]);
            if (bg == null) continue;

            var sr = bg.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Sprite cyberBg = AssetDatabase.LoadAssetAtPath<Sprite>(cyberBgPaths[i]);
                if (cyberBg != null) sr.sprite = cyberBg;
                sr.color = tints[i];
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(850f, sr.sprite != null ? sr.sprite.bounds.size.y * 2.5f : 50f);
            }
            bg.transform.position = new Vector3(325f, 4f, bg.transform.position.z);
            EditorUtility.SetDirty(bg);
        }
    }

    // ==================== PROPS, LIGHTING & COOLING POOL ====================
    private static void PlacePropsAndCoolingPool(Transform propsParent, Transform lightsParent)
    {
        Sprite entryGateway = AssetDatabase.LoadAssetAtPath<Sprite>($"{AlienArtFolder}/digital_gateway.png");
        Sprite serverSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{DigitalArtFolder}/server_tower.png");
        Sprite pillarSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{DigitalArtFolder}/data_pillar.png");
        Sprite gateSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{DigitalArtFolder}/cyber_gate.png");
        Sprite circuitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/cerkit_card.png");

        if (entryGateway != null)
        {
            CreateSpriteProp(propsParent, "EntryDigitalGateway", entryGateway, new Vector3(1.5f, 3.2f, 0f), "Background", 3, new Vector3(1.5f, 1.5f, 1f));
            CreatePointLight(lightsParent, "EntryGatewayGlow", new Vector3(1.5f, 3.5f, 0f), new Color(0.22f, 1f, 0.52f), 2.0f, 10f);
        }

        // Mainframe Server Towers across Chapters 1-6
        Vector2[] serverPos =
        {
            new Vector2(14f, 3.2f), new Vector2(39f, 3.2f), new Vector2(60f, 4.2f), new Vector2(76f, 5.2f),
            new Vector2(101f, -7.8f), new Vector2(120f, -6.8f), new Vector2(156f, 3.2f),
            new Vector2(181f, 5.2f), new Vector2(204f, 17.2f), new Vector2(215f, 5.2f), new Vector2(248f, 5.2f),
            new Vector2(267f, 6.2f), new Vector2(303f, 5.2f), new Vector2(335f, 3.2f),
            new Vector2(385f, 19.2f), new Vector2(393f, 19.2f), new Vector2(432f, 5.2f), new Vector2(461f, 8.2f)
        };
        for (int i = 0; i < serverPos.Length; i++)
        {
            if (serverSprite != null)
                CreateSpriteProp(propsParent, $"ServerTower_{i + 1}", serverSprite, new Vector3(serverPos[i].x, serverPos[i].y, 0f), "Background", 2, new Vector3(1.4f, 1.4f, 1f));
            Color c = (i % 3 == 2) ? new Color(1f, 0.25f, 0.42f) : new Color(0.22f, 1f, 0.55f);
            CreatePointLight(lightsParent, $"ServerLight_{i + 1}", new Vector3(serverPos[i].x, serverPos[i].y + 1.0f, 0f), c, 1.25f, 8.5f);
        }

        // Glowing Data Conduit Pillars (shifting to CRIMSON in Chapters 7-8!)
        Vector2[] pillarPos =
        {
            new Vector2(26f, 4f), new Vector2(54f, 4f), new Vector2(112f, 13f), new Vector2(194f, 4f),
            new Vector2(285f, 8f), new Vector2(320f, 7f), new Vector2(368f, 10f), new Vector2(408f, 10f),
            new Vector2(372f, -13f), new Vector2(402f, -13f), new Vector2(495f, 9f), new Vector2(509f, 5f),
            new Vector2(524f, 5f), new Vector2(542f, 10f), new Vector2(560f, 3f), new Vector2(587f, 3f),
            new Vector2(602f, 6f), new Vector2(612f, 9f), new Vector2(622f, 6f), new Vector2(635f, 5f), new Vector2(651f, 7f)
        };
        for (int i = 0; i < pillarPos.Length; i++)
        {
            if (pillarSprite != null)
                CreateSpriteProp(propsParent, $"DataPillar_{i + 1}", pillarSprite, new Vector3(pillarPos[i].x, pillarPos[i].y, 0f), "Background", 3, new Vector3(1.35f, 1.35f, 1f));

            Color col = pillarPos[i].x >= 516f ? new Color(1f, 0.20f, 0.36f) : new Color(0.20f, 0.96f, 1f);
            CreatePointLight(lightsParent, $"ConduitLight_{i + 1}", new Vector3(pillarPos[i].x, pillarPos[i].y + 1.0f, 0f), col, 1.35f, 9f);
        }

        // Floating Circuit Card Relics (developer's own cerkit_card.png!)
        if (circuitSprite != null)
        {
            Vector3[] cardPos =
            {
                new Vector3(44f, 6.5f, 0f), new Vector3(145f, 6.0f, 0f), new Vector3(244f, 8.0f, 0f),
                new Vector3(346f, 6.5f, 0f), new Vector3(478f, 10.0f, 0f), new Vector3(586f, 6.5f, 0f)
            };
            for (int i = 0; i < cardPos.Length; i++)
            {
                var card = CreateSpriteProp(propsParent, $"FloatingCircuitCard_{i + 1}", circuitSprite, cardPos[i], "Background", 4, new Vector3(0.45f, 0.45f, 1f));
                var pulse = card.AddComponent<PortalPulse>();
                var so = new SerializedObject(pulse);
                so.FindProperty("bobAmplitude").floatValue = 0.22f;
                so.FindProperty("bobSpeed").floatValue = 1.6f;
                so.FindProperty("scalePulse").floatValue = 0.02f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Grand Cyber Firewall Gate at Chapter 7 entrance
        if (gateSprite != null)
        {
            CreateSpriteProp(propsParent, "CyberFirewallGate", gateSprite, new Vector3(515f, 6.4f, 0f), "Background", 4, new Vector3(2.1f, 2.1f, 1f));
            CreatePointLight(lightsParent, "FirewallGateGlow", new Vector3(515f, 7.6f, 0f), new Color(1f, 0.22f, 0.38f), 1.8f, 12f);
        }

        // Liquid-Nitrogen Cooling Pool (Chapter 3)
        var waterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/2DWater/Prefabs/WaterSimple.prefab");
        if (waterPrefab != null)
        {
            for (float wx = 166f; wx <= 248f; wx += 8f)
            {
                var w = (GameObject)PrefabUtility.InstantiatePrefab(waterPrefab);
                w.name = $"CoolingPool_{wx}";
                w.transform.SetParent(propsParent);
                w.transform.position = new Vector3(wx, -13.2f, 0f);
                w.transform.localScale = new Vector3(2.4f, 1.8f, 1f);
            }
        }
    }

    // ==================== 12 MOVING GLITCH PLATFORMS ====================
    private static void PlaceMovingPlatforms(Transform movingParent)
    {
        Sprite glitchSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{DigitalArtFolder}/glitch_block.png");
        Color greenGlow = new Color(0.25f, 1f, 0.55f);
        Color cyanGlow = new Color(0.25f, 0.95f, 1f);
        Color redGlow = new Color(1f, 0.25f, 0.42f);

        CreateMovingPlatform(movingParent, "DataCavernLift", glitchSprite, new Vector3(93.5f, -5.0f, 0f), new Vector3(0f, 6.5f, 0f), 2.4f, greenGlow);
        CreateMovingPlatform(movingParent, "DataBusFerry", glitchSprite, new Vector3(105.0f, 2.0f, 0f), new Vector3(5.5f, 0f, 0f), 2.3f, cyanGlow);
        CreateMovingPlatform(movingParent, "MemoryBankLift", glitchSprite, new Vector3(174.5f, 2.0f, 0f), new Vector3(0f, 7.0f, 0f), 2.5f, cyanGlow);
        CreateMovingPlatform(movingParent, "CoolingPoolFerry", glitchSprite, new Vector3(203.5f, 2.0f, 0f), new Vector3(5.5f, 0f, 0f), 2.4f, greenGlow);
        CreateMovingPlatform(movingParent, "LogicGateFerry_1", glitchSprite, new Vector3(273.5f, 3.5f, 0f), new Vector3(6.0f, 1.5f, 0f), 2.6f, cyanGlow);
        CreateMovingPlatform(movingParent, "LogicGateFerry_2", glitchSprite, new Vector3(291.5f, 5.0f, 0f), new Vector3(5.5f, -2.0f, 0f), 2.5f, greenGlow);
        CreateMovingPlatform(movingParent, "LogicGateFerry_3", glitchSprite, new Vector3(309.5f, 2.5f, 0f), new Vector3(5.5f, 1.5f, 0f), 2.6f, cyanGlow);
        CreateMovingPlatform(movingParent, "MainframeLift", glitchSprite, new Vector3(354.0f, 1.5f, 0f), new Vector3(0f, 6.5f, 0f), 2.5f, greenGlow);
        CreateMovingPlatform(movingParent, "KernelExitLift", glitchSprite, new Vector3(424.5f, -14.0f, 0f), new Vector3(0f, 10.5f, 0f), 3.0f, redGlow);
        CreateMovingPlatform(movingParent, "PacketFerry_1", glitchSprite, new Vector3(450.5f, 4.0f, 0f), new Vector3(6.5f, 1.0f, 0f), 2.7f, cyanGlow);
        CreateMovingPlatform(movingParent, "PacketFerry_2", glitchSprite, new Vector3(466.5f, 5.0f, 0f), new Vector3(7.0f, -1.0f, 0f), 2.8f, redGlow);
        CreateMovingPlatform(movingParent, "FirewallSecretLift", glitchSprite, new Vector3(554.5f, 1.0f, 0f), new Vector3(0f, 6.0f, 0f), 2.4f, redGlow);
    }

    private static void CreateMovingPlatform(Transform parent, string name, Sprite sprite, Vector3 startPos, Vector3 offset, float speed, Color glowColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = startPos;
        go.transform.localScale = new Vector3(1.45f, 0.8f, 1f);
        go.tag = "elevator";
        go.layer = LayerMask.NameToLayer("Ground");

        var sr = go.AddComponent<SpriteRenderer>();
        if (sprite != null) sr.sprite = sprite;
        sr.sortingLayerName = "Ground";
        sr.sortingOrder = 4;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(2f, 1f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var mp = go.AddComponent<MovingPlatform>();
        mp.moveOffset = offset;
        mp.speed = speed;
        mp.waitTime = 0.45f;

        CreatePointLight(go.transform, $"{name}_Glow", Vector3.zero, glowColor, 1.05f, 4.2f);
    }

    // ==================== HAZARDS (CRIMSON FIREWALL SPIKES, UNSTABLE PACKETS, VOID) ====================
    private static void PlaceHazards(Transform hazardsParent)
    {
        Sprite spikesSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{DigitalArtFolder}/firewall_spikes.png");
        AudioClip impactClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/fx-impact-cyborg-94896.mp3");

        Vector2[] spikePositions =
        {
            new Vector2(39f, 1.4f), new Vector2(61f, 2.4f),
            new Vector2(97f, -9.6f), new Vector2(103f, -9.6f), new Vector2(120f, -8.6f), new Vector2(134f, -5.6f),
            new Vector2(187f, -7.6f), new Vector2(200f, -7.6f), new Vector2(216f, -7.6f), new Vector2(198f, 2.4f),
            new Vector2(284f, 6.4f), new Vector2(303f, 3.4f),
            new Vector2(364f, -14.6f), new Vector2(376f, -14.6f), new Vector2(390f, -14.6f), new Vector2(404f, -14.6f), new Vector2(414f, -14.6f),
            new Vector2(368f, -6.6f), new Vector2(390f, -6.6f), new Vector2(410f, -6.6f),
            new Vector2(533f, -4.6f), new Vector2(538f, -4.6f), new Vector2(544f, -4.6f), new Vector2(550f, -4.6f),
            new Vector2(569f, -4.6f), new Vector2(574f, -4.6f), new Vector2(579f, -4.6f)
        };

        for (int i = 0; i < spikePositions.Length; i++)
        {
            GameObject spike = new GameObject($"FirewallSpikes_{i + 1}");
            spike.transform.SetParent(hazardsParent);
            spike.transform.position = new Vector3(spikePositions[i].x, spikePositions[i].y, 0f);

            if (spikesSprite != null)
            {
                var sr = spike.AddComponent<SpriteRenderer>();
                sr.sprite = spikesSprite;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 3;
            }
            var col = spike.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.8f, 0.75f);

            var audio = spike.AddComponent<AudioSource>();
            audio.clip = impactClip;
            audio.playOnAwake = false;

            var trap = spike.AddComponent<Traps>();
            var so = new SerializedObject(trap);
            so.FindProperty("damage").intValue = 25;
            so.FindProperty("trapHitSound").objectReferenceValue = audio;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var fallingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Falling.prefab");
        if (fallingPrefab != null)
        {
            Vector2[] fallingPositions =
            {
                new Vector2(19.5f, 1.0f), new Vector2(93f, 2.0f), new Vector2(124f, 2.0f), new Vector2(138f, 2.0f),
                new Vector2(175f, 2.0f), new Vector2(188.5f, 2.0f), new Vector2(224f, 2.0f), new Vector2(238f, 2.0f),
                new Vector2(326.5f, 3.0f), new Vector2(455f, 4.5f), new Vector2(486f, 5.2f), new Vector2(489f, 5.5f), new Vector2(501.5f, 4.0f),
                new Vector2(532.5f, 1.5f), new Vector2(542f, 1.8f), new Vector2(569.5f, 1.0f), new Vector2(579f, 1.0f)
            };
            for (int i = 0; i < fallingPositions.Length; i++)
            {
                var fp = (GameObject)PrefabUtility.InstantiatePrefab(fallingPrefab);
                fp.name = $"UnstablePacket_{i + 1}";
                fp.transform.SetParent(hazardsParent);
                fp.transform.position = new Vector3(fallingPositions[i].x, fallingPositions[i].y, 0f);
            }
        }

        // Digital Void Kill Zone
        GameObject pit = new GameObject("DigitalVoidKillZone");
        pit.transform.SetParent(hazardsParent);
        pit.transform.position = new Vector3(330f, -21.5f, 0f);
        var pitCol = pit.AddComponent<BoxCollider2D>();
        pitCol.isTrigger = true;
        pitCol.size = new Vector2(740f, 2.5f);
        var pitTrap = pit.AddComponent<Traps>();
        var pitSo = new SerializedObject(pitTrap);
        pitSo.FindProperty("damage").intValue = 100;
        pitSo.ApplyModifiedPropertiesWithoutUndo();
    }

    // ==================== 7 CHECKPOINTS ====================
    private static void PlaceCheckpoints(Transform checkpointsParent, Transform lightsParent)
    {
        BossArenaSetupTool.ConfigureBossSpriteImporters();
        Sprite orbSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Bosses/checkpoint_beacon.png");
        Vector3[] cpPositions =
        {
            new Vector3(77.0f, 4.5f, 0f),
            new Vector3(159.0f, 2.5f, 0f),
            new Vector3(254.0f, 4.5f, 0f),
            new Vector3(339.0f, 2.5f, 0f),
            new Vector3(436.0f, 4.5f, 0f),
            new Vector3(512.0f, 4.5f, 0f),
            new Vector3(589.0f, 2.5f, 0f)
        };

        for (int i = 0; i < cpPositions.Length; i++)
        {
            GameObject cp = new GameObject($"Checkpoint_{i + 1}");
            cp.transform.SetParent(checkpointsParent);
            cp.transform.position = cpPositions[i];

            if (orbSprite != null)
            {
                var sr = cp.AddComponent<SpriteRenderer>();
                sr.sprite = orbSprite;
                sr.color = (i >= 5) ? new Color(1f, 0.30f, 0.45f, 1f) : new Color(0.25f, 1f, 0.58f, 1f);
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 5;
                cp.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            }

            var col = cp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.5f, 4.0f);

            var script = cp.AddComponent<Checkpoint>();
            script.floatingSpeed = 2.4f;
            script.floatingHeight = 0.28f;

            Color c = (i >= 5) ? new Color(1f, 0.25f, 0.42f) : new Color(0.22f, 1f, 0.52f);
            CreatePointLight(lightsParent, $"CheckpointLight_{i + 1}", cpPositions[i], c, 1.35f, 6.5f);
        }
    }

    // ==================== ENEMIES (59 FINALE ENCOUNTERS: KOHA CORE ENFORCERS, CYBER SLIMES, EYES & BATS) ====================
    private static void PlaceEnemies(Transform enemiesParent, Transform waypointsParent)
    {
        var kohaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Koha/Koha.prefab");
        var slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Slimes/Blue/Slime Blue.prefab");
        var batPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Bat/BatEnemy.prefab");
        var eyePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/FlyingEye/FlyingEye.prefab");

        // Ch1
        SpawnEnemy(kohaPrefab, "Ch1_CyberKoha_1", new Vector3(26f, 3.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch1_DataSlime_1", new Vector3(44f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch1_CyberKoha_2", new Vector3(58f, 3.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch1_CyberKoha_3", new Vector3(72f, 4.0f, 0f), enemiesParent);

        // Ch2
        SpawnEnemy(kohaPrefab, "Ch2_TrenchKoha_1", new Vector3(100f, -9.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch2_TrenchSlime", new Vector3(118f, -8.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch2_DataBusKoha", new Vector3(112f, 11.8f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch2_MidSlime", new Vector3(116f, 3.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch2_ExitKoha", new Vector3(154f, 2.0f, 0f), enemiesParent);

        // Ch3
        SpawnEnemy(kohaPrefab, "Ch3_MemoryKoha_1", new Vector3(194f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch3_MemorySlime", new Vector3(209f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_MemoryKoha_2", new Vector3(222f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch3_BankSlime_1", new Vector3(181f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch3_BankSlime_2", new Vector3(214f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_StackPeakKoha", new Vector3(204f, 15.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_OverlookKoha", new Vector3(248f, 4.0f, 0f), enemiesParent);

        // Ch4
        SpawnEnemy(kohaPrefab, "Ch4_LogicKoha_1", new Vector3(266f, 5.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch4_LogicSlime", new Vector3(286f, 7.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch4_LogicKoha_2", new Vector3(303f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch4_GateKoha", new Vector3(334f, 2.0f, 0f), enemiesParent);

        // Ch5: Mainframe Ziggurat & Kernel
        SpawnEnemy(kohaPrefab, "Ch5_Tier2Koha", new Vector3(369f, 5.8f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch5_Tier3Slime", new Vector3(404f, 8.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_MainframeChampionKoha", new Vector3(389f, 17.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_KernelUpperKoha", new Vector3(388f, -6.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch5_KernelUpperSlime", new Vector3(412f, -6.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_KernelDeepKoha_1", new Vector3(372f, -14.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_KernelDeepKoha_2", new Vector3(398f, -14.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch5_EastPlazaSlime", new Vector3(431f, 4.0f, 0f), enemiesParent);

        // Ch6
        SpawnEnemy(kohaPrefab, "Ch6_PacketKoha_1", new Vector3(461f, 7.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch6_PacketSlime", new Vector3(478f, 6.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch6_PacketKoha_2", new Vector3(495f, 8.0f, 0f), enemiesParent);

        // Ch7: Crimson Firewall
        SpawnEnemy(kohaPrefab, "Ch7_FirewallKoha_1", new Vector3(524f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch7_FirewallKoha_2", new Vector3(559f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch7_FirewallSlime", new Vector3(562f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch7_FirewallUpperKoha", new Vector3(542f, 8.8f, 0f), enemiesParent);

        // Ch8: Chanux Bro's Core Arena (Grand Finale Squad!)
        SpawnEnemy(kohaPrefab, "Ch8_CoreEnforcer_West", new Vector3(601f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch8_CoreEnforcer_High", new Vector3(612f, 8.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch8_CoreEnforcer_Mid", new Vector3(615f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch8_CoreEnforcer_East", new Vector3(624f, 5.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch8_CoreSlime_1", new Vector3(607f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch8_CoreSlime_2", new Vector3(620f, 2.0f, 0f), enemiesParent);

        // 16 Flying Cyber Patrols
        SpawnFlyingEnemy(eyePrefab, "Ch1_CircuitEye", new Vector3(46f, 6f, 0f), new[] { new Vector3(36f, 6f, 0f), new Vector3(56f, 7f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch2_TrenchBat", new Vector3(100f, 5f, 0f), new[] { new Vector3(88f, 5f, 0f), new Vector3(112f, 6f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch2_DataBusEye", new Vector3(124f, 11f, 0f), new[] { new Vector3(114f, 11.5f, 0f), new Vector3(136f, 9f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch3_MemoryEye", new Vector3(186f, 14f, 0f), new[] { new Vector3(176f, 12f, 0f), new Vector3(199f, 16f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch3_MemoryBat", new Vector3(222f, 15f, 0f), new[] { new Vector3(210f, 16f, 0f), new Vector3(236f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch4_LogicEye_1", new Vector3(276f, 9f, 0f), new[] { new Vector3(264f, 8f, 0f), new Vector3(290f, 10f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch4_LogicEye_2", new Vector3(312f, 9f, 0f), new[] { new Vector3(298f, 8f, 0f), new Vector3(326f, 9f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch5_MainframeEye_1", new Vector3(376f, 16f, 0f), new[] { new Vector3(362f, 13f, 0f), new Vector3(390f, 21f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch5_MainframeEye_2", new Vector3(402f, 16f, 0f), new[] { new Vector3(390f, 21f, 0f), new Vector3(416f, 13f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch5_KernelBat", new Vector3(389f, -11f, 0f), new[] { new Vector3(366f, -11f, 0f), new Vector3(414f, -11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch6_PacketEye_1", new Vector3(458f, 11f, 0f), new[] { new Vector3(446f, 9f, 0f), new Vector3(472f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch6_PacketBat_2", new Vector3(486f, 10f, 0f), new[] { new Vector3(474f, 9f, 0f), new Vector3(500f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch7_FirewallBat", new Vector3(542f, 5f, 0f), new[] { new Vector3(532f, 5f, 0f), new Vector3(552f, 5f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch7_FirewallEye", new Vector3(574f, 7f, 0f), new[] { new Vector3(564f, 6f, 0f), new Vector3(584f, 7f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch8_CoreEye_West", new Vector3(604f, 10f, 0f), new[] { new Vector3(596f, 9f, 0f), new Vector3(616f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch8_CoreEye_East", new Vector3(622f, 10f, 0f), new[] { new Vector3(610f, 11f, 0f), new Vector3(630f, 9f, 0f) }, enemiesParent, waypointsParent);
    }

    private static void SpawnEnemy(GameObject prefab, string name, Vector3 pos, Transform parent)
    {
        if (prefab == null) return;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = name;
        inst.transform.SetParent(parent);
        inst.transform.position = pos;
    }

    private static void SpawnFlyingEnemy(GameObject prefab, string name, Vector3 pos, Vector3[] points, Transform enemiesParent, Transform waypointsParent)
    {
        if (prefab == null) return;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = name;
        inst.transform.SetParent(enemiesParent);
        inst.transform.position = pos;

        var wpList = new List<Transform>();
        for (int i = 0; i < points.Length; i++)
        {
            GameObject wp = new GameObject($"{name}_WP{i + 1}");
            wp.transform.SetParent(waypointsParent);
            wp.transform.position = points[i];
            wpList.Add(wp.transform);
        }

        var flying = inst.GetComponent<FlyingEye>();
        if (flying != null)
        {
            flying.waypoints = wpList;
            EditorUtility.SetDirty(flying);
        }
    }

    // ==================== 16 HEALTH PICKUPS ====================
    private static void PlacePickups(Transform pickupsParent)
    {
        var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Objects/HealthPickup.prefab");
        if (pickupPrefab == null) return;

        Vector2[] positions =
        {
            new Vector2(26.5f, 5.6f), new Vector2(58.0f, 5.6f), new Vector2(118.0f, -8.4f), new Vector2(112.0f, 11.6f),
            new Vector2(202.0f, -7.4f), new Vector2(204.0f, 15.6f), new Vector2(266.5f, 7.6f), new Vector2(303.5f, 7.6f),
            new Vector2(335.0f, 2.0f), new Vector2(389.0f, 17.6f), new Vector2(389.0f, -6.4f), new Vector2(384.0f, -14.4f),
            new Vector2(462.0f, 10.6f), new Vector2(542.0f, 8.6f), new Vector2(586.0f, 2.0f), new Vector2(612.0f, 7.6f)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab);
            p.name = $"HealthPickup_{i + 1}";
            p.transform.SetParent(pickupsParent);
            p.transform.position = new Vector3(positions[i].x, positions[i].y, 0f);
        }
    }

    // ==================== 5 GRAND FINALE DIALOGUE BEATS ====================
    private static void PlaceDialogueTriggers(Transform dialogueParent)
    {
        CreateDialogueTrigger(dialogueParent, "Dialogue_1_DigitalEntry", new Vector3(12.0f, 2.5f, 0f),
            new[]
            {
                ("Kapila", "I made it into the Digital Realm... Every brainrotted citizen back in the city is connected straight into this network."),
                ("Kapila", "Chanux Bro may be gone, but the TipTop Virus is still running. I have to purge it from the Core!")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_2_MemoryBanks", new Vector3(178.0f, 4.5f, 0f),
            new[]
            {
                ("Kapila", "Millions of Earth feeds looping inside these memory banks... pure brainrot weaponized by alien tech."),
                ("Kapila", "Hang on everyone — I'm tearing this whole server down.")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_3_ChanuxTaunt", new Vector3(346.0f, 2.5f, 0f),
            new[]
            {
                ("TipTop Virus", "DETECTED: UNAUTHORIZED HUMAN — KAPILA [SES TEAM]."),
                ("TipTop Virus", "MASTER CHANUX BRO OFFLINE. EXECUTING AUTONOMOUS EARTH ASSIMILATION: 94% COMPLETE."),
                ("Kapila", "Not on my watch! I'm shutting your core down permanently!")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_4_FirewallAlert", new Vector3(520.0f, 4.5f, 0f),
            new[]
            {
                ("Kapila", "Crimson firewall sirens... the TipTop Virus Core is right behind this gate."),
                ("Kapila", "For the city, the SES Team, and everyone trapped by this signal — this ends now!")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_5_FinalConfrontation", new Vector3(632.0f, 3.5f, 0f),
            new[]
            {
                ("Kapila", "The TipTop Virus Core is destroyed! The brainrot signal is collapsing — the city is finally free!"),
                ("System Terminal", "[SIGNAL PURGED: 100%] ... WARNING: 1 ENCRYPTED SES TEAM DISTRESS PACKET DETECTED — ID: [JONTY] — DEEP SECTOR..."),
                ("Kapila", "Wait... that's Jonty's signal! He's still alive out there... somewhere.")
            });
    }

    private static void CreateDialogueTrigger(Transform parent, string name, Vector3 pos, (string speaker, string text)[] lines)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3.0f, 8.0f);

        var trigger = go.AddComponent<DialogueTrigger>();
        trigger.dialogue = new Dialogue();
        foreach (var (speaker, text) in lines)
        {
            trigger.dialogue.dialogueLines.Add(new DialogueLine
            {
                character = new DialogueCharacter { name = speaker },
                line = text
            });
        }
    }

    // ==================== CHANUX BRO HOLOGRAM & VICTORY SHUTDOWN CORE ====================
    private static void PlaceChanuxHologramAndVictoryCore(Transform root, Transform lightsParent, Transform audioParent, int mainMenuBuildIndex)
    {
        Sprite chanuxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/chanux bro.png");
        Sprite coreSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{DigitalArtFolder}/victory_core.png");
        AudioClip cosmicClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/a-dark-pulsating-cosmic-dody-153271.mp3");

        // Looming Holographic Chanux Bro overseeing the Core Arena!
        if (chanuxSprite != null)
        {
            GameObject holo = CreateSpriteProp(root, "ChanuxBro_Hologram", chanuxSprite, new Vector3(614f, 11.5f, 0f), "Background", 4, new Vector3(0.55f, 0.55f, 1f));
            var sr = holo.GetComponent<SpriteRenderer>();
            sr.color = new Color(0.55f, 1f, 0.85f, 0.85f);

            var holoLight = CreatePointLight(holo.transform, "ChanuxHoloLight", Vector3.zero, new Color(1f, 0.25f, 0.45f), 2.0f, 13f);
            var pulse = holo.AddComponent<PortalPulse>();
            var so = new SerializedObject(pulse);
            so.FindProperty("portalLight").objectReferenceValue = holoLight;
            so.FindProperty("bobAmplitude").floatValue = 0.35f;
            so.FindProperty("bobSpeed").floatValue = 1.4f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Victory Shutdown Core Terminal -> Returns to MainMenu (Campaign Complete!)
        GameObject core = new GameObject("PieVerse_VictoryCore");
        core.transform.SetParent(root);
        core.transform.position = new Vector3(645.0f, 7.2f, 0f);
        core.transform.localScale = new Vector3(1.85f, 1.85f, 1f);

        if (coreSprite != null)
        {
            var sr = core.AddComponent<SpriteRenderer>();
            sr.sprite = coreSprite;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 4;
        }

        var col = core.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.6f, 3.0f);

        var mover = core.AddComponent<LevelMove_Ref>();
        mover.sceneBuildIndex = mainMenuBuildIndex;

        var glow = CreatePointLight(core.transform, "VictoryCoreGlow", Vector3.zero, new Color(0.25f, 1f, 0.72f), 2.8f, 14f);
        var corePulse = core.AddComponent<PortalPulse>();
        var pso = new SerializedObject(corePulse);
        pso.FindProperty("portalLight").objectReferenceValue = glow;
        pso.ApplyModifiedPropertiesWithoutUndo();

        CreatePointLight(lightsParent, "CoreCyanHalo", new Vector3(645.0f, 9.0f, 0f), new Color(0.25f, 0.95f, 1f), 1.8f, 10f);

        if (cosmicClip != null)
            CreateAmbientAudio(audioParent, "CoreHumAudio", cosmicClip, new Vector3(645.0f, 7.2f, 0f), 0.7f, 30f);

        // Lock Victory Core behind Final Boss: THE TIPTOP VIRUS — DIGITAL OVERMIND!
        BossArenaSetupTool.BuildBossArena(
            root,
            "The TipTop Virus - Overmind",
            $"{BossArenaSetupTool.BossArtFolder}/tiptop_virus_boss.png",
            new Vector3(620.0f, 3.0f, 0f),
            new Vector3(1.25f, 1.25f, 1f),
            650,
            30,
            new Color(1f, 0.22f, 0.42f),
            new Vector3(592.5f, 5.0f, 0f),
            new Vector3(596.0f, 5.0f, 0f),
            new Vector3(615.0f, 5.5f, 0f),
            592.0f,
            core);
    }

    // ==================== CYBER AUDIO ====================
    private static void ConfigureAudio(Transform audioParent)
    {
        AudioClip scifiMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sci_fi_platformer02.ogg");
        AudioClip generatorAmbience = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/power-generator-75268.mp3");
        AudioClip dieselAmbience = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/diesel-power-generator-33638.mp3");

        GameObject musicObj = GameObject.Find("Music");
        if (musicObj != null && scifiMusic != null)
        {
            var src = musicObj.GetComponent<AudioSource>();
            if (src == null) src = musicObj.AddComponent<AudioSource>();
            src.clip = scifiMusic;
            src.loop = true;
            src.playOnAwake = true;
            src.volume = 0.42f;
            EditorUtility.SetDirty(src);
        }

        if (generatorAmbience != null)
        {
            CreateAmbientAudio(audioParent, "MainframeHum", generatorAmbience, new Vector3(389f, 2f, 0f), 0.42f, 46f);
            CreateAmbientAudio(audioParent, "FirewallHum", generatorAmbience, new Vector3(555f, 2f, 0f), 0.40f, 42f);
        }

        if (dieselAmbience != null)
            CreateAmbientAudio(audioParent, "KernelAmbience", dieselAmbience, new Vector3(389f, -12f, 0f), 0.38f, 40f);
    }

    // ==================== SMALL UTILITIES ====================
    private static Transform CreateGroup(Transform parent, string name)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static GameObject CreateSpriteProp(Transform parent, string name, Sprite sprite, Vector3 pos, string sortingLayer, int order, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = order;
        return go;
    }

    private static Light2D CreatePointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float outerRadius)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;

        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightInnerRadius = outerRadius * 0.25f;
        light.pointLightOuterRadius = outerRadius;
        light.falloffIntensity = 0.55f;
        return light;
    }

    private static void CreateAmbientAudio(Transform parent, string name, AudioClip clip, Vector3 pos, float volume, float maxDistance)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;

        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = true;
        src.volume = volume;
        src.spatialBlend = 1f;
        src.minDistance = 4f;
        src.maxDistance = maxDistance;
        src.rolloffMode = AudioRolloffMode.Linear;
    }
}
