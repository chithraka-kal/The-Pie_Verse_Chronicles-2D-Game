using Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class BossArenaSetupTool
{
    public const string BossArtFolder = "Assets/Art/pi/Bosses";

    public static void ConfigureBossSpriteImporters()
    {
        string[] files = { "mayan_golem_boss.png", "alien_overlord_boss.png", "boss_orb_projectile.png", "rat_boss.png", "city_boss.png", "tiptop_virus_boss.png", "checkpoint_beacon.png", "ses_teammate.png" };
        AssetDatabase.Refresh();
        foreach (string file in files)
        {
            string path = $"{BossArtFolder}/{file}";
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

    public static BossArenaController BuildBossArena(
        Transform parent,
        string bossName,
        string bossSpritePath,
        Vector3 bossSpawnPos,
        Vector3 bossScale,
        int maxHealth,
        int contactDamage,
        Color auraColor,
        Vector3 barrierPos,
        Vector3 triggerPos,
        Vector3 camCenterPos,
        float arenaMinX,
        GameObject exitPortal,
        string bossMusicPath = "Assets/Audio/My SFX/avoid-horror-268576.mp3")
    {
        ConfigureBossSpriteImporters();

        GameObject arenaRoot = new GameObject($"BossArena_{bossName.Replace(" ", "_")}");
        arenaRoot.transform.SetParent(parent, false);

        // 1. Boss GameObject
        GameObject bossObj = new GameObject($"BOSS_{bossName.Replace(" ", "_")}");
        bossObj.transform.SetParent(arenaRoot.transform);
        bossObj.transform.position = bossSpawnPos;
        bossObj.transform.localScale = bossScale;
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0) bossObj.layer = enemyLayer;

        Sprite bossSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bossSpritePath);
        Sprite projSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BossArtFolder}/boss_orb_projectile.png");

        var sr = bossObj.AddComponent<SpriteRenderer>();
        if (bossSprite != null) sr.sprite = bossSprite;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = 5;

        var rb = bossObj.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 2.0f;

        var col = bossObj.AddComponent<BoxCollider2D>();
        if (bossSprite != null)
            col.size = new Vector2(bossSprite.bounds.size.x * 0.72f, bossSprite.bounds.size.y * 0.88f);
        else
            col.size = new Vector2(2.5f, 3.2f);

        var dmg = bossObj.AddComponent<Damageable>();
        dmg.MaxHealth = maxHealth;
        dmg.Health = maxHealth;

        var controller = bossObj.AddComponent<BossController>();
        controller.bossName = bossName;
        controller.maxHealth = maxHealth;
        controller.contactDamage = contactDamage;
        controller.projectileSprite = projSprite;
        controller.projectileTint = auraColor;

        // Boss glowing aura light
        GameObject auraObj = new GameObject("BossAuraLight");
        auraObj.transform.SetParent(bossObj.transform, false);
        var aura = auraObj.AddComponent<Light2D>();
        aura.lightType = Light2D.LightType.Point;
        aura.color = auraColor;
        aura.intensity = 1.6f;
        aura.pointLightInnerRadius = 1.5f;
        aura.pointLightOuterRadius = 7.5f;

        // 2. Locking Entrance Barrier (appears when player enters arena)
        GameObject barrier = new GameObject("ArenaEntranceBarrier");
        barrier.transform.SetParent(arenaRoot.transform);
        barrier.transform.position = barrierPos;
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0) barrier.layer = groundLayer;

        var bCol = barrier.AddComponent<BoxCollider2D>();
        bCol.size = new Vector2(1.2f, 14f);

        var bLight = barrier.AddComponent<Light2D>();
        bLight.lightType = Light2D.LightType.Point;
        bLight.color = auraColor;
        bLight.intensity = 2.0f;
        bLight.pointLightInnerRadius = 1f;
        bLight.pointLightOuterRadius = 6f;

        // 3. Dedicated Boss Virtual Camera
        GameObject camObj = new GameObject("BossVirtualCamera");
        camObj.transform.SetParent(arenaRoot.transform);
        camObj.transform.position = new Vector3(camCenterPos.x, camCenterPos.y, -10f);
        var vcam = camObj.AddComponent<CinemachineVirtualCamera>();
        vcam.Priority = 5;
        vcam.m_Lens.OrthographicSize = 8.5f;

        // 4. Arena Entry Trigger + BossArenaController
        GameObject triggerObj = new GameObject("BossArenaTrigger");
        triggerObj.transform.SetParent(arenaRoot.transform);
        triggerObj.transform.position = triggerPos;
        var tCol = triggerObj.AddComponent<BoxCollider2D>();
        tCol.isTrigger = true;
        tCol.size = new Vector2(2.5f, 12f);

        var arenaCtrl = triggerObj.AddComponent<BossArenaController>();
        arenaCtrl.boss = controller;
        arenaCtrl.entranceBarrier = barrier;
        arenaCtrl.exitPortal = exitPortal;
        arenaCtrl.bossCamera = vcam;
        arenaCtrl.arenaMinX = arenaMinX;
        arenaCtrl.bossMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(bossMusicPath);

        return arenaCtrl;
    }

    public static GameObject SpawnSESTeammate(
        Transform parent,
        string teammateName,
        Vector3 position,
        Color jacketTint,
        SESToolType toolToGrant,
        string toolDisplayName,
        (string speaker, string text)[] lines)
    {
        ConfigureBossSpriteImporters();

        GameObject npc = new GameObject($"SES_Teammate_{teammateName.Replace(" ", "_")}");
        npc.transform.SetParent(parent);
        npc.transform.position = position;
        npc.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BossArtFolder}/ses_teammate.png");
        if (sprite != null)
        {
            var sr = npc.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = jacketTint;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 5;
        }

        var col = npc.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3.0f, 4.0f);

        var comp = npc.AddComponent<SESTeammateNPC>();
        comp.teammateName = teammateName;
        comp.toolToGrant = toolToGrant;
        comp.toolDisplayName = toolDisplayName;
        comp.dialogue = new Dialogue();
        foreach (var (speaker, text) in lines)
        {
            comp.dialogue.dialogueLines.Add(new DialogueLine
            {
                character = new DialogueCharacter { name = speaker },
                line = text
            });
        }

        // Friendly cyan SES beacon light so the player always spots their teammate!
        GameObject lightObj = new GameObject("SESBeaconLight");
        lightObj.transform.SetParent(npc.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        var light = lightObj.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.35f, 0.95f, 1f);
        light.intensity = 1.4f;
        light.pointLightInnerRadius = 1f;
        light.pointLightOuterRadius = 6f;

        return npc;
    }

    [MenuItem("Tools/Pie-Verse/Add Boss Arena to Current Scene (Rat Boss)")]
    public static void AddRatBossToCurrentScene()
    {
        SpawnStandaloneBossAtSceneView("The Rat Boss", "Assets/Art/pi/Characters/Cult Rat.png", 350, new Color(0.55f, 1f, 0.35f));
    }

    [MenuItem("Tools/Pie-Verse/Add Boss Arena to Current Scene (City Boss)")]
    public static void AddCityBossToCurrentScene()
    {
        SpawnStandaloneBossAtSceneView("City Tech Enforcer", "Assets/Art/pi/Characters/Bandit/Bandit.png", 280, new Color(1f, 0.65f, 0.25f));
    }

    private static void SpawnStandaloneBossAtSceneView(string bossName, string spritePath, int hp, Color aura)
    {
        Vector3 center = SceneView.lastActiveSceneView != null
            ? SceneView.lastActiveSceneView.pivot
            : Vector3.zero;
        center.z = 0f;

        GameObject holder = new GameObject($"{bossName.Replace(" ", "_")}_ArenaRoot");
        Undo.RegisterCreatedObjectUndo(holder, $"Create {bossName} Arena");

        // Try to find an existing LevelMove_Ref in the scene to lock until boss dies
        var existingExit = Object.FindObjectOfType<LevelMove_Ref>();
        BuildBossArena(
            holder.transform,
            bossName,
            spritePath,
            center + new Vector3(6f, 1f, 0f),
            new Vector3(1.5f, 1.5f, 1f),
            hp,
            25,
            aura,
            center + new Vector3(-8f, 3f, 0f),
            center + new Vector3(-5f, 3f, 0f),
            center + new Vector3(2f, 3f, 0f),
            center.x - 8f,
            existingExit != null ? existingExit.gameObject : null);

        Selection.activeGameObject = holder;
        Debug.Log($"[BossArenaSetupTool] Created '{bossName}' Arena at {center}. Position the barrier/trigger/boss as needed and Save Scene!");
    }
}
