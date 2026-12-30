using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class Level3JungleBuilder
{
    private const string Level3ScenePath = "Assets/Scenes/Level 3 - Forest.unity";
    private const string Level2ScenePath = "Assets/Scenes/Level 2 - Underground Tunnels.unity";
    private const string Level4ScenePath = "Assets/Scenes/Level 4 - Alien World.unity";
    private const string ForestTilesFolder = "Assets/Art/Palettes/Tiles/ForestTiles";
    private const string BasementTilesFolder = "Assets/Art/pi/Paletts/UndergroundLevel/Basement";
    private const string CustomArtFolder = "Assets/Art/pi/Paletts/ForestLevel";

    [MenuItem("Tools/Pie-Verse/Build Level 3 (Jungle)")]
    public static void BuildLevel3Jungle()
    {
        ConfigureCustomSpriteImporters();

        Scene level3 = EditorSceneManager.OpenScene(Level3ScenePath, OpenSceneMode.Single);

        CopyUiFromLevel2IfMissing(level3);
        int level4BuildIndex = EnsureBuildSettings();

        var tiles = LoadForestTiles();
        var stoneTiles = LoadBasementTiles();

        GameObject gridObj = GameObject.Find("Grid");
        if (gridObj == null)
        {
            gridObj = new GameObject("Grid");
            gridObj.AddComponent<Grid>();
        }

        Tilemap groundMap = FindOrCreateTilemap(gridObj.transform, "Ground", "Ground", 0, true);
        Tilemap bgMap = FindOrCreateTilemap(gridObj.transform, "Background", "Background", -2, false);
        Tilemap decorMap = FindOrCreateTilemap(gridObj.transform, "NoCollision", "Ground", 2, false);

        groundMap.ClearAllTiles();
        bgMap.ClearAllTiles();
        decorMap.ClearAllTiles();

        var existingRoot = GameObject.Find("Level3_JungleContent");
        if (existingRoot != null)
            Object.DestroyImmediate(existingRoot);

        ClearLegacyTemplateObjects();

        GameObject root = new GameObject("Level3_JungleContent");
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

        // Paint 8-Chapter Epic Level (x = -12 .. 650, y = -22 .. +30 — Jungle uses ForestTiles, Mayan City/Temple uses Mossy Basement Stone!)
        PaintChapter1CaveAscentAndEmergence(groundMap, bgMap, tiles);
        PaintChapter2OvergrownRavineAndHollow(groundMap, bgMap, tiles);
        PaintChapter3WaterfallCliffsAndGorge(groundMap, bgMap, tiles);
        PaintChapter4MayanCausewayAndPlaza(groundMap, bgMap, stoneTiles);
        PaintChapter5GreatPyramidAndCatacombs(groundMap, bgMap, stoneTiles);
        PaintChapter6SkyBridgeAndChasm(groundMap, bgMap, stoneTiles);
        PaintChapter7TempleLabyrinthGauntlet(groundMap, bgMap, stoneTiles);
        PaintChapter8SanctumArenaAndPortal(groundMap, bgMap, stoneTiles);

        var composite = groundMap.GetComponent<CompositeCollider2D>();
        if (composite != null)
            composite.GenerateGeometry();

        // Player starts deep inside the underground cave shaft climbing up from Level 2
        GameObject startRespawn = new GameObject("StartRespawnPoint");
        startRespawn.transform.SetParent(checkpointsParent);
        startRespawn.transform.position = new Vector3(2.5f, -9.0f, 0f);
        ConfigurePlayer(startRespawn.transform);

        ConfigureGlobalLight();
        SetupParallaxBackgrounds();

        PlacePropsAndWater(propsParent, lightsParent);
        PlaceMovingPlatforms(movingParent);
        PlaceHazards(hazardsParent);
        PlaceCheckpoints(checkpointsParent, lightsParent);
        PlaceEnemies(enemiesParent, waypointsParent);
        PlacePickups(pickupsParent);
        PlaceDialogueTriggers(dialogueParent);
        PlaceAlienPortal(root.transform, lightsParent, audioParent, level4BuildIndex);
        ConfigureAudio(audioParent);

        EditorSceneManager.MarkSceneDirty(level3);
        EditorSceneManager.SaveScene(level3);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Level3JungleBuilder] Successfully built EPIC Level 3 (8 Chapters, ~655 tiles wide, Koha squads, Pyramid+Catacombs, 11 Moving Platforms, 7 Checkpoints) -> {Level3ScenePath}. Portal targets build index {level4BuildIndex}.");
    }

    private static void ConfigureCustomSpriteImporters()
    {
        string[] files = { "mayan_pillar.png", "temple_arch.png", "alien_portal.png", "jungle_vines.png", "jungle_spikes.png" };
        AssetDatabase.Refresh();
        foreach (string file in files)
        {
            string path = $"{CustomArtFolder}/{file}";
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

    private static void CopyUiFromLevel2IfMissing(Scene level3)
    {
        bool hasDialogue = Object.FindObjectOfType<DialogueManager>(true) != null;
        bool hasPause = Object.FindObjectOfType<PauseMenu>(true) != null;
        if (hasDialogue && hasPause) return;

        var level3GlobalLights = Object.FindObjectsOfType<Light2D>(true)
            .Where(l => l.lightType == Light2D.LightType.Global && l.enabled)
            .ToList();
        foreach (var l in level3GlobalLights) l.enabled = false;

        Scene level2 = EditorSceneManager.OpenScene(Level2ScenePath, OpenSceneMode.Additive);
        foreach (GameObject rootObj in level2.GetRootGameObjects())
        {
            bool wantsCopy = (!hasDialogue && rootObj.GetComponentInChildren<DialogueManager>(true) != null)
                          || (!hasPause && rootObj.GetComponentInChildren<PauseMenu>(true) != null);
            if (!wantsCopy) continue;

            GameObject clone = Object.Instantiate(rootObj);
            clone.name = rootObj.name;
            SceneManager.MoveGameObjectToScene(clone, level3);
        }
        EditorSceneManager.CloseScene(level2, true);

        foreach (var l in level3GlobalLights) l.enabled = true;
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

        EnableOrAdd(Level3ScenePath);
        EnableOrAdd(Level4ScenePath);
        EditorBuildSettings.scenes = list.ToArray();

        int enabledIdx = 0;
        foreach (var s in list)
        {
            if (!s.enabled) continue;
            if (s.path == Level4ScenePath) return enabledIdx;
            enabledIdx++;
        }
        return 0;
    }

    private static Dictionary<int, TileBase> LoadForestTiles()
    {
        var dict = new Dictionary<int, TileBase>();
        for (int i = 0; i <= 41; i++)
        {
            var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{ForestTilesFolder}/Tileset_{i}.asset");
            if (t != null) dict[i] = t;
        }
        return dict;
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

    private static Tilemap FindOrCreateTilemap(Transform grid, string name, string sortingLayer, int orderInLayer, bool withCollider)
    {
        Transform existing = grid.Find(name);
        GameObject go = existing != null ? existing.gameObject : new GameObject(name);
        if (existing == null) go.transform.SetParent(grid, false);

        Tilemap tm = go.GetComponent<Tilemap>();
        if (tm == null) tm = go.AddComponent<Tilemap>();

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
                light.color = new Color(0.78f, 0.90f, 0.82f, 1f);
                light.intensity = 0.68f;
                EditorUtility.SetDirty(light);
                return;
            }
        }
    }

    // ==================== TILEMAP PAINTING HELPERS ====================

    private static void FillGrassPlatform(Tilemap tm, Dictionary<int, TileBase> tiles, int xStart, int xEnd, int yTop, int depth = 6)
    {
        for (int x = xStart; x <= xEnd; x++)
        {
            int topIdx = (x == xStart && x == xEnd) ? 20 : (x == xStart ? 0 : (x == xEnd ? 2 : 1));
            int midIdx = (x == xStart) ? 8 : (x == xEnd ? 10 : 9);
            tm.SetTile(new Vector3Int(x, yTop, 0), tiles[topIdx]);
            for (int d = 1; d < depth; d++)
                tm.SetTile(new Vector3Int(x, yTop - d, 0), tiles[midIdx]);
        }
    }

    private static void FillStonePlatform(Tilemap tm, Dictionary<int, TileBase> stoneTiles, int xStart, int xEnd, int yTop, int depth = 6)
    {
        // Uses vivid mossy ancient Mayan stone bricks from UndergroundLevel/Basement (48 PPU = 1x1 unit!)
        for (int x = xStart; x <= xEnd; x++)
        {
            if (depth == 1)
            {
                int idx = (x == xStart) ? 40 : (x == xEnd ? 43 : ((x % 3 == 0) ? 54 : 41));
                if (stoneTiles.TryGetValue(idx, out var t)) tm.SetTile(new Vector3Int(x, yTop, 0), t);
                continue;
            }

            int topIdx = (x == xStart) ? 0 : (x == xEnd ? 3 : ((x % 4 == 0) ? 54 : ((x % 2 == 0) ? 1 : 2)));
            int midIdx = (x == xStart) ? 10 : (x == xEnd ? 13 : ((x % 5 == 0) ? 59 : 12));
            if (stoneTiles.TryGetValue(topIdx, out var tt)) tm.SetTile(new Vector3Int(x, yTop, 0), tt);
            for (int d = 1; d < depth; d++)
            {
                int fillIdx = (d == depth - 1 && x > xStart && x < xEnd) ? 22 : midIdx;
                if (stoneTiles.TryGetValue(fillIdx, out var mt)) tm.SetTile(new Vector3Int(x, yTop - d, 0), mt);
            }
        }
    }

    private static void FillCaveBlock(Tilemap tm, Dictionary<int, TileBase> tiles, int xStart, int xEnd, int yBottom, int yTop)
    {
        bool isBasement = tiles.ContainsKey(66);
        for (int x = xStart; x <= xEnd; x++)
        {
            for (int y = yBottom; y <= yTop; y++)
            {
                int idx;
                if (isBasement)
                {
                    idx = ((x + y) % 3 == 0) ? 67 : 66;
                }
                else
                {
                    idx = 30;
                    if (y == yTop) idx = (x == xStart) ? 21 : (x == xEnd ? 23 : 22);
                    else if (y == yBottom) idx = (x == xStart) ? 37 : (x == xEnd ? 39 : 38);
                    else if (x == xStart) idx = 29;
                    else if (x == xEnd) idx = 31;
                }
                if (tiles.TryGetValue(idx, out var t)) tm.SetTile(new Vector3Int(x, y, 0), t);
            }
        }
    }

    // ==================== CHAPTER 1: CAVE ASCENT & JUNGLE EMERGENCE (x = -12..78) ====================
    private static void PaintChapter1CaveAscentAndEmergence(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Deep cave shaft seal & background rock (climbing out of Level 2!)
        FillCaveBlock(ground, tiles, -12, -1, -18, 16);
        FillCaveBlock(ground, tiles, 0, 26, -18, -12);
        FillCaveBlock(ground, tiles, 0, 22, 8, 16);
        FillCaveBlock(bg, tiles, 0, 25, -12, 8);

        // Stepped cave ascent ledges (-11 -> -9 -> -7 -> -5 -> -3 -> -1 -> +1 -> +3)
        FillCaveBlock(ground, tiles, 8, 13, -10, -9);
        FillCaveBlock(ground, tiles, 16, 21, -8, -7);
        FillCaveBlock(ground, tiles, 10, 15, -6, -5);
        FillCaveBlock(ground, tiles, 17, 23, -4, -3);
        FillCaveBlock(ground, tiles, 24, 30, -2, -1); // Cave mouth threshold!

        // Sunlit Jungle Emergence & Cliffside
        FillGrassPlatform(ground, tiles, 31, 46, 0, 10);
        FillGrassPlatform(ground, tiles, 35, 40, 2, 1);
        FillGrassPlatform(ground, tiles, 49, 57, 2, 10);
        FillGrassPlatform(ground, tiles, 52, 56, 4, 1); // Koha lookout ledge
        FillGrassPlatform(ground, tiles, 60, 78, 3, 12); // Approach to Ravine (Checkpoint 1)
        FillGrassPlatform(ground, tiles, 64, 70, 6, 1);
    }

    // ==================== CHAPTER 2: OVERGROWN RAVINE & SUNKEN HOLLOW (x = 79..158) ====================
    private static void PaintChapter2OvergrownRavineAndHollow(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Deep Sunken Hollow floor (y = -9) with underground stream & secret alcove
        FillCaveBlock(ground, tiles, 80, 146, -16, -10);
        FillCaveBlock(bg, tiles, 92, 126, -9, -2);

        // Lower Hollow stepping stones & climb-out
        FillGrassPlatform(ground, tiles, 82, 88, -7, 3);
        FillGrassPlatform(ground, tiles, 91, 100, -9, 2); // Hollow ambush floor (Koha + spikes)
        FillGrassPlatform(ground, tiles, 103, 114, -8, 2); // Secret pickup vault under bridge
        FillGrassPlatform(ground, tiles, 117, 125, -6, 4);
        FillGrassPlatform(ground, tiles, 128, 135, -4, 6);
        FillGrassPlatform(ground, tiles, 138, 144, -2, 8);
        FillGrassPlatform(ground, tiles, 146, 158, 0, 10); // Ravine exit (Checkpoint 2)

        // Mid Ravine Bridges (y = 1..3)
        FillGrassPlatform(ground, tiles, 82, 87, 2, 1);
        FillGrassPlatform(ground, tiles, 93, 101, 1, 1);
        FillGrassPlatform(ground, tiles, 108, 116, 2, 1);
        FillGrassPlatform(ground, tiles, 123, 131, 1, 1);
        FillGrassPlatform(ground, tiles, 137, 143, 2, 1);

        // High Canopy Treetop Route (y = 6..10)
        FillGrassPlatform(ground, tiles, 86, 91, 6, 1);
        FillGrassPlatform(ground, tiles, 95, 101, 8, 1);
        FillGrassPlatform(ground, tiles, 105, 112, 10, 1); // High Koha + HealthPickup
        FillGrassPlatform(ground, tiles, 116, 122, 8, 1);
        FillGrassPlatform(ground, tiles, 126, 132, 6, 1);
        FillGrassPlatform(ground, tiles, 136, 141, 4, 1);
    }

    // ==================== CHAPTER 3: GREAT WATERFALL CLIFFS & RIVER GORGE (x = 159..254) ====================
    private static void PaintChapter3WaterfallCliffsAndGorge(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Deep gorge bed below waterfalls
        FillCaveBlock(ground, tiles, 159, 248, -20, -15);

        // LOWER ROUTE: Sunken Grotto Caves beneath the waterfall (x = 178..224, y = -9)
        FillCaveBlock(ground, tiles, 178, 224, -14, -9);
        FillCaveBlock(bg, tiles, 180, 222, -8, -1);
        FillGrassPlatform(ground, tiles, 162, 169, -3, 10);
        FillGrassPlatform(ground, tiles, 172, 177, -6, 8);
        FillGrassPlatform(ground, tiles, 226, 232, -6, 8);
        FillGrassPlatform(ground, tiles, 235, 241, -3, 10);

        // MID ROUTE: River Islands & Moving Ferries (y = 0..4)
        FillGrassPlatform(ground, tiles, 162, 168, 1, 1);
        FillGrassPlatform(ground, tiles, 174, 181, 2, 2);
        FillGrassPlatform(ground, tiles, 188, 198, 1, 2); // Grotto roof island
        FillGrassPlatform(ground, tiles, 206, 216, 2, 2);
        FillGrassPlatform(ground, tiles, 224, 231, 1, 1);
        FillGrassPlatform(ground, tiles, 237, 254, 2, 14); // Ruins ridge (Checkpoint 3)

        // HIGH ROUTE: Waterfall Canopy Ascent (y = 6..18 — dramatic vertical climb!)
        FillGrassPlatform(ground, tiles, 166, 171, 6, 1);
        FillGrassPlatform(ground, tiles, 174, 179, 8, 1);
        FillGrassPlatform(ground, tiles, 182, 188, 10, 1);
        FillGrassPlatform(ground, tiles, 191, 197, 12, 1);
        FillGrassPlatform(ground, tiles, 200, 208, 14, 1); // Sky waterfall lookout (HealthPickup + Koha!)
        FillGrassPlatform(ground, tiles, 212, 218, 12, 1);
        FillGrassPlatform(ground, tiles, 221, 227, 9, 1);
        FillGrassPlatform(ground, tiles, 230, 235, 6, 1);
    }

    // ==================== CHAPTER 4: MAYAN CAUSEWAY & SUNKEN PLAZA (x = 255..338) ====================
    private static void PaintChapter4MayanCausewayAndPlaza(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Ruined Stone Causeway Entrance
        FillStonePlatform(ground, tiles, 255, 272, 2, 14);
        FillStonePlatform(ground, tiles, 260, 266, 5, 1);

        // Sunken Ruin Plaza (y = -6) with towering stone viaduct above (y = 4)
        FillStonePlatform(ground, tiles, 273, 305, -7, 6);
        FillStonePlatform(bg, tiles, 276, 302, 2, 8);
        FillStonePlatform(ground, tiles, 276, 283, 3, 1);
        FillStonePlatform(ground, tiles, 288, 296, 4, 1); // Viaduct Koha patrol
        FillStonePlatform(ground, tiles, 300, 306, 2, 1);
        FillStonePlatform(ground, tiles, 275, 281, -4, 1); // Descent steps
        FillStonePlatform(ground, tiles, 299, 304, -3, 1); // Ascent steps

        // Broken Aqueduct Spans (MovingPlatform + Falling bridges)
        FillStonePlatform(ground, tiles, 308, 315, 1, 12);
        FillStonePlatform(ground, tiles, 324, 338, 0, 12); // Pyramid Courtyard (Checkpoint 4)
        FillStonePlatform(ground, tiles, 327, 333, 3, 1);
    }

    // ==================== CHAPTER 5: GREAT STEPPED MAYAN PYRAMID & CATACOMBS (x = 339..434) ====================
    private static void PaintChapter5GreatPyramidAndCatacombs(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Entry stairs into Catacombs OR up Pyramid
        FillStonePlatform(ground, tiles, 339, 348, 0, 12);

        // DEEP CATACOMB LABYRINTH (2 underground levels: y = -7 and y = -15!)
        FillStonePlatform(ground, tiles, 349, 422, -16, 5); // Bottom Catacomb floor
        FillCaveBlock(bg, tiles, 352, 418, -15, 1);
        FillStonePlatform(ground, tiles, 350, 354, -3, 1);  // Drop-in step
        FillStonePlatform(ground, tiles, 356, 372, -8, 1);  // Upper Catacomb West
        FillStonePlatform(ground, tiles, 377, 394, -8, 1);  // Upper Catacomb Center (Koha + Slime)
        FillStonePlatform(ground, tiles, 399, 416, -8, 1);  // Upper Catacomb East
        FillStonePlatform(ground, tiles, 418, 422, -4, 1);  // Climb-out step

        // GREAT 5-TIER STEPPED MAYAN PYRAMID (x = 352..418, climbing all the way to y = +18!)
        FillStonePlatform(ground, tiles, 352, 418, 1, 1);   // Tier 1 (Catacomb ceiling)
        FillStonePlatform(ground, tiles, 357, 413, 4, 3);   // Tier 2
        FillStonePlatform(ground, tiles, 362, 408, 7, 3);   // Tier 3
        FillStonePlatform(ground, tiles, 368, 402, 10, 3);  // Tier 4
        FillStonePlatform(ground, tiles, 374, 396, 13, 3);  // Tier 5
        FillStonePlatform(ground, tiles, 379, 391, 16, 3);  // Sky Summit Altar (Champion Koha + Monoliths!)
        FillStonePlatform(bg, tiles, 376, 394, 21, 5);      // Ruined summit shrine wall

        // Pyramid East Exit Courtyard (Checkpoint 5)
        FillStonePlatform(ground, tiles, 423, 434, 2, 14);
    }

    // ==================== CHAPTER 6: SHATTERED SKY-BRIDGE & ABYSSAL CHASM (x = 435..508) ====================
    private static void PaintChapter6SkyBridgeAndChasm(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Tall broken sky-pillars spanning a deep misty abyss (3 MovingPlatforms + Falling chains!)
        FillStonePlatform(ground, tiles, 437, 443, 3, 18);
        FillStonePlatform(ground, tiles, 452, 459, 5, 20);
        FillStonePlatform(ground, tiles, 454, 458, 9, 1);   // High aerial treasure perch
        FillStonePlatform(ground, tiles, 469, 476, 4, 19);
        FillStonePlatform(ground, tiles, 486, 493, 6, 21);
        FillStonePlatform(ground, tiles, 498, 512, 2, 16);  // Grand Temple Plaza (Checkpoint 6)
    }

    // ==================== CHAPTER 7: ANCIENT TEMPLE LABYRINTH & TRAP GAUNTLET (x = 513..588) ====================
    private static void PaintChapter7TempleLabyrinthGauntlet(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Tall enclosed Temple Roof & Shadowed Interior Wall
        FillStonePlatform(ground, tiles, 512, 589, 16, 4);
        FillCaveBlock(bg, tiles, 512, 589, -12, 14);

        // Entry Hall
        FillStonePlatform(ground, tiles, 513, 526, 2, 14);

        // Two-Story Trap Hall #1 (Lower spike gauntlet y = -5 vs Upper beam run y = 6)
        FillStonePlatform(ground, tiles, 527, 548, -6, 6);
        FillStonePlatform(ground, tiles, 531, 536, 1, 1);
        FillStonePlatform(ground, tiles, 540, 545, 2, 1);
        FillStonePlatform(ground, tiles, 530, 546, 7, 1);   // Upper secret beam (HealthPickup)

        // Central Temple Chamber (Koha + Slime + vertical lift)
        FillStonePlatform(ground, tiles, 549, 562, 0, 12);
        FillStonePlatform(ground, tiles, 552, 559, 6, 1);

        // Sunken Spike Pit #2 + Crumbling Bridges
        FillStonePlatform(ground, tiles, 563, 578, -6, 6);
        FillStonePlatform(ground, tiles, 569, 572, 1, 1);
        FillStonePlatform(ground, tiles, 579, 588, 0, 12);  // Pre-Sanctum Checkpoint 7
    }

    // ==================== CHAPTER 8: SANCTUM GUARDIAN ARENA & ALIEN PORTAL (x = 589..650) ====================
    private static void PaintChapter8SanctumArenaAndPortal(Tilemap ground, Tilemap bg, Dictionary<int, TileBase> tiles)
    {
        // Massive vaulted Sanctum Ceiling & Right Seal Wall
        FillStonePlatform(ground, tiles, 588, 650, 18, 4);
        FillStonePlatform(ground, tiles, 646, 652, 18, 28);
        FillCaveBlock(bg, tiles, 588, 646, -4, 16);

        // Grand Multi-Tiered Guardian Arena (x = 589..626)
        FillStonePlatform(ground, tiles, 589, 626, 0, 10);
        FillStonePlatform(ground, tiles, 595, 601, 3, 1);   // West battle platform
        FillStonePlatform(ground, tiles, 605, 611, 6, 1);   // Center high perch
        FillStonePlatform(ground, tiles, 615, 621, 3, 1);   // East battle platform

        // Stepped Alien Portal Altar (x = 627..646)
        FillStonePlatform(ground, tiles, 627, 646, 2, 12);
        FillStonePlatform(ground, tiles, 631, 645, 4, 2);
    }

    // ==================== PARALLAX BACKGROUNDS ====================
    private static void SetupParallaxBackgrounds()
    {
        string[] bgNames = { "BG1", "BG2", "BG3" };
        Color[] tints =
        {
            new Color(0.66f, 0.86f, 0.74f, 1f),
            new Color(0.54f, 0.78f, 0.66f, 1f),
            new Color(0.42f, 0.68f, 0.58f, 1f)
        };

        for (int i = 0; i < bgNames.Length; i++)
        {
            GameObject bg = GameObject.Find(bgNames[i]);
            if (bg == null) continue;

            var sr = bg.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = tints[i];
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(820f, sr.sprite != null ? sr.sprite.bounds.size.y * 2.4f : 48f);
            }
            bg.transform.position = new Vector3(315f, 4f, bg.transform.position.z);
            EditorUtility.SetDirty(bg);
        }
    }

    // ==================== PROPS, LIGHTING & WATER ====================
    private static void PlacePropsAndWater(Transform propsParent, Transform lightsParent)
    {
        Sprite[] decorSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/freecutetileset/Decors.png").OfType<Sprite>().ToArray();
        Sprite treeSprite = decorSprites.OrderByDescending(s => s.rect.height).FirstOrDefault();
        Sprite bushSprite = decorSprites.FirstOrDefault(s => s != treeSprite && s.rect.width > 12);

        Sprite pillarSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CustomArtFolder}/mayan_pillar.png");
        Sprite archSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CustomArtFolder}/temple_arch.png");
        Sprite vinesSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CustomArtFolder}/jungle_vines.png");

        // Cave shaft crystal lights & golden exit sunbeam
        CreatePointLight(lightsParent, "CaveStartGlow", new Vector3(4f, -7f, 0f), new Color(0.30f, 0.85f, 1f), 1.1f, 8f);
        CreatePointLight(lightsParent, "CaveMidGlow", new Vector3(16f, -3f, 0f), new Color(0.35f, 0.90f, 1f), 1.0f, 8f);
        CreatePointLight(lightsParent, "CaveExitSunbeam", new Vector3(29f, 4f, 0f), new Color(1f, 0.95f, 0.72f), 2.0f, 12f);

        // Lush Jungle Trees & Bushes (Chapters 1-3)
        Vector2[] treePos =
        {
            new Vector2(34f, 3.2f), new Vector2(43f, 3.2f), new Vector2(53f, 5.2f), new Vector2(63f, 6.2f), new Vector2(73f, 6.2f),
            new Vector2(97f, 4.2f), new Vector2(112f, 5.2f), new Vector2(127f, 4.2f), new Vector2(150f, 3.2f), new Vector2(155f, 3.2f),
            new Vector2(177f, 5.2f), new Vector2(193f, 4.2f), new Vector2(211f, 5.2f), new Vector2(241f, 5.2f), new Vector2(249f, 5.2f)
        };
        for (int i = 0; i < treePos.Length; i++)
            if (treeSprite != null)
                CreateSpriteProp(propsParent, $"JungleTree_{i + 1}", treeSprite, new Vector3(treePos[i].x, treePos[i].y, 0f), "Background", 1, new Vector3(1.55f, 1.55f, 1f));

        Vector2[] bushPos =
        {
            new Vector2(36f, 1.4f), new Vector2(45f, 1.4f), new Vector2(66f, 4.4f), new Vector2(75f, 4.4f),
            new Vector2(85f, -5.6f), new Vector2(106f, -6.6f), new Vector2(148f, 1.4f), new Vector2(190f, 2.4f),
            new Vector2(209f, 3.4f), new Vector2(244f, 3.4f), new Vector2(252f, 3.4f)
        };
        for (int i = 0; i < bushPos.Length; i++)
            if (bushSprite != null)
                CreateSpriteProp(propsParent, $"JungleBush_{i + 1}", bushSprite, new Vector3(bushPos[i].x, bushPos[i].y, 0f), "Background", 2, new Vector3(1.25f, 1.25f, 1f));

        // Hanging Jungle Vines + Bioluminescent Canopy Lights
        Vector2[] vinePos =
        {
            new Vector2(32f, 8.5f), new Vector2(58f, 9.5f), new Vector2(84f, 11f), new Vector2(102f, 13f), new Vector2(120f, 11f),
            new Vector2(142f, 8.5f), new Vector2(170f, 12f), new Vector2(188f, 15f), new Vector2(205f, 18f), new Vector2(224f, 14f),
            new Vector2(245f, 10f), new Vector2(266f, 10f), new Vector2(292f, 9f), new Vector2(342f, 9f), new Vector2(430f, 10f),
            new Vector2(506f, 11f), new Vector2(525f, 14f), new Vector2(555f, 14f), new Vector2(575f, 14f)
        };
        for (int i = 0; i < vinePos.Length; i++)
        {
            if (vinesSprite != null)
                CreateSpriteProp(propsParent, $"JungleVines_{i + 1}", vinesSprite, new Vector3(vinePos[i].x, vinePos[i].y, 0f), "Above Layer", 1, new Vector3(1.3f, 1.3f, 1f));
            if (i % 2 == 0)
                CreatePointLight(lightsParent, $"CanopyGlow_{i + 1}", new Vector3(vinePos[i].x, vinePos[i].y - 2.5f, 0f), new Color(0.45f, 1f, 0.78f), 0.85f, 7.5f);
        }

        // Underground Hollow, Grotto & Catacomb Atmospheric Lights
        Vector3[] cavernLights =
        {
            new Vector3(95f, -6f, 0f), new Vector3(110f, -5f, 0f), new Vector3(124f, -3f, 0f),
            new Vector3(186f, -6f, 0f), new Vector3(202f, -6f, 0f), new Vector3(216f, -6f, 0f),
            new Vector3(362f, -12f, 0f), new Vector3(376f, -12f, 0f), new Vector3(392f, -12f, 0f), new Vector3(408f, -12f, 0f),
            new Vector3(365f, -5f, 0f), new Vector3(385f, -5f, 0f), new Vector3(406f, -5f, 0f)
        };
        for (int i = 0; i < cavernLights.Length; i++)
            CreatePointLight(lightsParent, $"CavernRuneGlow_{i + 1}", cavernLights[i], new Color(0.28f, 0.90f, 1f), 1.15f, 8.5f);

        // Water bodies across Hollow & Waterfall River Gorge (18 pools matching Level 2!)
        var waterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/2DWater/Prefabs/WaterSimple.prefab");
        if (waterPrefab != null)
        {
            // Ravine hollow stream
            for (float wx = 86f; wx <= 122f; wx += 9f)
                SpawnWater(waterPrefab, propsParent, $"HollowStream_{wx}", new Vector3(wx, -11.2f, 0f), new Vector3(2.4f, 1.4f, 1f));

            // Great River Gorge (Chapter 3)
            for (float wx = 162f; wx <= 246f; wx += 8f)
                SpawnWater(waterPrefab, propsParent, $"JungleRiver_{wx}", new Vector3(wx, -13.2f, 0f), new Vector3(2.4f, 1.8f, 1f));

            // Sunken Mayan Plaza Pool
            for (float wx = 278f; wx <= 298f; wx += 10f)
                SpawnWater(waterPrefab, propsParent, $"PlazaPool_{wx}", new Vector3(wx, -8.5f, 0f), new Vector3(2.4f, 1.4f, 1f));
        }

        // Glowing Mayan/Alien Monolith Pillars (Chapters 4-8)
        Vector2[] pillarPos =
        {
            new Vector2(257f, 5f), new Vector2(270f, 5f), new Vector2(292f, 7f), new Vector2(312f, 4f), new Vector2(335f, 3f),
            new Vector2(354f, 4f), new Vector2(366f, 10f), new Vector2(381f, 19f), new Vector2(389f, 19f), new Vector2(404f, 10f),
            new Vector2(428f, 5f), new Vector2(455f, 8f), new Vector2(489f, 9f), new Vector2(502f, 5f),
            new Vector2(520f, 5f), new Vector2(538f, 10f), new Vector2(555f, 3f), new Vector2(583f, 3f),
            new Vector2(598f, 6f), new Vector2(608f, 9f), new Vector2(618f, 6f), new Vector2(629f, 5f), new Vector2(643f, 7f)
        };
        for (int i = 0; i < pillarPos.Length; i++)
        {
            if (pillarSprite != null)
                CreateSpriteProp(propsParent, $"MayanPillar_{i + 1}", pillarSprite, new Vector3(pillarPos[i].x, pillarPos[i].y, 0f), "Background", 3, new Vector3(1.3f, 1.3f, 1f));
            CreatePointLight(lightsParent, $"RuneLight_{i + 1}", new Vector3(pillarPos[i].x, pillarPos[i].y + 0.7f, 0f), new Color(0.25f, 0.92f, 1f), 1.25f, 8f);
        }

        // Grand Ancient Temple Archway Entrance (Chapter 7 threshold)
        if (archSprite != null)
        {
            CreateSpriteProp(propsParent, "AncientTempleArchway", archSprite, new Vector3(511f, 6.4f, 0f), "Background", 4, new Vector3(2.1f, 2.1f, 1f));
            CreatePointLight(lightsParent, "TempleArchGlow", new Vector3(511f, 7.6f, 0f), new Color(0.35f, 0.95f, 1f), 1.7f, 11f);
        }
    }

    private static void SpawnWater(GameObject prefab, Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        var w = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        w.name = name;
        w.transform.SetParent(parent);
        w.transform.position = pos;
        w.transform.localScale = scale;
    }

    // ==================== 11 MOVING STONE & VINE PLATFORMS ====================
    private static void PlaceMovingPlatforms(Transform movingParent)
    {
        Sprite stoneSprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/freecutetileset/Tileset.png")
            .OfType<Sprite>()
            .FirstOrDefault(s => s.name == "Tileset_27");

        Color jungleTint = new Color(0.55f, 0.95f, 0.70f);
        Color cyanTint = new Color(0.35f, 0.92f, 1f);

        // Ch1: Cave vertical lift
        CreateMovingPlatform(movingParent, "CaveShaftLift", stoneSprite, new Vector3(6.0f, -10.0f, 0f), new Vector3(0f, 5.5f, 0f), 2.2f, cyanTint);
        // Ch2: Ravine horizontal ferry
        CreateMovingPlatform(movingParent, "RavineMidFerry", stoneSprite, new Vector3(102.5f, 2.0f, 0f), new Vector3(4.5f, 0f, 0f), 2.1f, jungleTint);
        // Ch3: Waterfall vertical lift & River ferry
        CreateMovingPlatform(movingParent, "WaterfallLift", stoneSprite, new Vector3(170.5f, 2.0f, 0f), new Vector3(0f, 6.5f, 0f), 2.3f, jungleTint);
        CreateMovingPlatform(movingParent, "RiverGorgeFerry", stoneSprite, new Vector3(200.0f, 2.0f, 0f), new Vector3(5.0f, 0f, 0f), 2.2f, jungleTint);
        // Ch4: Aqueduct ferry
        CreateMovingPlatform(movingParent, "AqueductFerry", stoneSprite, new Vector3(316.5f, 1.5f, 0f), new Vector3(6.5f, 0f, 0f), 2.4f, cyanTint);
        // Ch5: Pyramid West vertical lift + Catacomb East exit lift
        CreateMovingPlatform(movingParent, "PyramidAscentLift", stoneSprite, new Vector3(350.0f, 1.5f, 0f), new Vector3(0f, 6.0f, 0f), 2.2f, cyanTint);
        CreateMovingPlatform(movingParent, "CatacombExitLift", stoneSprite, new Vector3(420.5f, -14.0f, 0f), new Vector3(0f, 10.5f, 0f), 2.8f, cyanTint);
        // Ch6: 3 Abyssal Sky-Bridge ferries
        CreateMovingPlatform(movingParent, "SkyBridgeFerry_1", stoneSprite, new Vector3(444.5f, 4.0f, 0f), new Vector3(6.5f, 1.0f, 0f), 2.5f, cyanTint);
        CreateMovingPlatform(movingParent, "SkyBridgeFerry_2", stoneSprite, new Vector3(460.5f, 5.0f, 0f), new Vector3(7.0f, -1.0f, 0f), 2.6f, cyanTint);
        CreateMovingPlatform(movingParent, "SkyBridgeFerry_3", stoneSprite, new Vector3(477.5f, 4.5f, 0f), new Vector3(7.0f, 1.5f, 0f), 2.6f, cyanTint);
        // Ch7: Temple Gauntlet vertical lift to secret beam
        CreateMovingPlatform(movingParent, "TempleSecretLift", stoneSprite, new Vector3(550.5f, 1.0f, 0f), new Vector3(0f, 6.0f, 0f), 2.2f, cyanTint);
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
        sr.color = Color.Lerp(Color.white, glowColor, 0.25f);
        sr.sortingLayerName = "Ground";
        sr.sortingOrder = 4;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, 1f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var mp = go.AddComponent<MovingPlatform>();
        mp.moveOffset = offset;
        mp.speed = speed;
        mp.waitTime = 0.55f;

        CreatePointLight(go.transform, $"{name}_Glow", Vector3.zero, glowColor, 0.9f, 3.8f);
    }

    // ==================== HAZARDS (SPIKES, FALLING BRIDGES, PIT KILL ZONE) ====================
    private static void PlaceHazards(Transform hazardsParent)
    {
        Sprite spikesSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CustomArtFolder}/jungle_spikes.png");
        AudioClip rockHitClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/hit-rock-02-266304.mp3");

        Vector2[] spikePositions =
        {
            // Ch1 & Ch2
            new Vector2(44f, 1.4f), new Vector2(68f, 4.4f), new Vector2(93f, -7.6f), new Vector2(98f, -7.6f),
            new Vector2(119f, -4.6f), new Vector2(131f, -2.6f),
            // Ch3 Grotto & River
            new Vector2(183f, -7.6f), new Vector2(196f, -7.6f), new Vector2(212f, -7.6f), new Vector2(194f, 2.4f), new Vector2(211f, 3.4f),
            // Ch4 Sunken Plaza
            new Vector2(279f, -5.6f), new Vector2(286f, -5.6f), new Vector2(294f, -5.6f), new Vector2(268f, 3.4f),
            // Ch5 Pyramid Catacombs & Tiers
            new Vector2(360f, -14.6f), new Vector2(372f, -14.6f), new Vector2(384f, -14.6f), new Vector2(398f, -14.6f), new Vector2(410f, -14.6f),
            new Vector2(364f, -6.6f), new Vector2(386f, -6.6f), new Vector2(406f, -6.6f),
            // Ch7 Temple Trap Gauntlet
            new Vector2(529f, -4.6f), new Vector2(534f, -4.6f), new Vector2(540f, -4.6f), new Vector2(546f, -4.6f),
            new Vector2(565f, -4.6f), new Vector2(570f, -4.6f), new Vector2(575f, -4.6f)
        };

        for (int i = 0; i < spikePositions.Length; i++)
        {
            GameObject spike = new GameObject($"JungleSpikes_{i + 1}");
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
            audio.clip = rockHitClip;
            audio.playOnAwake = false;

            var trap = spike.AddComponent<Traps>();
            var so = new SerializedObject(trap);
            so.FindProperty("damage").intValue = 25;
            so.FindProperty("trapHitSound").objectReferenceValue = audio;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Collapsing Falling Platforms across Ravine, River Gorge, Aqueduct, Sky-Bridge & Temple
        var fallingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Falling.prefab");
        if (fallingPrefab != null)
        {
            Vector2[] fallingPositions =
            {
                new Vector2(90f, 2.0f), new Vector2(119f, 2.0f), new Vector2(134f, 2.0f),
                new Vector2(171f, 2.0f), new Vector2(184.5f, 2.0f), new Vector2(220f, 2.0f), new Vector2(234f, 2.0f),
                new Vector2(285.5f, 3.8f), new Vector2(298f, 3.2f),
                new Vector2(449f, 4.5f), new Vector2(465f, 4.8f), new Vector2(482f, 5.2f), new Vector2(495.5f, 4.0f),
                new Vector2(528.5f, 1.5f), new Vector2(538f, 1.8f), new Vector2(565.5f, 1.0f), new Vector2(575f, 1.0f)
            };
            for (int i = 0; i < fallingPositions.Length; i++)
            {
                var fp = (GameObject)PrefabUtility.InstantiatePrefab(fallingPrefab);
                fp.name = $"FallingRuinBridge_{i + 1}";
                fp.transform.SetParent(hazardsParent);
                fp.transform.position = new Vector3(fallingPositions[i].x, fallingPositions[i].y, 0f);
            }
        }

        // Pit Death / Kill Zone across entire 660-unit span
        GameObject pit = new GameObject("PitKillZone");
        pit.transform.SetParent(hazardsParent);
        pit.transform.position = new Vector3(320f, -21.5f, 0f);
        var pitCol = pit.AddComponent<BoxCollider2D>();
        pitCol.isTrigger = true;
        pitCol.size = new Vector2(720f, 2.5f);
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
            new Vector3(75.0f, 5.5f, 0f),   // CP1: Entering Overgrown Ravine
            new Vector3(155.0f, 2.5f, 0f),  // CP2: Entering Waterfall River Gorge
            new Vector3(250.0f, 4.5f, 0f),  // CP3: Entering Mayan Causeway
            new Vector3(335.0f, 2.5f, 0f),  // CP4: Before Great Stepped Pyramid
            new Vector3(431.0f, 4.5f, 0f),  // CP5: Before Abyssal Sky-Bridge
            new Vector3(506.0f, 4.5f, 0f),  // CP6: Outside Grand Temple Arch
            new Vector3(585.0f, 2.5f, 0f)   // CP7: Before Sanctum Guardian Arena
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
                sr.color = new Color(0.45f, 1f, 0.85f, 1f);
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 5;
                cp.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            }

            var col = cp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.5f, 4.0f);

            var script = cp.AddComponent<Checkpoint>();
            script.floatingSpeed = 2f;
            script.floatingHeight = 0.25f;

            CreatePointLight(lightsParent, $"CheckpointLight_{i + 1}", cpPositions[i], new Color(0.35f, 1f, 0.8f), 1.2f, 6f);
        }
    }

    // ==================== ENEMIES (~50 ENCOUNTERS WITH KOHA SQUADS!) ====================
    private static void PlaceEnemies(Transform enemiesParent, Transform waypointsParent)
    {
        var kohaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Koha/Koha.prefab");
        var frogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Frog/green/green_0.prefab");
        var slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Slimes/Blue/Slime Blue.prefab");
        var batPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/Bat/BatEnemy.prefab");
        var eyePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/FlyingEye/FlyingEye.prefab");

        // Chapter 1: Cave & Jungle Edge
        SpawnEnemy(frogPrefab, "Ch1_Frog_1", new Vector3(38f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch1_Koha_Scout", new Vector3(54f, 6.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch1_Slime_1", new Vector3(66f, 5.0f, 0f), enemiesParent);

        // Chapter 2: Overgrown Ravine & Hollow
        SpawnEnemy(kohaPrefab, "Ch2_HollowKoha", new Vector3(95f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(frogPrefab, "Ch2_HollowFrog", new Vector3(110f, -6.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch2_MidSlime", new Vector3(112f, 3.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch2_CanopyKoha", new Vector3(109f, 11.8f, 0f), enemiesParent);
        SpawnEnemy(frogPrefab, "Ch2_ExitFrog", new Vector3(150f, 2.0f, 0f), enemiesParent);

        // Chapter 3: Waterfall Cliffs & River Gorge
        SpawnEnemy(kohaPrefab, "Ch3_GrottoKoha_1", new Vector3(190f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch3_GrottoSlime", new Vector3(205f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_GrottoKoha_2", new Vector3(218f, -7.2f, 0f), enemiesParent);
        SpawnEnemy(frogPrefab, "Ch3_RiverFrog", new Vector3(177f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch3_RiverSlime", new Vector3(210f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_WaterfallSummitKoha", new Vector3(204f, 15.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch3_RidgeKoha", new Vector3(244f, 4.0f, 0f), enemiesParent);

        // Chapter 4: Mayan Causeway & Plaza
        SpawnEnemy(kohaPrefab, "Ch4_CausewayKoha", new Vector3(264f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch4_ViaductKoha", new Vector3(292f, 5.8f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch4_PlazaSlime_1", new Vector3(283f, -5.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch4_PlazaKoha", new Vector3(291f, -5.2f, 0f), enemiesParent);
        SpawnEnemy(frogPrefab, "Ch4_AqueductFrog", new Vector3(312f, 3.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch4_CourtyardKoha", new Vector3(330f, 2.0f, 0f), enemiesParent);

        // Chapter 5: Great Pyramid & Deep Catacombs
        SpawnEnemy(kohaPrefab, "Ch5_Tier2Koha", new Vector3(365f, 5.8f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch5_Tier3Slime", new Vector3(400f, 8.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_PyramidChampionKoha", new Vector3(385f, 17.8f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_CatacombUpperKoha", new Vector3(384f, -6.2f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch5_CatacombUpperSlime", new Vector3(408f, -6.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_CatacombDeepKoha_1", new Vector3(368f, -14.2f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch5_CatacombDeepKoha_2", new Vector3(394f, -14.2f, 0f), enemiesParent);
        SpawnEnemy(frogPrefab, "Ch5_EastExitFrog", new Vector3(427f, 4.0f, 0f), enemiesParent);

        // Chapter 6: Sky-Bridge Chasm
        SpawnEnemy(kohaPrefab, "Ch6_SkyPillarKoha_1", new Vector3(456f, 7.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch6_SkyPillarSlime", new Vector3(472f, 6.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch6_SkyPillarKoha_2", new Vector3(489f, 8.0f, 0f), enemiesParent);

        // Chapter 7: Temple Trap Gauntlet
        SpawnEnemy(kohaPrefab, "Ch7_TempleHallKoha", new Vector3(520f, 4.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch7_TempleCenterKoha", new Vector3(555f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch7_TempleCenterSlime", new Vector3(558f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch7_TempleUpperKoha", new Vector3(538f, 8.8f, 0f), enemiesParent);

        // Chapter 8: Grand Sanctum Guardian Arena (Climax!)
        SpawnEnemy(kohaPrefab, "Ch8_SanctumKoha_West", new Vector3(598f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch8_SanctumKoha_Center", new Vector3(608f, 8.0f, 0f), enemiesParent);
        SpawnEnemy(kohaPrefab, "Ch8_SanctumKoha_East", new Vector3(618f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch8_SanctumSlime_1", new Vector3(603f, 2.0f, 0f), enemiesParent);
        SpawnEnemy(slimePrefab, "Ch8_SanctumSlime_2", new Vector3(613f, 2.0f, 0f), enemiesParent);

        // Flying Patrols (Bats & FlyingEyes with waypoints across all 8 chapters)
        SpawnFlyingEnemy(batPrefab, "Ch1_CaveBat", new Vector3(18f, -1f, 0f), new[] { new Vector3(11f, -1f, 0f), new Vector3(24f, 1f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch2_RavineBat", new Vector3(95f, 5f, 0f), new[] { new Vector3(85f, 5f, 0f), new Vector3(106f, 6f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch2_CanopyEye", new Vector3(120f, 11f, 0f), new[] { new Vector3(110f, 11.5f, 0f), new Vector3(132f, 9f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch3_WaterfallBat", new Vector3(182f, 14f, 0f), new[] { new Vector3(172f, 12f, 0f), new Vector3(195f, 16f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch3_GorgeEye", new Vector3(218f, 15f, 0f), new[] { new Vector3(206f, 16f, 0f), new Vector3(232f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch4_PlazaEye", new Vector3(290f, 9f, 0f), new[] { new Vector3(276f, 8f, 0f), new Vector3(305f, 9f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch5_PyramidEye_1", new Vector3(372f, 16f, 0f), new[] { new Vector3(358f, 13f, 0f), new Vector3(386f, 21f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch5_PyramidEye_2", new Vector3(398f, 16f, 0f), new[] { new Vector3(386f, 21f, 0f), new Vector3(412f, 13f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch5_CatacombBat", new Vector3(385f, -11f, 0f), new[] { new Vector3(362f, -11f, 0f), new Vector3(410f, -11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch6_SkyBridgeEye_1", new Vector3(452f, 11f, 0f), new[] { new Vector3(440f, 9f, 0f), new Vector3(466f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch6_SkyBridgeBat_2", new Vector3(480f, 10f, 0f), new[] { new Vector3(468f, 9f, 0f), new Vector3(494f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(batPrefab, "Ch7_TempleBat", new Vector3(538f, 5f, 0f), new[] { new Vector3(528f, 5f, 0f), new Vector3(548f, 5f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch7_TempleEye", new Vector3(570f, 7f, 0f), new[] { new Vector3(560f, 6f, 0f), new Vector3(580f, 7f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch8_SanctumEye_West", new Vector3(600f, 10f, 0f), new[] { new Vector3(592f, 9f, 0f), new Vector3(612f, 11f, 0f) }, enemiesParent, waypointsParent);
        SpawnFlyingEnemy(eyePrefab, "Ch8_SanctumEye_East", new Vector3(616f, 10f, 0f), new[] { new Vector3(606f, 11f, 0f), new Vector3(624f, 9f, 0f) }, enemiesParent, waypointsParent);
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

    // ==================== 16 HEALTH PICKUPS (MATCHING LEVEL 2) ====================
    private static void PlacePickups(Transform pickupsParent)
    {
        var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Objects/HealthPickup.prefab");
        if (pickupPrefab == null) return;

        Vector2[] positions =
        {
            new Vector2(37.5f, 3.6f),   // Ch1 cliff
            new Vector2(67.0f, 7.6f),   // Ch1 canopy shelf
            new Vector2(108.5f, -6.4f), // Ch2 secret hollow vault
            new Vector2(108.5f, 11.6f), // Ch2 high treetop cache
            new Vector2(198.0f, -7.4f), // Ch3 sunken grotto cache
            new Vector2(204.0f, 15.6f), // Ch3 waterfall sky lookout
            new Vector2(263.0f, 6.6f),  // Ch4 causeway ledge
            new Vector2(289.0f, -5.4f), // Ch4 sunken plaza
            new Vector2(330.0f, 4.6f),  // Ch4 courtyard
            new Vector2(385.0f, 17.6f), // Ch5 pyramid summit altar
            new Vector2(385.0f, -6.4f), // Ch5 upper catacomb
            new Vector2(380.0f, -14.4f),// Ch5 deep catacomb vault
            new Vector2(456.0f, 10.6f), // Ch6 sky-bridge aerial perch
            new Vector2(538.0f, 8.6f),  // Ch7 secret temple ceiling beam
            new Vector2(582.0f, 2.0f),  // Ch7 pre-sanctum heal
            new Vector2(608.0f, 7.6f)   // Ch8 mid-arena perch heal
        };
        for (int i = 0; i < positions.Length; i++)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab);
            p.name = $"HealthPickup_{i + 1}";
            p.transform.SetParent(pickupsParent);
            p.transform.position = new Vector3(positions[i].x, positions[i].y, 0f);
        }
    }

    // ==================== 5 STORY DIALOGUE TRIGGERS ====================
    private static void PlaceDialogueTriggers(Transform dialogueParent)
    {
        CreateDialogueTrigger(dialogueParent, "Dialogue_1_CaveExit", new Vector3(31.0f, 2.5f, 0f),
            new[]
            {
                ("Kapila", "Whoa... I finally climbed out of those underground tunnels!"),
                ("Kapila", "Wait — this isn't the city. A massive uncharted jungle? And I can already spot Koha warriors up on those cliffs...")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_2_WaterfallLookout", new Vector3(244.0f, 4.5f, 0f),
            new[]
            {
                ("Kapila", "Look past the waterfall ridge... an entire abandoned ancient city buried in the jungle!"),
                ("Kapila", "Pyramids, stone causeways... somebody built a fortress out here centuries ago.")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_3_AlienGlyphs", new Vector3(260.0f, 4.5f, 0f),
            new[]
            {
                ("Kapila", "Hold on... those glowing cyan markings carved into the Mayan pillars..."),
                ("Kapila", "They match the blue aliens I saw underground! That giant pyramid ahead has both a sky summit and deep catacombs beneath it.")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_4_TempleEntrance", new Vector3(516.0f, 4.5f, 0f),
            new[]
            {
                ("Kapila", "Inside the ancient temple at last... the whole stone chamber is humming with energy."),
                ("Kapila", "Watch for traps and Koha guards — whatever the aliens left behind is right ahead.")
            });

        CreateDialogueTrigger(dialogueParent, "Dialogue_5_AlienPortal", new Vector3(625.0f, 3.5f, 0f),
            new[]
            {
                ("Kapila", "A swirling alien relic portal?!"),
                ("Kapila", "So this is how the blue aliens reached Earth... Looks like the SES Team's mystery goes way beyond this world. Here goes nothing!")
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

    // ==================== ALIEN TEMPLE PORTAL -> LEVEL 4 ====================
    private static void PlaceAlienPortal(Transform root, Transform lightsParent, Transform audioParent, int level4BuildIndex)
    {
        Sprite portalSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CustomArtFolder}/alien_portal.png");
        AudioClip cosmicClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/a-dark-pulsating-cosmic-dody-153271.mp3");

        GameObject portal = new GameObject("AlienTemplePortal");
        portal.transform.SetParent(root);
        portal.transform.position = new Vector3(638.0f, 7.2f, 0f);
        portal.transform.localScale = new Vector3(1.8f, 1.8f, 1f);

        if (portalSprite != null)
        {
            var sr = portal.AddComponent<SpriteRenderer>();
            sr.sprite = portalSprite;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 4;
        }

        var col = portal.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.6f, 3.0f);

        var mover = portal.AddComponent<LevelMove_Ref>();
        mover.sceneBuildIndex = level4BuildIndex;

        var glow = CreatePointLight(portal.transform, "PortalGlowLight", Vector3.zero, new Color(0.45f, 0.88f, 1f), 2.6f, 12f);
        var pulse = portal.AddComponent<PortalPulse>();
        var pso = new SerializedObject(pulse);
        pso.FindProperty("portalLight").objectReferenceValue = glow;
        pso.ApplyModifiedPropertiesWithoutUndo();

        CreatePointLight(lightsParent, "PortalRimVioletLight", new Vector3(638.0f, 8.5f, 0f), new Color(0.74f, 0.35f, 1f), 1.7f, 10f);

        if (cosmicClip != null)
            CreateAmbientAudio(audioParent, "PortalHumAudio", cosmicClip, new Vector3(638.0f, 7.2f, 0f), 0.65f, 26f);

        // Lock portal behind Level 3 Boss: Ancient Mayan Stone Golem!
        BossArenaSetupTool.BuildBossArena(
            root,
            "Ancient Mayan Stone Golem",
            $"{BossArenaSetupTool.BossArtFolder}/mayan_golem_boss.png",
            new Vector3(616.0f, 3.0f, 0f),
            new Vector3(1.1f, 1.1f, 1f),
            400,
            25,
            new Color(0.25f, 0.95f, 1f),
            new Vector3(588.5f, 5.0f, 0f),
            new Vector3(592.0f, 5.0f, 0f),
            new Vector3(610.0f, 5.0f, 0f),
            588.0f,
            portal);

        // SES Teammate #3 (LionKolla) by the Alien Temple Portal handing Kapila the Plasma Dash Module for Level 4!
        BossArenaSetupTool.SpawnSESTeammate(
            root,
            "LionKolla",
            new Vector3(633.5f, 5.2f, 0f),
            new Color(0.88f, 0.90f, 1f, 1f),
            SESToolType.PlasmaDash,
            "Plasma Dash Module (Press Run/Shift to Dash!)",
            new[]
            {
                ("LionKolla", "You shattered the Stone Golem! That portal leads straight to Chanux Bro's alien homeworld."),
                ("LionKolla", "Take this Plasma Dash Module I built from alien salvage — tap Shift to burst forward through plasma fire and cross floating chasms!"),
                ("Kapila", "Legend, LionKolla — I'm going after Chanux Bro!")
            });
    }

    // ==================== AUDIO ====================
    private static void ConfigureAudio(Transform audioParent)
    {
        AudioClip templeMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/arcane-temple-16802.mp3");
        AudioClip caveAmbience = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/inside-a-cave-effect-240264 (1).mp3");
        AudioClip waterfallAmbience = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/waterfall-in-the-mountains_nature-sound-161925.mp3");

        GameObject musicObj = GameObject.Find("Music");
        if (musicObj != null && templeMusic != null)
        {
            var src = musicObj.GetComponent<AudioSource>();
            if (src == null) src = musicObj.AddComponent<AudioSource>();
            src.clip = templeMusic;
            src.loop = true;
            src.playOnAwake = true;
            src.volume = 0.4f;
            EditorUtility.SetDirty(src);
        }

        if (caveAmbience != null)
        {
            CreateAmbientAudio(audioParent, "CaveShaftAmbience", caveAmbience, new Vector3(12f, -5f, 0f), 0.38f, 24f);
            CreateAmbientAudio(audioParent, "CatacombAmbience", caveAmbience, new Vector3(385f, -12f, 0f), 0.38f, 40f);
        }

        if (waterfallAmbience != null)
        {
            CreateAmbientAudio(audioParent, "RavineStreamAmbience", waterfallAmbience, new Vector3(105f, -6f, 0f), 0.35f, 32f);
            CreateAmbientAudio(audioParent, "GreatWaterfallAmbience", waterfallAmbience, new Vector3(200f, 2f, 0f), 0.45f, 48f);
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
