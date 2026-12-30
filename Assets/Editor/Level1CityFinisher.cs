using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Level1CityFinisher
{
    private const string Level1ScenePath = "Assets/Scenes/Level 1 - City.unity";
    private const string Level2ScenePath = "Assets/Scenes/Level 2 - Underground Tunnels.unity";
    private const string CheckpointSpritePath = "Assets/Art/pi/Bosses/checkpoint_beacon.png";

    [MenuItem("Tools/Pie-Verse/Complete Level 1 (Post-Rooftop & City Boss)")]
    public static void CompleteLevel1PostRooftop()
    {
        BossArenaSetupTool.ConfigureBossSpriteImporters();

        int level2BuildIndex = EnsureLevel2InBuildSettings();
        Scene level1 = EditorSceneManager.OpenScene(Level1ScenePath, OpenSceneMode.Single);

        // Clean previous runs or stray misaligned City_Tech_Enforcer_ArenaRoot
        foreach (string oldName in new[] { "Level1_PostRooftopContent", "City_Tech_Enforcer_ArenaRoot" })
        {
            GameObject old = GameObject.Find(oldName);
            if (old != null) Object.DestroyImmediate(old);
        }

        // Ensure Dialogue UI & Pause Menu exist in Level 1
        CopyUiFromLevel2IfMissing(level1);

        GameObject root = new GameObject("Level1_PostRooftopContent");
        Transform propsParent = CreateGroup(root.transform, "Props");
        Transform lightsParent = CreateGroup(root.transform, "Lights");
        Transform hazardsParent = CreateGroup(root.transform, "Hazards");
        Transform checkpointsParent = CreateGroup(root.transform, "Checkpoints");
        Transform enemiesParent = CreateGroup(root.transform, "Enemies");
        Transform waypointsParent = CreateGroup(root.transform, "Waypoints");
        Transform pickupsParent = CreateGroup(root.transform, "Pickups");
        Transform dialogueParent = CreateGroup(root.transform, "DialogueTriggers");

        // 1. Wire LevelMove (804.5, -8.5) -> Level 2 (Underground Tunnels)
        GameObject levelMove = GameObject.Find("LevelMove");
        if (levelMove != null)
        {
            var mover = levelMove.GetComponent<LevelMove_Ref>();
            if (mover != null)
            {
                mover.sceneBuildIndex = level2BuildIndex;
                EditorUtility.SetDirty(mover);
            }
            CreatePointLight(lightsParent, "SewerExitBeacon", levelMove.transform.position + Vector3.up * 1.5f, new Color(0.35f, 1f, 0.55f), 2.0f, 11f);
        }

        // 2. Populate Empty Post-Rooftop City District (x = 614..760, y = -11 and overpass y = -9)
        PlaceCityPropsAndLights(propsParent, lightsParent);
        PlaceCheckpoints(checkpointsParent, lightsParent);
        PlaceHazards(hazardsParent);
        PlaceStreetEnemies(enemiesParent, waypointsParent);
        PlacePickups(pickupsParent);
        PlaceDialogueBeats(dialogueParent);

        // 3. Build City Boss Arena on the flat street plaza (x = 762..802, floor y = -11)
        //    Locks LevelMove (sewer entrance to Level 2) until the boss is defeated!
        BossArenaSetupTool.BuildBossArena(
            root.transform,
            "Street Tech Enforcer",
            $"{BossArenaSetupTool.BossArtFolder}/city_boss.png",
            new Vector3(788.0f, -8.0f, 0f),
            new Vector3(1.1f, 1.1f, 1f),
            320,
            22,
            new Color(1f, 0.55f, 0.20f),
            new Vector3(761.5f, -6.0f, 0f),
            new Vector3(765.0f, -6.0f, 0f),
            new Vector3(782.0f, -6.0f, 0f),
            761.0f,
            levelMove);

        // 4. SES Teammate #1 (ChAbhi) waiting by the sewer entrance to hand Kapila the Torch for Level 2!
        BossArenaSetupTool.SpawnSESTeammate(
            root.transform,
            "ChAbhi (SES Team)",
            new Vector3(801.5f, -9.2f, 0f),
            new Color(0.95f, 1f, 1f, 1f),
            SESToolType.Torch,
            "High-Beam Torch (Use Torch Key in Dark Sewers!)",
            new[]
            {
                ("ChAbhi", "Kapila! You actually took down that Enforcer!"),
                ("ChAbhi", "Take this High-Beam Torch — it's pitch black down in the sewers. Jonty went down there hours ago investigating the signal and hasn't come back..."),
                ("Kapila", "Jonty's down there?! Hold tight ChAbhi — I'm going to find him and get my tech back!")
            });

        EditorSceneManager.MarkSceneDirty(level1);
        EditorSceneManager.SaveScene(level1);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Level1CityFinisher] Completed Level 1 post-rooftop district (x = 614..805): added shops, neon billboards, street props, lights, enemies, traps, checkpoints & Street Tech Enforcer Boss Arena -> Level 2 (build index {level2BuildIndex})!");
    }

    private static void CopyUiFromLevel2IfMissing(Scene level1)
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
            SceneManager.MoveGameObjectToScene(clone, level1);
        }
        EditorSceneManager.CloseScene(level2, true);

        foreach (var l in globalLights) l.enabled = true;
    }

    private static int EnsureLevel2InBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();
        int idx = list.FindIndex(s => s.path == Level2ScenePath);
        if (idx >= 0) list[idx].enabled = true;
        else list.Add(new EditorBuildSettingsScene(Level2ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();

        int enabledIdx = 0;
        foreach (var s in list)
        {
            if (!s.enabled) continue;
            if (s.path == Level2ScenePath) return enabledIdx;
            enabledIdx++;
        }
        return 0;
    }

    private static void PlaceCityPropsAndLights(Transform propsParent, Transform lightsParent)
    {
        // Load authentic CityLevel sprites already in the project!
        Sprite shop1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Row/shops/Shop1.png");
        Sprite shop2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Row/shops/Shop2.png");
        Sprite shop3 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Row/shops/Shop3.png");
        Sprite ad1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Row/ad/128x64.png");
        Sprite ad2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Row/ad/128x64_2.png");
        Sprite ad3 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Row/ad/64x64.png");
        Sprite digitalBar = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Row/digital bar.png");
        Sprite bench = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Bench.png");
        Sprite barrel1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Barrel1.png");
        Sprite barrel2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Barrel2.png");
        Sprite box1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Box1.png");
        Sprite box4 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Box4.png");
        Sprite fence1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Fence1.png");
        Sprite screen1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/4 Animated objects/Screen1.png");
        Sprite bus = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Objects/Public Bus.png");

        const string propLayer = "Above2 Layer";

        // 1. Alleyway Market District (x = 618..662, floor y = -11)
        if (shop1 != null) CreateSpriteProp(propsParent, "AlleyShop_1", shop1, new Vector3(626f, -8.0f, 0f), propLayer, 1, Vector3.one * 1.8f);
        if (shop2 != null) CreateSpriteProp(propsParent, "AlleyShop_2", shop2, new Vector3(648f, -8.0f, 0f), propLayer, 1, Vector3.one * 1.8f);
        if (ad1 != null) CreateSpriteProp(propsParent, "NeonBillboard_1", ad1, new Vector3(636f, -4.5f, 0f), propLayer, 2, Vector3.one * 1.5f);
        if (bench != null) CreateSpriteProp(propsParent, "StreetBench_1", bench, new Vector3(636f, -9.8f, 0f), propLayer, 3, Vector3.one * 1.8f);
        if (barrel1 != null) CreateSpriteProp(propsParent, "StreetBarrel_1", barrel1, new Vector3(618f, -9.8f, 0f), propLayer, 3, Vector3.one * 1.8f);
        if (box1 != null) CreateSpriteProp(propsParent, "StreetBox_1", box1, new Vector3(658f, -9.8f, 0f), propLayer, 3, Vector3.one * 1.8f);

        // 2. Elevated City Overpass (x = 670..724, floor y = -9)
        if (shop3 != null) CreateSpriteProp(propsParent, "OverpassShop_3", shop3, new Vector3(682f, -6.0f, 0f), propLayer, 1, Vector3.one * 1.8f);
        if (digitalBar != null) CreateSpriteProp(propsParent, "OverpassDigitalBar", digitalBar, new Vector3(704f, -6.0f, 0f), propLayer, 1, Vector3.one * 1.6f);
        if (ad2 != null) CreateSpriteProp(propsParent, "NeonBillboard_2", ad2, new Vector3(694f, -2.5f, 0f), propLayer, 2, Vector3.one * 1.5f);
        if (fence1 != null) CreateSpriteProp(propsParent, "OverpassFence_1", fence1, new Vector3(674f, -7.8f, 0f), propLayer, 2, Vector3.one * 1.8f);
        if (fence1 != null) CreateSpriteProp(propsParent, "OverpassFence_2", fence1, new Vector3(716f, -7.8f, 0f), propLayer, 2, Vector3.one * 1.8f);
        if (barrel2 != null) CreateSpriteProp(propsParent, "OverpassBarrel", barrel2, new Vector3(720f, -7.8f, 0f), propLayer, 3, Vector3.one * 1.8f);

        // 3. Industrial Courtyard & Boss Arena Framing (x = 732..804, floor y = -11)
        if (bus != null) CreateSpriteProp(propsParent, "AbandonedCityBus", bus, new Vector3(744f, -8.3f, 0f), propLayer, 1, Vector3.one * 0.85f);
        if (ad3 != null) CreateSpriteProp(propsParent, "BossArenaSign", ad3, new Vector3(782f, -4.5f, 0f), propLayer, 2, Vector3.one * 1.8f);
        if (screen1 != null) CreateSpriteProp(propsParent, "EnforcerTerminal", screen1, new Vector3(796f, -8.5f, 0f), propLayer, 2, Vector3.one * 2.0f);
        if (box4 != null) CreateSpriteProp(propsParent, "ArenaCrate_L", box4, new Vector3(766f, -9.8f, 0f), propLayer, 3, Vector3.one * 2.0f);
        if (barrel1 != null) CreateSpriteProp(propsParent, "ArenaBarrel_R", barrel1, new Vector3(799f, -9.8f, 0f), propLayer, 3, Vector3.one * 2.0f);

        // Neon City Streetlights & Boss Arena Dramatic Lighting
        (Vector3 pos, Color col)[] streetLights =
        {
            (new Vector3(626f, -5.0f, 0f), new Color(0.30f, 0.90f, 1f)),
            (new Vector3(648f, -5.0f, 0f), new Color(1f, 0.42f, 0.78f)),
            (new Vector3(682f, -3.5f, 0f), new Color(1f, 0.75f, 0.32f)),
            (new Vector3(704f, -3.5f, 0f), new Color(0.32f, 0.92f, 1f)),
            (new Vector3(744f, -5.5f, 0f), new Color(1f, 0.72f, 0.30f)),
            (new Vector3(768f, -5.0f, 0f), new Color(1f, 0.55f, 0.22f)),
            (new Vector3(782f, -4.5f, 0f), new Color(1f, 0.35f, 0.25f)),
            (new Vector3(796f, -5.0f, 0f), new Color(0.30f, 0.95f, 1f))
        };
        for (int i = 0; i < streetLights.Length; i++)
            CreatePointLight(lightsParent, $"CityNeonLight_{i + 1}", streetLights[i].pos, streetLights[i].col, 1.7f, 12f);
    }

    private static void PlaceCheckpoints(Transform parent, Transform lightsParent)
    {
        Sprite beacon = AssetDatabase.LoadAssetAtPath<Sprite>(CheckpointSpritePath);
        Vector3[] spots =
        {
            new Vector3(662.0f, -9.5f, 0f),  // After alley before overpass
            new Vector3(756.0f, -9.5f, 0f)   // Right outside City Boss Arena
        };

        for (int i = 0; i < spots.Length; i++)
        {
            GameObject cp = new GameObject($"City_Checkpoint_{i + 1}");
            cp.transform.SetParent(parent);
            cp.transform.position = spots[i];
            cp.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            if (beacon != null)
            {
                var sr = cp.AddComponent<SpriteRenderer>();
                sr.sprite = beacon;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 5;
            }
            var col = cp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.0f, 3.5f);

            var script = cp.AddComponent<Checkpoint>();
            script.floatingSpeed = 2.2f;
            script.floatingHeight = 0.18f;

            CreatePointLight(lightsParent, $"City_CPLight_{i + 1}", spots[i] + Vector3.up * 0.4f, new Color(0.30f, 1f, 0.92f), 1.35f, 6.5f);
        }
    }

    private static void PlaceHazards(Transform parent)
    {
        Sprite spikeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/DigitalLevel/firewall_spikes.png");
        AudioClip hitClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/hit-rock-02-266304.mp3");

        Vector2[] spots =
        {
            new Vector2(640f, -9.6f),
            new Vector2(692f, -7.6f),
            new Vector2(710f, -7.6f),
            new Vector2(736f, -9.6f)
        };
        for (int i = 0; i < spots.Length; i++)
        {
            GameObject sp = new GameObject($"CityTrap_{i + 1}");
            sp.transform.SetParent(parent);
            sp.transform.position = new Vector3(spots[i].x, spots[i].y, 0f);
            if (spikeSprite != null)
            {
                var sr = sp.AddComponent<SpriteRenderer>();
                sr.sprite = spikeSprite;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 4;
            }
            var col = sp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.8f, 0.75f);

            var audio = sp.AddComponent<AudioSource>();
            audio.clip = hitClip;
            audio.playOnAwake = false;

            var trap = sp.AddComponent<Traps>();
            var so = new SerializedObject(trap);
            so.FindProperty("damage").intValue = 20;
            so.FindProperty("trapHitSound").objectReferenceValue = audio;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void PlaceStreetEnemies(Transform enemiesParent, Transform waypointsParent)
    {
        var tiktoker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/TikToker/TikToker.prefab");
        var ratKnife = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/SakkiliMouse/knife/SakkiliMouseKnife.prefab");
        var ratHand = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/SakkiliMouse/hand/SakkiliMouse.prefab");
        var eyePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Enemies/FlyingEye/FlyingEye.prefab");

        SpawnEnemy(tiktoker, "AlleyTikToker_1", new Vector3(630f, -9.0f, 0f), enemiesParent);
        SpawnEnemy(ratHand, "AlleyRat_1", new Vector3(652f, -9.0f, 0f), enemiesParent);
        SpawnEnemy(tiktoker, "OverpassTikToker_2", new Vector3(684f, -7.0f, 0f), enemiesParent);
        SpawnEnemy(ratKnife, "OverpassRat_2", new Vector3(706f, -7.0f, 0f), enemiesParent);
        SpawnEnemy(ratKnife, "CourtyardRat_3", new Vector3(748f, -9.0f, 0f), enemiesParent);

        SpawnFlyingEnemy(eyePrefab, "OverpassDroneEye", new Vector3(696f, -3.5f, 0f),
            new[] { new Vector3(676f, -3.5f, 0f), new Vector3(718f, -3.5f, 0f) }, enemiesParent, waypointsParent);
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

    private static void PlacePickups(Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Objects/HealthPickup.prefab");
        if (prefab == null) return;

        Vector2[] spots =
        {
            new Vector2(656f, -9.2f),
            new Vector2(718f, -7.2f),
            new Vector2(759f, -9.2f)
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            p.name = $"City_HealthPickup_{i + 1}";
            p.transform.SetParent(parent);
            p.transform.position = new Vector3(spots[i].x, spots[i].y, 0f);
        }
    }

    private static void PlaceDialogueBeats(Transform parent)
    {
        CreateDialogueTrigger(parent, "Dialogue_PostRooftopChase", new Vector3(622f, -9.0f, 0f),
            new[]
            {
                ("Kapila", "Made it off the rooftops — wait... why are all the city billboards glitching with 'TIPTOP SIGNAL INCOMING'?"),
                ("Kapila", "People on the streets are acting zoned out like zombies... and that rat ran straight toward the sewers with my tech!")
            });

        CreateDialogueTrigger(parent, "Dialogue_TipTopClue", new Vector3(696f, -7.0f, 0f),
            new[]
            {
                ("Kapila", "Look at that broadcast terminal: 'TIPTOP VIRUS UPLOAD: PHASE 1 — EARTH MIND CONTROL.'"),
                ("Kapila", "Someone's using tech to brainrot the whole city! I need to catch that rat and find out who's behind this.")
            });

        CreateDialogueTrigger(parent, "Dialogue_CityBossIntro", new Vector3(760f, -9.0f, 0f),
            new[]
            {
                ("Street Tech Enforcer", "Halt! By order of Chanux Bro, nobody enters the lower sector while the TipTop signal is charging!"),
                ("Kapila", "Chanux Bro?! Move aside — I'm going down into those sewers!")
            });
    }

    private static void CreateDialogueTrigger(Transform parent, string name, Vector3 pos, (string speaker, string text)[] lines)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3.0f, 6.0f);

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
}
