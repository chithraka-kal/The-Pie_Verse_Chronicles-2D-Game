using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Level2PostBossFinisher
{
    private const string Level2ScenePath = "Assets/Scenes/Level 2 - Underground Tunnels.unity";
    private const string Level3ScenePath = "Assets/Scenes/Level 3 - Forest.unity";
    private const string CheckpointSpritePath = "Assets/Art/pi/Bosses/checkpoint_beacon.png";

    [MenuItem("Tools/Pie-Verse/Complete Level 2 (Rat Boss & Escape Run)")]
    public static void CompleteLevel2PostBossArea()
    {
        BossArenaSetupTool.ConfigureBossSpriteImporters();

        int level3BuildIndex = EnsureLevel3InBuildSettings();
        Scene level2 = EditorSceneManager.OpenScene(Level2ScenePath, OpenSceneMode.Single);

        GameObject existing = GameObject.Find("Level2_PostBossContent");
        if (existing != null)
            Object.DestroyImmediate(existing);

        GameObject root = new GameObject("Level2_PostBossContent");
        Transform propsParent = CreateGroup(root.transform, "Props");
        Transform lightsParent = CreateGroup(root.transform, "Lights");
        Transform trapsParent = CreateGroup(root.transform, "EscapeTraps");
        Transform checkpointsParent = CreateGroup(root.transform, "Checkpoints");
        Transform pickupsParent = CreateGroup(root.transform, "Pickups");
        Transform dialogueParent = CreateGroup(root.transform, "DialogueTriggers");
        Transform audioParent = CreateGroup(root.transform, "AmbientAudio");

        // 1. Disable old Demo AboutPanel cutoff on END DT
        UpdateEndDemoTrigger();

        // 2. Wire existing LevelMove (-199.7, -3.6) to Level 3 - Forest
        WireLevel2ExitPortal(level3BuildIndex, lightsParent);

        // 3. Build The Rat Boss Arena right after Boss Door (x = -328..-289, floor y = -62)
        GameObject postBossGate = CreatePostBossExitGate(root.transform, new Vector3(-288.5f, -57.0f, 0f));

        var arena = BossArenaSetupTool.BuildBossArena(
            root.transform,
            "The Rat Boss",
            $"{BossArenaSetupTool.BossArtFolder}/rat_boss.png",
            new Vector3(-303.0f, -58.5f, 0f),
            new Vector3(1.1f, 1.1f, 1f),
            380,
            25,
            new Color(0.45f, 1f, 0.35f),
            new Vector3(-327.0f, -57.0f, 0f),
            new Vector3(-324.0f, -57.0f, 0f),
            new Vector3(-308.0f, -56.0f, 0f),
            -328.0f,
            null);

        var gateUnlocker = postBossGate.AddComponent<BossDefeatGateUnlocker>();
        gateUnlocker.boss = arena.boss;

        // 4. Checkpoints using clean 16x32 checkpoint_beacon.png (NO Chanux Orb meme!)
        PlaceCheckpoints(checkpointsParent, lightsParent);

        // 5. Vivid Visible Props on Above2 Layer (renders IN FRONT of cave wall!) + Lights
        List<Light2D> alarmLights = PlacePropsAndLights(propsParent, lightsParent);

        // 6. NO RAT ENEMIES AFTER BOSS — instead, thrilling Self-Destruct Escape Run full of traps!
        PlaceEscapeTraps(trapsParent);

        // 7. Escape Sequence Controller (triggers on Rat Boss death: 75s countdown + flashing red alarm lights!)
        GameObject escapeObj = new GameObject("SelfDestructEscapeController");
        escapeObj.transform.SetParent(root.transform);
        var escapeCtrl = escapeObj.AddComponent<EscapeSequenceController>();
        escapeCtrl.boss = arena.boss;
        escapeCtrl.escapeTimeSeconds = 75f;
        escapeCtrl.alarmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/diesel-power-generator-33638.mp3");
        escapeCtrl.warningLights = alarmLights.ToArray();

        // 8. Health Pickups, Story Dialogue Beats & SES Teammate #2 handing Double-Jump Boots for Level 3 Jungle!
        PlacePickups(pickupsParent);
        PlaceDialogueBeats(dialogueParent);
        PlaceAmbientAudio(audioParent);

        BossArenaSetupTool.SpawnSESTeammate(
            root.transform,
            "myHub LK (Dilshan)",
            new Vector3(-203.0f, -4.2f, 0f),
            new Color(0.85f, 1f, 0.85f, 1f),
            SESToolType.DoubleJumpBoots,
            "Kinetic Double-Jump Boots (Press Jump Mid-Air!)",
            new[]
            {
                ("myHub LK (Dilshan)", "Kapila! You outran the tunnel collapse?! We tracked Jonty's signal and the alien readings all the way out to this jungle!"),
                ("myHub LK (Dilshan)", "Strap on these Kinetic Double-Jump Boots — press Jump again mid-air to scale the jungle cliffs and ancient ruins ahead!"),
                ("Kapila", "Thanks Dilshan! Let's track down Chanux Bro's portal and find Jonty!")
            });

        EditorSceneManager.MarkSceneDirty(level2);
        EditorSceneManager.SaveScene(level2);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Level2PostBossFinisher] Completed Level 2: Rat Boss Arena + Self-Destruct Escape Run (0 rats after boss, 32 traps/falling hazards, clean checkpoint beacons, visible props) -> Level 3 (build index {level3BuildIndex})!");
    }

    private static int EnsureLevel3InBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();
        int idx = list.FindIndex(s => s.path == Level3ScenePath);
        if (idx >= 0) list[idx].enabled = true;
        else list.Add(new EditorBuildSettingsScene(Level3ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();

        int enabledIdx = 0;
        foreach (var s in list)
        {
            if (!s.enabled) continue;
            if (s.path == Level3ScenePath) return enabledIdx;
            enabledIdx++;
        }
        return 0;
    }

    private static void UpdateEndDemoTrigger()
    {
        GameObject endDt = GameObject.Find("END DT");
        if (endDt == null) return;
        var trigger = endDt.GetComponent<DialogueTrigger>();
        if (trigger != null)
        {
            trigger.isFinalDialogue = false;
            trigger.aboutPanel = null;
            EditorUtility.SetDirty(trigger);
        }
    }

    private static void WireLevel2ExitPortal(int level3BuildIndex, Transform lightsParent)
    {
        GameObject levelMove = GameObject.Find("LevelMove");
        if (levelMove == null) return;
        var mover = levelMove.GetComponent<LevelMove_Ref>();
        if (mover != null)
        {
            mover.sceneBuildIndex = level3BuildIndex;
            EditorUtility.SetDirty(mover);
        }
        CreatePointLight(lightsParent, "SurfaceExitSunlight", levelMove.transform.position + Vector3.up * 2f, new Color(1f, 0.94f, 0.68f), 2.5f, 15f);
    }

    private static GameObject CreatePostBossExitGate(Transform parent, Vector3 pos)
    {
        GameObject gate = new GameObject("RatBossExitLaserGate");
        gate.transform.SetParent(parent);
        gate.transform.position = pos;
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0) gate.layer = groundLayer;

        var col = gate.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.2f, 12f);

        var light = gate.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(1f, 0.22f, 0.32f);
        light.intensity = 2.0f;
        light.pointLightInnerRadius = 1f;
        light.pointLightOuterRadius = 6f;
        return gate;
    }

    private static void PlaceCheckpoints(Transform parent, Transform lightsParent)
    {
        Sprite beaconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CheckpointSpritePath);
        Vector3[] positions =
        {
            new Vector3(-331.0f, -60.5f, 0f), // Right outside Rat Boss Door
            new Vector3(-264.0f, -44.5f, 0f), // Mid escape tunnel
            new Vector3(-232.0f, -28.5f, 0f)  // Upper escape chamber
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject cp = new GameObject($"Checkpoint_{i + 1}");
            cp.transform.SetParent(parent);
            cp.transform.position = positions[i];
            cp.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            if (beaconSprite != null)
            {
                var sr = cp.AddComponent<SpriteRenderer>();
                sr.sprite = beaconSprite;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 5;
            }

            var col = cp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.0f, 3.5f);

            var script = cp.AddComponent<Checkpoint>();
            script.floatingSpeed = 2.2f;
            script.floatingHeight = 0.18f;

            CreatePointLight(lightsParent, $"CheckpointLight_{i + 1}", positions[i] + Vector3.up * 0.4f, new Color(0.30f, 1f, 0.92f), 1.35f, 6.5f);
        }
    }

    private static List<Light2D> PlacePropsAndLights(Transform propsParent, Transform lightsParent)
    {
        var alarmLights = new List<Light2D>();

        Sprite barrel1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Barrel1.png");
        Sprite barrel2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Barrel2.png");
        Sprite box1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Box1.png");
        Sprite box3 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/Objects/Box3.png");
        Sprite screen1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/CityLevel/4 Animated objects/Screen1.png");
        Sprite roots = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Sewerage Objects/roots.png");
        Sprite web1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Webs/Web1.png");
        Sprite web3 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Webs/Web3.png");
        Sprite vines = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/ForestLevel/jungle_vines.png");

        Sprite[] crystals = new Sprite[]
        {
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Cystals/crystal_lime2.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Cystals/crystal_blue2.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Cystals/crystal_orange3.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/UndergroundLevel/Cystals/crystal_violet2.png")
        }.Where(s => s != null).ToArray();

        // Use "Above2 Layer" so every prop renders cleanly IN FRONT of the dark cave background tiles!
        const string propLayer = "Above2 Layer";

        // 1. Rat Boss Arena Refinery Props & Lighting
        if (barrel1 != null) CreateSpriteProp(propsParent, "BossBarrel_1", barrel1, new Vector3(-322f, -60.2f, 0f), propLayer, 2, Vector3.one * 2.0f);
        if (barrel2 != null) CreateSpriteProp(propsParent, "BossBarrel_2", barrel2, new Vector3(-319.5f, -60.2f, 0f), propLayer, 2, Vector3.one * 2.0f);
        if (box1 != null) CreateSpriteProp(propsParent, "BossCrate_1", box1, new Vector3(-296f, -60.2f, 0f), propLayer, 2, Vector3.one * 2.2f);
        if (box3 != null) CreateSpriteProp(propsParent, "BossCrate_2", box3, new Vector3(-293f, -60.2f, 0f), propLayer, 2, Vector3.one * 2.2f);
        if (screen1 != null) CreateSpriteProp(propsParent, "RatBossMonitor", screen1, new Vector3(-308f, -58.8f, 0f), propLayer, 1, Vector3.one * 2.4f);

        CreatePointLight(lightsParent, "BossArenaLight_L", new Vector3(-321f, -56f, 0f), new Color(1f, 0.72f, 0.30f), 1.6f, 11f);
        CreatePointLight(lightsParent, "BossArenaLight_C", new Vector3(-308f, -55f, 0f), new Color(0.45f, 1f, 0.40f), 1.8f, 13f);
        CreatePointLight(lightsParent, "BossArenaLight_R", new Vector3(-295f, -56f, 0f), new Color(1f, 0.55f, 0.25f), 1.6f, 11f);

        // 2. Escape Tunnel Crystals, Crates, Webs & Emergency Red Flashing Lights
        Vector2[] crystalSpots =
        {
            new Vector2(-284f, -60.2f), new Vector2(-276f, -52.2f), new Vector2(-268f, -44.2f),
            new Vector2(-256f, -60.2f), new Vector2(-252f, -44.2f), new Vector2(-248f, -36.2f),
            new Vector2(-240f, -28.2f), new Vector2(-232f, -36.2f), new Vector2(-228f, -28.2f),
            new Vector2(-220f, -21.2f), new Vector2(-212f, -11.2f), new Vector2(-204f, -11.2f)
        };
        for (int i = 0; i < crystalSpots.Length; i++)
        {
            if (crystals.Length > 0)
                CreateSpriteProp(propsParent, $"CaveCrystal_{i + 1}", crystals[i % crystals.Length], new Vector3(crystalSpots[i].x, crystalSpots[i].y, 0f), propLayer, 2, Vector3.one * 1.4f);
            CreatePointLight(lightsParent, $"CaveCrystalLight_{i + 1}", new Vector3(crystalSpots[i].x, crystalSpots[i].y + 1.4f, 0f), new Color(0.35f, 0.95f, 0.82f), 1.3f, 9f);
        }

        // Red Emergency Alarm Strobe Lights throughout the Escape Zigzag (turn ON when Rat Boss dies!)
        Vector2[] alarmSpots =
        {
            new Vector2(-282f, -58f), new Vector2(-268f, -50f), new Vector2(-252f, -42f),
            new Vector2(-238f, -34f), new Vector2(-224f, -26f), new Vector2(-212f, -18f),
            new Vector2(-204f, -10f)
        };
        for (int i = 0; i < alarmSpots.Length; i++)
        {
            var redLight = CreatePointLight(lightsParent, $"EscapeAlarmLight_{i + 1}", new Vector3(alarmSpots[i].x, alarmSpots[i].y, 0f), new Color(1f, 0.14f, 0.18f), 2.2f, 13f);
            alarmLights.Add(redLight);
        }

        Vector2[] webSpots =
        {
            new Vector2(-282f, -49f), new Vector2(-264f, -40f), new Vector2(-248f, -32f),
            new Vector2(-236f, -25f), new Vector2(-220f, -17f)
        };
        for (int i = 0; i < webSpots.Length; i++)
        {
            Sprite w = (i % 2 == 0) ? web1 : web3;
            if (w != null)
                CreateSpriteProp(propsParent, $"CaveWeb_{i + 1}", w, new Vector3(webSpots[i].x, webSpots[i].y, 0f), propLayer, 1, Vector3.one * 2.0f);
        }

        // 3. Surface Approach (Roots, Jungle Vines & Warm Daylight foreshadowing Level 3!)
        Vector2[] rootSpots =
        {
            new Vector2(-216f, -4f), new Vector2(-208f, -1.5f), new Vector2(-200f, -1f), new Vector2(-192f, -2f)
        };
        for (int i = 0; i < rootSpots.Length; i++)
        {
            if (roots != null)
                CreateSpriteProp(propsParent, $"SurfaceRoots_{i + 1}", roots, new Vector3(rootSpots[i].x, rootSpots[i].y, 0f), "Above Layer", 1, Vector3.one * 2.0f);
            if (vines != null)
                CreateSpriteProp(propsParent, $"ExitJungleVines_{i + 1}", vines, new Vector3(rootSpots[i].x + 2f, rootSpots[i].y + 1f, 0f), "Above Layer", 2, Vector3.one * 1.5f);
        }

        CreatePointLight(lightsParent, "UpperCaveDaylight_1", new Vector3(-212f, -4f, 0f), new Color(0.85f, 1f, 0.72f), 1.8f, 12f);
        CreatePointLight(lightsParent, "UpperCaveDaylight_2", new Vector3(-194f, -3f, 0f), new Color(1f, 0.96f, 0.74f), 2.2f, 14f);

        return alarmLights;
    }

    // ==================== ESCAPE RUN TRAPS (NO RATS — PURE ADRENALINE ESCAPE!) ====================
    private static void PlaceEscapeTraps(Transform trapsParent)
    {
        Sprite floorSpikeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/DigitalLevel/firewall_spikes.png");
        if (floorSpikeSprite == null)
            floorSpikeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/ForestLevel/jungle_spikes.png");

        Sprite ceilingSpikeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/pi/Paletts/ForestLevel/jungle_spikes.png");
        AudioClip rockHitClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/hit-rock-02-266304.mp3");

        // 1. Floor Spike Hazards across the zigzag escape corridors
        Vector2[] floorSpikes =
        {
            new Vector2(-280f, -60.6f), new Vector2(-268f, -60.6f), new Vector2(-254f, -60.6f), new Vector2(-238f, -60.6f),
            new Vector2(-274f, -52.6f), new Vector2(-262f, -52.6f),
            new Vector2(-270f, -44.6f), new Vector2(-256f, -44.6f), new Vector2(-242f, -44.6f),
            new Vector2(-258f, -36.6f), new Vector2(-244f, -36.6f), new Vector2(-232f, -36.6f),
            new Vector2(-238f, -28.6f), new Vector2(-228f, -28.6f),
            new Vector2(-214f, -20.6f), new Vector2(-206f, -11.6f)
        };
        for (int i = 0; i < floorSpikes.Length; i++)
        {
            GameObject sp = new GameObject($"EscapeFloorSpikes_{i + 1}");
            sp.transform.SetParent(trapsParent);
            sp.transform.position = new Vector3(floorSpikes[i].x, floorSpikes[i].y, 0f);

            if (floorSpikeSprite != null)
            {
                var sr = sp.AddComponent<SpriteRenderer>();
                sr.sprite = floorSpikeSprite;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 4;
            }
            var col = sp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.8f, 0.75f);

            var audio = sp.AddComponent<AudioSource>();
            audio.clip = rockHitClip;
            audio.playOnAwake = false;

            var trap = sp.AddComponent<Traps>();
            var so = new SerializedObject(trap);
            so.FindProperty("damage").intValue = 25;
            so.FindProperty("trapHitSound").objectReferenceValue = audio;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 2. Shaking Falling Ceiling Stalactites / Collapsing Debris Traps!
        Vector2[] ceilingHazards =
        {
            new Vector2(-276f, -56.5f), new Vector2(-260f, -56.5f), new Vector2(-244f, -56.5f),
            new Vector2(-268f, -48.5f), new Vector2(-252f, -48.5f),
            new Vector2(-250f, -40.5f), new Vector2(-236f, -40.5f),
            new Vector2(-234f, -32.5f), new Vector2(-218f, -16.5f), new Vector2(-204f, -7.5f)
        };
        for (int i = 0; i < ceilingHazards.Length; i++)
        {
            GameObject deb = new GameObject($"FallingCeilingRock_{i + 1}");
            deb.transform.SetParent(trapsParent);
            deb.transform.position = new Vector3(ceilingHazards[i].x, ceilingHazards[i].y, 0f);
            deb.transform.localScale = new Vector3(1.2f, -1.2f, 1f); // Flipped downward like stalactite spikes!

            if (ceilingSpikeSprite != null)
            {
                var sr = deb.AddComponent<SpriteRenderer>();
                sr.sprite = ceilingSpikeSprite;
                sr.color = new Color(1f, 0.72f, 0.65f, 1f);
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 5;
            }
            var col = deb.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.6f, 0.9f);

            deb.AddComponent<Rigidbody2D>();
            deb.AddComponent<FallingCeilingHazard>();
        }

        // 3. Collapsing Bridges along the escape path
        var fallingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Falling.prefab");
        if (fallingPrefab != null)
        {
            Vector2[] bridgeSpots =
            {
                new Vector2(-260f, -61.0f), new Vector2(-248f, -53.0f), new Vector2(-262f, -37.0f),
                new Vector2(-226f, -37.0f), new Vector2(-222f, -23.0f), new Vector2(-210f, -12.0f)
            };
            for (int i = 0; i < bridgeSpots.Length; i++)
            {
                var fp = (GameObject)PrefabUtility.InstantiatePrefab(fallingPrefab);
                fp.name = $"EscapeFallingBridge_{i + 1}";
                fp.transform.SetParent(trapsParent);
                fp.transform.position = new Vector3(bridgeSpots[i].x, bridgeSpots[i].y, 0f);
            }
        }
    }

    private static void PlacePickups(Transform pickupsParent)
    {
        var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Objects/HealthPickup.prefab");
        if (pickupPrefab == null) return;

        Vector2[] spots =
        {
            new Vector2(-329.5f, -59.5f),
            new Vector2(-282.0f, -52.0f),
            new Vector2(-248.0f, -36.0f),
            new Vector2(-216.0f, -20.0f)
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab);
            p.name = $"Escape_HealthPickup_{i + 1}";
            p.transform.SetParent(pickupsParent);
            p.transform.position = new Vector3(spots[i].x, spots[i].y, 0f);
        }
    }

    private static void PlaceDialogueBeats(Transform parent)
    {
        CreateDialogueTrigger(parent, "Dialogue_EscapeAlarm", new Vector3(-286f, -59.5f, 0f),
            new[]
            {
                ("Kapila", "The Rat Boss is down — he wasn't working for Chanux Bro! He was hoarding tech to protect his own kind from Chanux Bro's invasion!"),
                ("Kapila", "And Jonty's trail leads straight up out of these caves... Wait — the tunnel's collapsing! RUN TO THE SURFACE!")
            });

        CreateDialogueTrigger(parent, "Dialogue_SurfaceDaylight", new Vector3(-206f, -4.0f, 0f),
            new[]
            {
                ("Kapila", "Daylight! Made it out just in time!"),
                ("Kapila", "Wait — giant roots and jungle vines? Looks like this cave opens right into an uncharted jungle!")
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

    private static void PlaceAmbientAudio(Transform audioParent)
    {
        AudioClip caveClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/My SFX/inside-a-cave-effect-240264 (1).mp3");
        if (caveClip != null)
            CreateAmbientAudio(audioParent, "UpperCaveClimbAmbience", caveClip, new Vector3(-248f, -36f, 0f), 0.4f, 45f);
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
