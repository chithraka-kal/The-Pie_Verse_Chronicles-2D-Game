using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class Level4AlienWorldBuilder
{
    private const string Level4ScenePath = "Assets/Scenes/Level 4 - Alien World.unity";
    private const string Level2ScenePath = "Assets/Scenes/Level 2 - Underground Tunnels.unity";
    private const string Level5ScenePath = "Assets/Scenes/Level 5 - DIgital Relm.unity";
    private const string BasementTilesFolder = "Assets/Art/pi/Paletts/UndergroundLevel/Basement";
    private const string CyberTilesFolder = "Assets/Art/pi/Paletts/CityLevel/indusrialTiles2";
    private const string AlienArtFolder = "Assets/Art/pi/Paletts/AlienLevel";
    private const string ForestArtFolder = "Assets/Art/pi/Paletts/ForestLevel";

    [MenuItem("Tools/Pie-Verse/Build Level 4 (Alien World)")]
    public static void BuildLevel4AlienWorld()
    {
        ConfigureCustomSpriteImporters();

        Scene level4 = EditorSceneManager.OpenScene(Level4ScenePath, OpenSceneMode.Single);

        CopyUiFromLevel2IfMissing(level4);
        int level5BuildIndex = EnsureBuildSettings();

        var alienTiles = LoadBasementTiles();
        var cyberTiles = LoadCyberTiles();

        GameObject gridObj = GameObject.Find("Grid");
        if (gridObj == null)
        {
            gridObj = new GameObject("Grid");
            gridObj.AddComponent<Grid>();
        }

        // Crisp natural colors for basement_tile & Tileset2 (no muddy wash!)
        Tilemap groundMap = FindOrCreateTilemap(gridObj.transform, "Ground", "Ground", 0, true, new Color(0.92f, 0.86f, 1f, 1f));
        Tilemap bgMap = FindOrCreateTilemap(gridObj.transform, "Background", "Background", -2, false, new Color(0.68f, 0.60f, 0.88f, 1f));
        Tilemap decorMap = FindOrCreateTilemap(gridObj.transform, "NoCollision", "Ground", 2, false, Color.white);

        groundMap.ClearAllTiles();
        bgMap.ClearAllTiles();
        decorMap.ClearAllTiles();

        var existingRoot = GameObject.Find("Level4_AlienWorldContent");
        if (existingRoot != null)
            Object.DestroyImmediate(existingRoot);

        ClearLegacyTemplateObjects();

        GameObject root = new GameObject("Level4_AlienWorldContent");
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

        // Paint 8-Chapter Epic Alien World: Chapters 1-6 use cosmic violet basement_tile stone; Chapters 7-8 glitch into Cyber Tileset2!
        PaintChapter1ArrivalCraterAndTundra(groundMap, bgMap, alienTiles);
        PaintChapter2CrystalCavernsAndChasm(groundMap, bgMap, alienTiles);
        PaintChapter3MothershipGraveyardAndLake(groundMap, bgMap, alienTiles);
        PaintChapter4FloatingObsidianIslands(groundMap, bgMap, alienTiles);
        PaintChapter5AlienCitadelAndReactor(groundMap, bgMap, alienTiles);
        PaintChapter6WarpConduitSkyway(groundMap, bgMap, alienTiles);
        PaintChapter7DigitalGlitchSpire(groundMap, bgMap, cyberTiles);
        PaintChapter8OverlordSanctumAndGateway(groundMap, bgMap, cyberTiles);

        var composite = groundMap.GetComponent<CompositeCollider2D>();
        if (composite != null)
            composite.GenerateGeometry();

        // Player arrives at the Alien Portal crater rim
        GameObject startRespawn = new GameObject("StartRespawnPoint");
        startRespawn.transform.SetParent(checkpointsParent);
        startRespawn.transform.position = new Vector3(4.5f, 3.0f, 0f);
        ConfigurePlayer(startRespawn.transform);

        ConfigureGlobalLight();
        SetupAlienParallaxBackgrounds();

        PlacePropsAndPlasmaLake(propsParent, lightsParent);
        PlaceMovingPlatforms(movingParent);
        PlaceHazards(hazardsParent);
        PlaceCheckpoints(checkpointsParent, lightsParent);
        PlaceEnemies(enemiesParent, waypointsParent);
        PlacePickups(pickupsParent);
        PlaceDialogueTriggers(dialogueParent);
        PlaceDigitalRealmGateway(root.transform, lightsParent, audioParent, level5BuildIndex);
        ConfigureAudio(audioParent);

        EditorSceneManager.MarkSceneDirty(level4);
        EditorSceneManager.SaveScene(level4);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Level4AlienWorldBuilder] Successfully built EPIC Level 4 (Alien World — 8 Chapters, ~665 tiles wide, Crashed Saucers, Citadel+Reactor, 12 Moving Platforms, 7 Checkpoints) -> {Level4ScenePath}. Digital Gateway targets build index {level5BuildIndex}.");
    }

    private static void ConfigureCustomSpriteImporters()
    {
        string[] files =
        {
            "alien_crystal.png",
            "alien_obelisk.png",
            "alien_flora.png",
            "plasma_spikes.png",
            "crashed_saucer.png",
            "digital_gateway.png"
        };

        AssetDatabase.Refresh();
        foreach (string file in files)
        {
            string path = $"{AlienArtFolder}/{file}";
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

    private static void CopyUiFromLevel2IfMissing(Scene level4)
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
            SceneManager.MoveGameObjectToScene(clone, level4);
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

        EnableOrAdd(Level4ScenePath);
        EnableOrAdd(Level5ScenePath);
        EditorBuildSettings.scenes = list.ToArray();

        int enabledIdx = 0;
        foreach (var s in list)
        {
            if (!s.enabled) continue;
            if (s.path == Level5ScenePath) return enabledIdx;
            enabledIdx++;
        }
        return 0;
    }

    private static Dictionary<int, TileBase> LoadBasementTiles()
    {
        var dict = new Dictionary<int, TileBase>();
        for (int i = 0; i <= 69; i++)
        {
            var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{BasementTilesFolder}/basement_tile_{i}.asset");
            if (t != null) dict[i] = t;
        }
        return dict;
    }

    private static Dictionary<int, TileBase> LoadCyberTiles()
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
        string[] namesToClear = { "Enemies", "Waypoints", "LevelMove", "Interactions" };
        foreach (string n in namesToClear)
        {
            var go = GameObject.Find(n);
            if (go != null) Object.DestroyImmediate(go);
        }
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name.Contains("HealthPickup") || go.name.Contains("FlyingEye") || go.name.Contains("Koha"))
                Object.DestroyImmediate(go);
        }
    }

    private static void ConfigurePlayer(Transform startRespawn)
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

        EditorUtility.SetDirty(player);
    }

    private static void ConfigureGlobalLight()
    {
        foreach (var light in Object.FindObjectsOfType<Light2D>())
        {
            if (light.lightType == Light2D.LightType.Global)
            {
                // Deep cosmic violet-indigo alien atmosphere
                light.color = new Color(0.62f, 0.54f, 0.88f, 1f);
                light.intensity = 0.56f;
                EditorUtility.SetDirty(light);
                return;
            }
        }
    }

    // ==================== TILEMAP PAINTING HELPERS ====================

    private static void FillAlienStone(Tilemap tm, Dictionary<int, TileBase> tiles, int xStart, int xEnd, int yTop, int depth = 6)
    {
        bool isCyber = tiles.ContainsKey(75); // Tileset2 has indices up to 78; basement_tile up to 69
        for (int x = xStart; x <= xEnd; x++)
        {
            if (isCyber)
            {
                if (depth == 1)
                {
                    int idx = (x == xStart) ? 60 : (x == xEnd ? 62 : 61);
                    if (tiles.TryGetValue(idx, out var t)) tm.SetTile(new Vector3Int(x, yTop, 0), t);
                    continue;
                }
                int topIdx = (x == xStart) ? 3 : (x == xEnd ? 5 : 4);
                int midIdx = (x == xStart) ? 13 : (x == xEnd ? 15 : 14);
                int botIdx = (x == xStart) ? 23 : (x == xEnd ? 25 : 24);
                if (tiles.TryGetValue(topIdx, out var tt)) tm.SetTile(new Vector3Int(x, yTop, 0), tt);
                for (int d = 1; d < depth; d++)
                {
                    int idx = (d == depth - 1) ? botIdx : midIdx;
                    if (tiles.TryGetValue(idx, out var mt)) tm.SetTile(new Vector3Int(x, yTop - d, 0), mt);
                }
            }
            else
            {
                if (depth == 1)
                {
                    int idx = (x == xStart) ? 40 : (x == xEnd ? 43 : ((x % 2 == 0) ? 41 : 42));
                    if (tiles.TryGetValue(idx, out var t)) tm.SetTile(new Vector3Int(x, yTop, 0), t);
                    continue;
                }
                int topIdx = (x == xStart) ? 0 : (x == xEnd ? 3 : ((x % 2 == 0) ? 1 : 2));
                int midIdx = (x == xStart) ? 10 : (x == xEnd ? 13 : ((x % 3 == 0) ? 11 : 12));
                int botIdx = (x == xStart) ? 20 : (x == xEnd ? 23 : 22);
                if (tiles.TryGetValue(topIdx, out var tt)) tm.SetTile(new Vector3Int(x, yTop, 0), tt);
                for (int d = 1; d < depth; d++)
                {
                    int idx = (d == depth - 1) ? botIdx : midIdx;
                    if (tiles.TryGetValue(idx, out var mt)) tm.SetTile(new Vector3Int(x, yTop - d, 0), mt);
                }
            }
        }
    }

    private static void FillObsidianBlock(Tilemap tm, Dictionary<int, TileBase> tiles, int xStart, int xEnd, int yBottom, int yTop)
    {
        bool isCyber = tiles.ContainsKey(75);
        for (int x = xStart; x <= xEnd; x++)
        {
            for (int y = yBottom; y <= yTop; y++)
            {
                int idx = isCyber
                    ? (((x + y) % 4 == 0) ? 1 : (((x + y) % 2 == 0) ? 11 : 12))
                    : (((x + y) % 3 == 0) ? 68 : 66);
                if (tiles.TryGetValue(idx, out var t)) tm.SetTile(new Vector3Int(x, y, 0), t);
            }
        }
    }

    // ==================== CHAPTER 1: PORTAL ARRIVAL CRATER & TUNDRA (x = -12..80) ====================
    private static void PaintChapter1ArrivalCraterAndTundra(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillObsidianBlock(ground, tiles, -12, -2, -16, 18); // Left planet boundary cliff
        FillAlienStone(ground, tiles, -1, 18, 0, 12);       // Arrival portal dais
        FillObsidianBlock(ground, tiles, 21, 32, -8, 1);    // Crater ridge
        FillAlienStone(ground, tiles, 24, 29, 3, 1);        // Elevated crystal shelf
        FillObsidianBlock(ground, tiles, 35, 48, -10, -1);  // Alien tundra basin
        FillAlienStone(ground, tiles, 40, 45, 2, 1);
        FillAlienStone(ground, tiles, 51, 64, 1, 12);       // Alien outcrop
        FillAlienStone(ground, tiles, 55, 61, 4, 1);
        FillAlienStone(ground, tiles, 67, 80, 2, 14);       // Cavern mouth threshold (CP1)
    }

    // ==================== CHAPTER 2: CRYSTAL CAVERNS & GRAVITY CHASM (x = 81..162) ====================
    private static void PaintChapter2CrystalCavernsAndChasm(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Deep Crystal Cavern Floor (y = -11) + Cavern Background
        FillObsidianBlock(ground, tiles, 82, 152, -18, -12);
        FillObsidianBlock(bg, tiles, 90, 144, -11, 2);

        // Lower Crystal Cavern route
        FillAlienStone(ground, tiles, 84, 92, -6, 6);
        FillAlienStone(ground, tiles, 95, 108, -11, 2);     // Crystal Cavern floor (Koha + Plasma Spikes)
        FillAlienStone(ground, tiles, 112, 126, -10, 2);    // Secret crystal vault
        FillAlienStone(ground, tiles, 130, 138, -7, 5);
        FillAlienStone(ground, tiles, 141, 148, -4, 8);
        FillAlienStone(ground, tiles, 150, 162, 0, 12);     // Cavern Exit (CP2)

        // Mid Floating Crystal Shards (y = 1..3)
        FillAlienStone(ground, tiles, 85, 90, 2, 1);
        FillAlienStone(ground, tiles, 97, 104, 1, 1);
        FillAlienStone(ground, tiles, 112, 120, 2, 1);
        FillAlienStone(ground, tiles, 128, 135, 1, 1);
        FillAlienStone(ground, tiles, 141, 147, 2, 1);

        // High Crystal Skyway (y = 6..11)
        FillAlienStone(ground, tiles, 88, 93, 6, 1);
        FillAlienStone(ground, tiles, 97, 103, 8, 1);
        FillAlienStone(ground, tiles, 108, 116, 10, 1);     // High crystal cache + Koha
        FillAlienStone(ground, tiles, 120, 127, 8, 1);
        FillAlienStone(ground, tiles, 131, 137, 6, 1);
    }

    // ==================== CHAPTER 3: MOTHERSHIP GRAVEYARD & PLASMA LAKE (x = 163..258) ====================
    private static void PaintChapter3MothershipGraveyardAndLake(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Deep lakebed beneath toxic plasma lake
        FillObsidianBlock(ground, tiles, 163, 250, -20, -15);

        // LOWER ROUTE: Submerged Wreckage Tunnel (x = 182..228, y = -9)
        FillObsidianBlock(ground, tiles, 182, 228, -14, -9);
        FillObsidianBlock(bg, tiles, 184, 226, -8, -1);
        FillAlienStone(ground, tiles, 166, 173, -3, 10);
        FillAlienStone(ground, tiles, 176, 181, -6, 8);
        FillAlienStone(ground, tiles, 230, 236, -6, 8);
        FillAlienStone(ground, tiles, 239, 244, -3, 10);

        // MID ROUTE: Wreckage Hulls & Ferries (y = 0..3)
        FillAlienStone(ground, tiles, 165, 172, 1, 1);
        FillAlienStone(ground, tiles, 178, 185, 2, 2);
        FillAlienStone(ground, tiles, 192, 202, 1, 2);
        FillAlienStone(ground, tiles, 210, 220, 2, 2);
        FillAlienStone(ground, tiles, 228, 235, 1, 1);
        FillAlienStone(ground, tiles, 241, 258, 2, 14);     // Graveyard overlook (CP3)

        // HIGH ROUTE: Crashed Saucer Towers (y = 6..15)
        FillAlienStone(ground, tiles, 170, 175, 6, 1);
        FillAlienStone(ground, tiles, 179, 184, 9, 1);
        FillAlienStone(ground, tiles, 188, 195, 11, 1);
        FillAlienStone(ground, tiles, 199, 208, 14, 1);     // Sky saucer peak (Koha + Pickup)
        FillAlienStone(ground, tiles, 213, 220, 12, 1);
        FillAlienStone(ground, tiles, 224, 231, 9, 1);
        FillAlienStone(ground, tiles, 234, 239, 6, 1);
    }

    // ==================== CHAPTER 4: FLOATING OBSIDIAN ARCHIPELAGOS (x = 259..342) ====================
    private static void PaintChapter4FloatingObsidianIslands(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Suspended alien rock islands over open cosmic void (paired with diagonal & horizontal ferries!)
        FillAlienStone(ground, tiles, 261, 272, 3, 4);
        FillAlienStone(ground, tiles, 264, 269, 6, 1);
        FillAlienStone(ground, tiles, 281, 290, 5, 4);
        FillAlienStone(ground, tiles, 298, 308, 2, 4);
        FillAlienStone(ground, tiles, 301, 306, 6, 1);
        FillAlienStone(ground, tiles, 316, 324, 4, 4);
        FillAlienStone(ground, tiles, 329, 342, 0, 14);     // Citadel outer plaza (CP4)
    }

    // ==================== CHAPTER 5: BLUE ALIEN CITADEL & UNDERGROUND REACTOR (x = 343..440) ====================
    private static void PaintChapter5AlienCitadelAndReactor(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillAlienStone(ground, tiles, 343, 352, 0, 12);

        // 2-LEVEL SUBTERRANEAN ENERGY REACTOR (y = -8 & y = -15)
        FillAlienStone(ground, tiles, 353, 426, -16, 5);
        FillObsidianBlock(bg, tiles, 356, 422, -15, 1);
        FillAlienStone(ground, tiles, 354, 358, -3, 1);
        FillAlienStone(ground, tiles, 360, 376, -8, 1);
        FillAlienStone(ground, tiles, 381, 398, -8, 1);
        FillAlienStone(ground, tiles, 403, 420, -8, 1);
        FillAlienStone(ground, tiles, 422, 426, -4, 1);

        // 5-TIER ALIEN ZIGGURAT CITADEL (climbing to y = +16)
        FillAlienStone(ground, tiles, 356, 422, 1, 1);      // Tier 1 (Reactor ceiling)
        FillAlienStone(ground, tiles, 361, 417, 4, 3);      // Tier 2
        FillAlienStone(ground, tiles, 366, 412, 7, 3);      // Tier 3
        FillAlienStone(ground, tiles, 372, 406, 10, 3);     // Tier 4
        FillAlienStone(ground, tiles, 378, 400, 13, 3);     // Tier 5
        FillAlienStone(ground, tiles, 383, 395, 16, 3);     // Citadel Sky Spire (Champion Koha + Obelisks!)
        FillAlienStone(bg, tiles, 380, 398, 21, 5);

        FillAlienStone(ground, tiles, 427, 440, 2, 14);     // Citadel East Plaza (CP5)
    }

    // ==================== CHAPTER 6: WARP-CONDUIT SKYWAY (x = 441..515) ====================
    private static void PaintChapter6WarpConduitSkyway(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillAlienStone(ground, tiles, 443, 449, 3, 18);
        FillAlienStone(ground, tiles, 458, 465, 5, 20);
        FillAlienStone(ground, tiles, 460, 464, 9, 1);
        FillAlienStone(ground, tiles, 475, 482, 4, 19);
        FillAlienStone(ground, tiles, 492, 499, 6, 21);
        FillAlienStone(ground, tiles, 504, 516, 2, 16);     // Digital Glitch Spire Entrance (CP6)
    }

    // ==================== CHAPTER 7: DIGITAL-GLITCH SPIRE (x = 517..592) ====================
    private static void PaintChapter7DigitalGlitchSpire(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillAlienStone(ground, tiles, 516, 593, 16, 4);
        FillObsidianBlock(bg, tiles, 516, 593, -12, 14);

        FillAlienStone(ground, tiles, 517, 530, 2, 14);

        // Glitch Pit #1 + upper cyber beam
        FillAlienStone(ground, tiles, 531, 552, -6, 6);
        FillAlienStone(ground, tiles, 535, 540, 1, 1);
        FillAlienStone(ground, tiles, 544, 549, 2, 1);
        FillAlienStone(ground, tiles, 534, 550, 7, 1);

        // Mid Spire Chamber
        FillAlienStone(ground, tiles, 553, 566, 0, 12);
        FillAlienStone(ground, tiles, 556, 563, 6, 1);

        // Glitch Pit #2
        FillAlienStone(ground, tiles, 567, 582, -6, 6);
        FillAlienStone(ground, tiles, 573, 576, 1, 1);
        FillAlienStone(ground, tiles, 583, 592, 0, 12);     // Pre-Sanctum Checkpoint 7
    }

    // ==================== CHAPTER 8: OVERLORD SANCTUM ARENA & DIGITAL GATEWAY (x = 593..655) ====================
    private static void PaintChapter8OverlordSanctumAndGateway(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        FillAlienStone(ground, tiles, 592, 655, 18, 4);
        FillAlienStone(ground, tiles, 651, 657, 18, 28);    // Right seal wall
        FillObsidianBlock(bg, tiles, 592, 651, -4, 16);

        // Multi-tiered Sanctum Arena (x = 593..630)
        FillAlienStone(ground, tiles, 593, 630, 0, 10);
        FillAlienStone(ground, tiles, 599, 605, 3, 1);
        FillAlienStone(ground, tiles, 609, 615, 6, 1);
        FillAlienStone(ground, tiles, 619, 625, 3, 1);

        // Digital Gateway Altar (x = 631..651)
        FillAlienStone(ground, tiles, 631, 651, 2, 12);
        FillAlienStone(ground, tiles, 635, 650, 4, 2);
    }

    // ==================== ALIEN COSMIC PARALLAX BACKGROUNDS ====================
    private static void SetupAlienParallaxBackgrounds()
    {
        string[] bgNames = { "BG1", "BG2", "BG3" };
        string[] alienBgPaths =
        {
            "Assets/Art/pi/backgrounds/Underground/Mushroom Cave Single Files/Mushroom_Cave_L1.png",
            "Assets/Art/pi/backgrounds/Underground/Mushroom Cave Single Files/Mushroom_Cave_L3.png",
            "Assets/Art/pi/backgrounds/Underground/Mushroom Cave Single Files/Mushroom_Cave_L4.png"
        };
        Color[] tints =
        {
            new Color(0.42f, 0.28f, 0.72f, 1f),
            new Color(0.54f, 0.34f, 0.84f, 0.9f),
            new Color(0.28f, 0.44f, 0.78f, 0.9f)
        };

        for (int i = 0; i < bgNames.Length; i++)
        {
            GameObject bg = GameObject.Find(bgNames[i]);
            if (bg == null) continue;

            var sr = bg.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Sprite alienBg = AssetDatabase.LoadAssetAtPath<Sprite>(alienBgPaths[i]);
                if (alienBg != null) sr.sprite = alienBg;
                sr.color = tints[i];
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(840f, sr.sprite != null ? sr.sprite.bounds.size.y * 2.5f : 50f);
            }
            bg.transform.position = new Vector3(320f, 4f, bg.transform.position.z);
            EditorUtility.SetDirty(bg);
        }
    }

    // ==================== PROPS, LIGHTING & PLASMA LAKE ====================
    private static void PlacePropsAndPlasmaLake(Transform propsParent, Transform lightsParent)
    {
        Sprite arrivalPortal = AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestArtFolder}/alien_portal.png");
        Sprite crystalSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AlienArtFolder}/alien_crystal.png");
        Sprite obeliskSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AlienArtFolder}/alien_obelisk.png");
        Sprite floraSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AlienArtFolder}/alien_flora.png");
        Sprite saucerSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AlienArtFolder}/crashed_saucer.png");

        // Arrival Portal behind player at x = 1.5
        if (arrivalPortal != null)
        {
            CreateSpriteProp(propsParent, "ArrivalAlienPortal", arrivalPortal, new Vector3(1.5f, 3.2f, 0f), "Background", 3, new Vector3(1.5f, 1.5f, 1f));
            CreatePointLight(lightsParent, "ArrivalPortalGlow", new Vector3(1.5f, 3.5f, 0f), new Color(0.45f, 0.85f, 1f), 2.0f, 10f);
        }

        // Alien Bioluminescent Flora across Tundra, Caverns & Islands
        Vector2[] floraPos =
        {
            new Vector2(12f, 2.2f), new Vector2(26f, 3.2f), new Vector2(42f, 1.2f), new Vector2(58f, 3.2f), new Vector2(74f, 4.2f),
            new Vector2(101f, -8.8f), new Vector2(118f, -7.8f), new Vector2(156f, 2.2f), new Vector2(196f, 3.2f),
            new Vector2(246f, 4.2f), new Vector2(266f, 5.2f), new Vector2(303f, 4.2f), new Vector2(335f, 2.2f)
        };
        for (int i = 0; i < floraPos.Length; i++)
        {
            if (floraSprite != null)
                CreateSpriteProp(propsParent, $"AlienFlora_{i + 1}", floraSprite, new Vector3(floraPos[i].x, floraPos[i].y, 0f), "Background", 2, new Vector3(1.4f, 1.4f, 1f));
            if (i % 2 == 0)
                CreatePointLight(lightsParent, $"FloraGlow_{i + 1}", new Vector3(floraPos[i].x, floraPos[i].y + 1.2f, 0f), new Color(1f, 0.35f, 0.85f), 1.0f, 7f);
        }

        // Glowing Alien Crystal Clusters — using the project's vivid hand-drawn Crystals!
        Sprite[] vividCrystals = new Sprite[]
        {
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Cystals/crystal_violet2.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Cystals/crystal_blue1.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Cystals/crystal_red-pink2.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Cystals/crystal_lime2.png"),
            crystalSprite
        }.Where(s => s != null).ToArray();

        Vector2[] crystalPos =
        {
            new Vector2(16f, 2.2f), new Vector2(38f, 1.2f), new Vector2(69f, 4.2f), new Vector2(88f, -3.8f), new Vector2(104f, -8.8f),
            new Vector2(122f, -7.8f), new Vector2(134f, -4.8f), new Vector2(112f, 12.2f), new Vector2(188f, -6.8f),
            new Vector2(218f, -6.8f), new Vector2(204f, 16.2f), new Vector2(285f, 7.2f), new Vector2(320f, 6.2f),
            new Vector2(368f, -13.8f), new Vector2(396f, -13.8f), new Vector2(414f, -13.8f)
        };
        for (int i = 0; i < crystalPos.Length; i++)
        {
            if (vividCrystals.Length > 0)
            {
                Sprite chosen = vividCrystals[i % vividCrystals.Length];
                CreateSpriteProp(propsParent, $"AlienCrystal_{i + 1}", chosen, new Vector3(crystalPos[i].x, crystalPos[i].y, 0f), "Background", 2, new Vector3(1.1f, 1.1f, 1f));
            }
            Color col = (i % 2 == 0) ? new Color(0.95f, 0.30f, 0.85f) : new Color(0.25f, 0.92f, 1f);
            CreatePointLight(lightsParent, $"CrystalLight_{i + 1}", new Vector3(crystalPos[i].x, crystalPos[i].y + 0.8f, 0f), col, 1.25f, 8.5f);
        }

        // Crashed Alien Saucers (Chapter 3 Mothership Graveyard & Chapter 1/4)
        Vector3[] saucerPos =
        {
            new Vector3(45f, 0.5f, 0f),
            new Vector3(181f, 3.8f, 0f),
            new Vector3(203f, 15.8f, 0f),
            new Vector3(215f, 3.8f, 0f),
            new Vector3(249f, 3.8f, 0f),
            new Vector3(303f, 7.8f, 0f)
        };
        for (int i = 0; i < saucerPos.Length; i++)
        {
            if (saucerSprite != null)
            {
                var s = CreateSpriteProp(propsParent, $"CrashedSaucer_{i + 1}", saucerSprite, saucerPos[i], "Background", 3, new Vector3(1.7f, 1.7f, 1f));
                s.transform.rotation = Quaternion.Euler(0f, 0f, (i % 2 == 0) ? -12f : 14f);
            }
            CreatePointLight(lightsParent, $"SaucerCoreLight_{i + 1}", saucerPos[i] + Vector3.up * 0.5f, new Color(0.25f, 0.95f, 1f), 1.3f, 9f);
        }

        // Alien Obelisks (Citadel, Skyway, Digital-Glitch Spire & Sanctum — shifting to neon GREEN in Chapters 7-8!)
        Vector2[] obeliskPos =
        {
            new Vector2(345f, 3f), new Vector2(368f, 10f), new Vector2(385f, 19f), new Vector2(393f, 19f), new Vector2(408f, 10f),
            new Vector2(432f, 5f), new Vector2(461f, 8f), new Vector2(495f, 9f), new Vector2(509f, 5f),
            new Vector2(524f, 5f), new Vector2(542f, 10f), new Vector2(560f, 3f), new Vector2(587f, 3f),
            new Vector2(602f, 6f), new Vector2(612f, 9f), new Vector2(622f, 6f), new Vector2(633f, 5f), new Vector2(647f, 7f)
        };
        for (int i = 0; i < obeliskPos.Length; i++)
        {
            if (obeliskSprite != null)
                CreateSpriteProp(propsParent, $"AlienObelisk_{i + 1}", obeliskSprite, new Vector3(obeliskPos[i].x, obeliskPos[i].y, 0f), "Background", 3, new Vector3(1.35f, 1.35f, 1f));

            // Chapters 7-8 bleed into Digital Realm emerald green!
            Color runeCol = obeliskPos[i].x >= 516f
                ? new Color(0.22f, 1f, 0.52f)
                : new Color(0.32f, 0.90f, 1f);
            CreatePointLight(lightsParent, $"ObeliskLight_{i + 1}", new Vector3(obeliskPos[i].x, obeliskPos[i].y + 1.0f, 0f), runeCol, 1.35f, 9f);
        }

        // Toxic Alien Plasma Lake (WaterSimple pools in Chapter 3 & Cavern)
        var waterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/2DWater/Prefabs/WaterSimple.prefab");
        if (waterPrefab != null)
        {
            for (float wx = 166f; wx <= 248f; wx += 8f)
            {
                var w = (GameObject)PrefabUtility.InstantiatePrefab(waterPrefab);
                w.name = $"PlasmaLake_{wx}";
                w.transform.SetParent(propsParent);
                w.transform.position = new Vector3(wx, -13.2f, 0f);
                w.transform.localScale = new Vector3(2.4f, 1.8f, 1f);
            }
        }
    }

    // ==================== 12 MOVING PLASMA PLATFORMS ====================
    private static void PlaceMovingPlatforms(Transform movingParent)
    {
        Sprite tileSprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/freecutetileset/Tileset.png")
            .OfType<Sprite>()
            .FirstOrDefault(s => s.name == "Tileset_27");

        Color magentaGlow = new Color(1f, 0.35f, 0.85f);
        Color cyanGlow = new Color(0.30f, 0.95f, 1f);
        Color matrixGreen = new Color(0.25f, 1f, 0.52f);

        CreateMovingPlatform(movingParent, "CavernLift", tileSprite, new Vector3(93.5f, -5.0f, 0f), new Vector3(0f, 6.5f, 0f), 2.3f, magentaGlow);
        CreateMovingPlatform(movingParent, "CavernSkyFerry", tileSprite, new Vector3(105.0f, 2.0f, 0f), new Vector3(5.5f, 0f, 0f), 2.2f, cyanGlow);
        CreateMovingPlatform(movingParent, "GraveyardLift", tileSprite, new Vector3(174.5f, 2.0f, 0f), new Vector3(0f, 7.0f, 0f), 2.4f, cyanGlow);
        CreateMovingPlatform(movingParent, "LakePlasmaFerry", tileSprite, new Vector3(203.5f, 2.0f, 0f), new Vector3(5.5f, 0f, 0f), 2.3f, magentaGlow);
        // Chapter 4 Floating Islands diagonal/horizontal plasma ferries
        CreateMovingPlatform(movingParent, "IslandFerry_1", tileSprite, new Vector3(273.5f, 3.5f, 0f), new Vector3(6.0f, 1.5f, 0f), 2.5f, cyanGlow);
        CreateMovingPlatform(movingParent, "IslandFerry_2", tileSprite, new Vector3(291.5f, 5.0f, 0f), new Vector3(5.5f, -2.0f, 0f), 2.4f, magentaGlow);
        CreateMovingPlatform(movingParent, "IslandFerry_3", tileSprite, new Vector3(309.5f, 2.5f, 0f), new Vector3(5.5f, 1.5f, 0f), 2.5f, cyanGlow);
        // Chapter 5 Citadel & Reactor Lifts
        CreateMovingPlatform(movingParent, "CitadelLift", tileSprite, new Vector3(354.0f, 1.5f, 0f), new Vector3(0f, 6.5f, 0f), 2.4f, cyanGlow);
        CreateMovingPlatform(movingParent, "ReactorExitLift", tileSprite, new Vector3(424.5f, -14.0f, 0f), new Vector3(0f, 10.5f, 0f), 2.8f, magentaGlow);
        // Chapter 6 Warp-Conduit Skyway
        CreateMovingPlatform(movingParent, "WarpFerry_1", tileSprite, new Vector3(450.5f, 4.0f, 0f), new Vector3(6.5f, 1.0f, 0f), 2.6f, cyanGlow);
        CreateMovingPlatform(movingParent, "WarpFerry_2", tileSprite, new Vector3(466.5f, 5.0f, 0f), new Vector3(7.0f, -1.0f, 0f), 2.7f, magentaGlow);
        // Chapter 7 Digital-Glitch Spire Lift
        CreateMovingPlatform(movingParent, "GlitchSpireLift", tileSprite, new Vector3(554.5f, 1.0f, 0f), new Vector3(0f, 6.0f, 0f), 2.3f, matrixGreen);
    }

    private static void CreateMovingPlatform(Transform parent, string name, Sprite sprite, Vector3 startPos, Vector3 offset, float speed, Color glowColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = startPos;
        go.transform.localScale = new Vector3(2.8f, 0.7f, 1f);
        go.tag = "elevator";
        go.layer = LayerMask.NameToLayer("Ground");

        var sr = go.AddComponent<SpriteRenderer>();
        if (sprite != null) sr.sprite = sprite;
        sr.color = Color.Lerp(Color.white, glowColor, 0.4f);
        sr.sortingLayerName = "Ground";
        sr.sortingOrder = 4;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, 1f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var mp = go.AddComponent<MovingPlatform>();
        mp.moveOffset = offset;
        mp.speed = speed;
        mp.waitTime = 0.5f;

        CreatePointLight(go.transform, $"{name}_Glow", Vector3.zero, glowColor, 1.0f, 4f);
    }

    // ==================== HAZARDS (PLASMA SPIKES, FALLING SHARDS, VOID KILL ZONE) ====================
    private static void PlaceHazards(Transform hazardsParent)
    {
        Sprite spikesSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AlienArtFolder}/plasma_spikes.png");
        AudioClip impactClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/fx-impact-cyborg-94896.mp3");

        Vector2[] spikePositions =
        {
            new Vector2(39f, 0.4f), new Vector2(61f, 2.4f),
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
            GameObject spike = new GameObject($"PlasmaSpikes_{i + 1}");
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
                fp.name = $"UnstableShard_{i + 1}";
                fp.transform.SetParent(hazardsParent);
                fp.transform.position = new Vector3(fallingPositions[i].x, fallingPositions[i].y, 0f);
            }
        }

        // Cosmic Void Kill Zone
        GameObject pit = new GameObject("CosmicVoidKillZone");
        pit.transform.SetParent(hazardsParent);
        pit.transform.position = new Vector3(325f, -21.5f, 0f);
        var pitCol = pit.AddComponent<BoxCollider2D>();
        pitCol.isTrigger = true;
        pitCol.size = new Vector2(730f, 2.5f);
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
            new Vector3(77.0f, 4.5f, 0f),   // CP1: Entering Crystal Caverns
            new Vector3(159.0f, 2.5f, 0f),  // CP2: Entering Mothership Graveyard
            new Vector3(254.0f, 4.5f, 0f),  // CP3: Entering Floating Islands
            new Vector3(339.0f, 2.5f, 0f),  // CP4: Before Blue Alien Citadel
            new Vector3(436.0f, 4.5f, 0f),  // CP5: Before Warp-Conduit Skyway
            new Vector3(512.0f, 4.5f, 0f),  // CP6: Outside Digital-Glitch Spire
            new Vector3(589.0f, 2.5f, 0f)   // CP7: Before Overlord Sanctum Arena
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
                sr.color = (i >= 5) ? new Color(0.30f, 1f, 0.55f, 1f) : new Color(0.95f, 0.45f, 1f, 1f);
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 5;
                cp.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            }

            var col = cp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.5f, 4.0f);

            var script = cp.AddComponent<Checkpoint>();
            script.floatingSpeed = 2.2f;
            script.floatingHeight = 0.28f;

            Color c = (i >= 5) ? new Color(0.25f, 1f, 0.52f) : new Color(0.95f, 0.35f, 1f);
            CreatePointLight(lightsParent, $"CheckpointLight_{i + 1}", cpPositions[i], c, 1.3f, 6.5f);
        }
    }

    // ==================== ENEMIES (58 ENCOUNTERS: ALIEN SLIMES, KOHA SENTINELS, FLYING EYES & BATS) ====================
    private static void PlaceEnemies(Transform enemiesParent, Transform waypointsParent)
    {
        var kohaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Koha/Koha.prefab");
        var slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Slimes/Blue/Slime Blue.prefab");
        var batPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Bat/BatEnemy.prefab");
        var eyePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/FlyingEye/FlyingEye.prefab");

        // Ch1: Crater & Tundra
        SpawnEnemy(slimePrefab, "Ch1_AlienSlime_1", new Vector3(26f, 3.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch1_AlienKoha_1", new Vector3(44f, 1.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch1_AlienSlime_2", new Vector3(58f, 3.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch1_AlienKoha_2", new Vector3(72f, 4.0f, 0f), enemiesParent);

        // Ch2: Crystal Caverns
        SpawnEnemy(kohaPrefab, "Ch2_CavernKoha_1", new Vector3(100f, -9.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch2_CavernSlime", new Vector3(118f, -8.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch2_SkywayKoha", new Vector3(112f, 11.8f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch2_MidSlime", new Vector3(116f, 3.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch2_ExitKoha", new Vector3(154f, 2.0f, 0f), enemiesParent);

        // Ch3: Mothership Graveyard
        SpawnEnemy(kohaPrefab, "Ch3_WreckKoha_1", new Vector3(194f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch3_WreckSlime", new Vector3(209f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_WreckKoha_2", new Vector3(222f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch3_HullSlime_1", new Vector3(181f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch3_HullSlime_2", new Vector3(214f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_SaucerPeakKoha", new Vector3(204f, 15.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_OverlookKoha", new Vector3(248f, 4.0f, 0f), enemiesParent);

        // Ch4: Floating Obsidian Islands
        SpawnEnemy(kohaPrefab, "Ch4_IslandKoha_1", new Vector3(266f, 5.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch4_IslandSlime", new Vector3(286f, 7.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch4_IslandKoha_2", new Vector3(303f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch4_CitadelGateKoha", new Vector3(334f, 2.0f, 0f), enemiesParent);

        // Ch5: Blue Alien Citadel & Reactor
        SpawnEnemy(kohaPrefab, "Ch5_CitadelTier2Koha", new Vector3(369f, 5.8f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch5_CitadelTier3Slime", new Vector3(404f, 8.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_CitadelChampionKoha", new Vector3(389f, 17.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_ReactorUpperKoha", new Vector3(388f, -6.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch5_ReactorUpperSlime", new Vector3(412f, -6.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_ReactorDeepKoha_1", new Vector3(372f, -14.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_ReactorDeepKoha_2", new Vector3(398f, -14.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch5_EastPlazaSlime", new Vector3(431f, 4.0f, 0f), enemiesParent);

        // Ch6: Warp-Conduit Skyway
        SpawnEnemy(kohaPrefab, "Ch6_WarpKoha_1", new Vector3(461f, 7.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch6_WarpSlime", new Vector3(478f, 6.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch6_WarpKoha_2", new Vector3(495f, 8.0f, 0f), enemiesParent);

        // Ch7: Digital-Glitch Spire
        SpawnEnemy(kohaPrefab, "Ch7_SpireHallKoha", new Vector3(524f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch7_SpireCenterKoha", new Vector3(559f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch7_SpireCenterSlime", new Vector3(562f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch7_SpireUpperKoha", new Vector3(542f, 8.8f, 0f), enemiesParent);

        // Ch8: Overlord Sanctum Arena
        SpawnEnemy(kohaPrefab, "Ch8_SanctumKoha_West", new Vector3(602f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch8_SanctumKoha_Center", new Vector3(612f, 8.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch8_SanctumKoha_East", new Vector3(622f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch8_SanctumSlime_1", new Vector3(607f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch8_SanctumSlime_2", new Vector3(617f, 2.0f, 0f), enemiesParent);

        // Flying Patrols across all 8 chapters (16 aerial sentinels!)
        SpawnFlyingEnemy(eyePrefab, "Ch1_TundraEye", new Vector3(46f, 6f, 0f), new[] { new Vector3(36f, 6f, 0f), new Vector3(56f, 7f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch2_CavernBat", new Vector3(100f, 5f, 0f), new[] { new Vector3(88f, 5f, 0f), new Vector3(112f, 6f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch2_SkywayEye", new Vector3(124f, 11f, 0f), new[] { new Vector3(114f, 11.5f, 0f), new Vector3(136f, 9f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch3_GraveyardEye_1", new Vector3(186f, 14f, 0f), new[] { new Vector3(176f, 12f, 0f), new Vector3(199f, 16f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch3_GraveyardBat", new Vector3(222f, 15f, 0f), new[] { new Vector3(210f, 16f, 0f), new Vector3(236f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch4_VoidEye_1", new Vector3(276f, 9f, 0f), new[] { new Vector3(264f, 8f, 0f), new Vector3(290f, 10f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch4_VoidEye_2", new Vector3(312f, 9f, 0f), new[] { new Vector3(298f, 8f, 0f), new Vector3(326f, 9f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch5_CitadelEye_1", new Vector3(376f, 16f, 0f), new[] { new Vector3(362f, 13f, 0f), new Vector3(390f, 21f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch5_CitadelEye_2", new Vector3(402f, 16f, 0f), new[] { new Vector3(390f, 21f, 0f), new Vector3(416f, 13f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch5_ReactorBat", new Vector3(389f, -11f, 0f), new[] { new Vector3(366f, -11f, 0f), new Vector3(414f, -11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch6_WarpEye_1", new Vector3(458f, 11f, 0f), new[] { new Vector3(446f, 9f, 0f), new Vector3(472f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch6_WarpBat_2", new Vector3(486f, 10f, 0f), new[] { new Vector3(474f, 9f, 0f), new Vector3(500f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch7_SpireBat", new Vector3(542f, 5f, 0f), new[] { new Vector3(532f, 5f, 0f), new Vector3(552f, 5f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch7_SpireEye", new Vector3(574f, 7f, 0f), new[] { new Vector3(564f, 6f, 0f), new Vector3(584f, 7f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch8_SanctumEye_West", new Vector3(604f, 10f, 0f), new[] { new Vector3(596f, 9f, 0f), new Vector3(616f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch8_SanctumEye_East", new Vector3(620f, 10f, 0f), new[] { new Vector3(610f, 11f, 0f), new Vector3(628f, 9f, 0f) }, enemiesParent, waypointsParent);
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
            new Vector2(26.5f, 4.6f),
            new Vector2(58.0f, 5.6f),
            new Vector2(118.0f, -8.4f),
            new Vector2(112.0f, 11.6f),
            new Vector2(202.0f, -7.4f),
            new Vector2(204.0f, 15.6f),
            new Vector2(266.5f, 7.6f),
            new Vector2(303.5f, 7.6f),
            new Vector2(335.0f, 2.0f),
            new Vector2(389.0f, 17.6f),
            new Vector2(389.0f, -6.4f),
            new Vector2(384.0f, -14.4f),
            new Vector2(462.0f, 10.6f),
            new Vector2(542.0f, 8.6f),
            new Vector2(586.0f, 2.0f),
            new Vector2(612.0f, 7.6f)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab);
            p.name = $"HealthPickup_{i + 1}";
            p.transform.SetParent(pickupsParent);
            p.transform.position = new Vector3(positions[i].x, positions[i].y, 0f);
        }
    }

    // ==================== 5 STORY DIALOGUE BEATS ====================
    private static void PlaceDialogueTriggers(Transform dialogueParent)
    {
        CreateDialogueTrigger(dialogueParent, "Dialogue_1_AlienArrival", new Vector3(12.0f, 2.5f, 0f),
            new[]
            {
                ("Kapila", "That temple portal brought me straight to Chanux Bro's alien homeworld!"),
                ("Kapila", "Violet skies, glowing monoliths... this is where he's planning Earth's takeover from.")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_2_CrashedFleet", new Vector3(178.0f, 4.5f, 0f),
            new[]
            {
                ("Kapila", "Look at those transmission relays — they're beaming the TipTop Virus straight toward Earth!"),
                ("Kapila", "If I don't stop Chanux Bro right now, everyone back in the city is going to lose their minds!")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_3_AlienCitadel", new Vector3(346.0f, 2.5f, 0f),
            new[]
            {
                ("Kapila", "Chanux Bro's Citadel... and there's a faint SES Team tracker ping inside the logs. Jonty was tracing this exact signal!"),
                ("Kapila", "I'm climbing to the throne and ending Chanux Bro's reign.")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_4_DigitalCorruption", new Vector3(520.0f, 4.5f, 0f),
            new[]
            {
                ("Chanux Bro", "Foolish human! Even if you strike me down, my TipTop Virus is ALREADY live on Earth!"),
                ("Kapila", "We'll see about that — face me, Chanux Bro!")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_5_DigitalGateway", new Vector3(630.0f, 3.5f, 0f),
            new[]
            {
                ("Kapila", "Chanux Bro is defeated... I'm heading back to the City — wait, NO! Look at the live city feed!"),
                ("Kapila", "Everyone in the city is already brainrotted! Killing Chanux Bro wasn't enough — the TipTop Virus is alive inside the Digital Realm!"),
                ("Kapila", "I have to jump into the Digital Realm Gateway and destroy the virus itself!")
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

    // ==================== DIGITAL REALM GATEWAY -> LEVEL 5 ====================
    private static void PlaceDigitalRealmGateway(Transform root, Transform lightsParent, Transform audioParent, int level5BuildIndex)
    {
        Sprite gatewaySprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AlienArtFolder}/digital_gateway.png");
        AudioClip cosmicClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/a-dark-pulsating-cosmic-dody-153271.mp3");

        GameObject gateway = new GameObject("DigitalRealmGateway");
        gateway.transform.SetParent(root);
        gateway.transform.position = new Vector3(642.0f, 7.2f, 0f);
        gateway.transform.localScale = new Vector3(1.85f, 1.85f, 1f);

        if (gatewaySprite != null)
        {
            var sr = gateway.AddComponent<SpriteRenderer>();
            sr.sprite = gatewaySprite;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 4;
        }

        var col = gateway.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.6f, 3.0f);

        var mover = gateway.AddComponent<LevelMove_Ref>();
        mover.sceneBuildIndex = level5BuildIndex;

        var glow = CreatePointLight(gateway.transform, "DigitalGatewayGlow", Vector3.zero, new Color(0.22f, 1f, 0.52f), 2.8f, 13f);
        var pulse = gateway.AddComponent<PortalPulse>();
        var pso = new SerializedObject(pulse);
        pso.FindProperty("portalLight").objectReferenceValue = glow;
        pso.ApplyModifiedPropertiesWithoutUndo();

        CreatePointLight(lightsParent, "GatewayCyanRimLight", new Vector3(642.0f, 8.8f, 0f), new Color(0.25f, 0.95f, 1f), 1.6f, 10f);

        if (cosmicClip != null)
            CreateAmbientAudio(audioParent, "GatewayHumAudio", cosmicClip, new Vector3(642.0f, 7.2f, 0f), 0.65f, 28f);

        // Lock gateway behind Level 4 Boss: CHANUX BRO — ALIEN RULER!
        BossArenaSetupTool.BuildBossArena(
            root,
            "Chanux Bro - Alien Ruler",
            "Assets/Art/pi/chanux bro.png",
            new Vector3(620.0f, 3.0f, 0f),
            new Vector3(0.32f, 0.32f, 1f),
            550,
            28,
            new Color(1f, 0.35f, 0.85f),
            new Vector3(592.5f, 5.0f, 0f),
            new Vector3(596.0f, 5.0f, 0f),
            new Vector3(614.0f, 5.0f, 0f),
            592.0f,
            gateway);

        // SES Teammate #4 (Stories of Niko) by the Digital Realm Gateway handing Kapila the Anti-Virus Overclock Blade for Level 5!
        BossArenaSetupTool.SpawnSESTeammate(
            root,
            "Stories of Niko (Niko)",
            new Vector3(637.5f, 5.2f, 0f),
            new Color(0.80f, 1f, 0.90f, 1f),
            SESToolType.AntiVirusBlade,
            "Anti-Virus Overclock (+50% Attack Power in Digital Realm!)",
            new[]
            {
                ("Niko (Stories of Niko)", "Kapila! Chanux Bro is down, but we're too late — the TipTop Virus already hit the city and everyone's brainrotted!"),
                ("Niko (Stories of Niko)", "Install this Anti-Virus Overclock Patch! It supercharges your weapon by +50% so you can shatter the TipTop Virus Core inside the Digital Realm!"),
                ("Kapila", "Hold the line back home, Niko — I'm going in to wipe this virus out for good!")
            });
    }

    // ==================== SCI-FI AUDIO ====================
    private static void ConfigureAudio(Transform audioParent)
    {
        AudioClip scifiMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sci_fi_platformer02.ogg");
        AudioClip generatorAmbience = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/power-generator-75268.mp3");
        AudioClip cosmicAmbience = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/a-dark-pulsating-cosmic-dody-153271.mp3");

        GameObject musicObj = GameObject.Find("Music");
        if (musicObj != null && scifiMusic != null)
        {
            var src = musicObj.GetComponent<AudioSource>();
            if (src == null) src = musicObj.AddComponent<AudioSource>();
            src.clip = scifiMusic;
            src.loop = true;
            src.playOnAwake = true;
            src.volume = 0.4f;
            EditorUtility.SetDirty(src);
        }

        if (cosmicAmbience != null)
            CreateAmbientAudio(audioParent, "CraterCosmicAmbience", cosmicAmbience, new Vector3(12f, 2f, 0f), 0.35f, 32f);

        if (generatorAmbience != null)
        {
            CreateAmbientAudio(audioParent, "ReactorAmbience", generatorAmbience, new Vector3(389f, -12f, 0f), 0.4f, 44f);
            CreateAmbientAudio(audioParent, "GlitchSpireAmbience", generatorAmbience, new Vector3(555f, 2f, 0f), 0.38f, 40f);
        }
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
