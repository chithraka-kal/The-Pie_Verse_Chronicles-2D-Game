using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class PlayerAnimationSmoother
{
    private const string ControllerPath = "Assets/Characters/Player/AC_Player.controller";
    private const string PrefabPath = "Assets/Characters/Player/Player.prefab";

    private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    private static string BackupFolder => Path.Combine(ProjectRoot, "PlayerAnimBackup_v2");

    [MenuItem("Tools/Pie-Verse/Smooth Player Rig Animations")]
    public static void SmoothAllPlayerAnimations()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"[PlayerAnimationSmoother] Could not load {ControllerPath}");
            return;
        }

        // Collect the EXACT AnimationClips actually used by Kapila's Animator Controller
        var activeClips = new Dictionary<string, AnimationClip>();
        foreach (var layer in controller.layers)
        {
            CollectClipsRecursive(layer.stateMachine, activeClips);
        }

        // Backup original files (preserving folder paths) before touching anything
        BackupAsset(ControllerPath);
        BackupAsset(PrefabPath);
        foreach (var clipPath in activeClips.Keys)
        {
            BackupAsset(clipPath);
        }

        int smoothedClips = 0;
        foreach (var kvp in activeClips)
        {
            string clipPath = kvp.Key;
            AnimationClip clip = kvp.Value;
            string lower = clip.name.ToLowerInvariant();

            if (lower.Contains("idle"))
            {
                // Slow down hyperactive 0.3s idle into a calm ~0.9s breathing loop
                smoothedClips += SmoothClip(clip, clipPath, closeLoop: true, extraLoopBeat: 0.22f, timeScale: 2.2f);
            }
            else if (lower.Contains("walk"))
            {
                // Close the 86° walk loop snap smoothly with a natural return beat
                smoothedClips += SmoothClip(clip, clipPath, closeLoop: true, extraLoopBeat: 0.24f, timeScale: 1.0f);
            }
            else if (lower.Contains("run"))
            {
                // Close the 124° run loop snap smoothly with a natural return beat
                smoothedClips += SmoothClip(clip, clipPath, closeLoop: true, extraLoopBeat: 0.24f, timeScale: 1.0f);
            }
            else if (lower.Contains("falling"))
            {
                // Eliminate rapid 0.1s fall jitter
                smoothedClips += SmoothClip(clip, clipPath, closeLoop: true, extraLoopBeat: 0.18f, timeScale: 1.5f);
            }
            else if (lower.Contains("jump") || lower.Contains("attack"))
            {
                // Keep exact attack timing & hitbox active curves intact; smooth bone tangents only
                smoothedClips += SmoothClip(clip, clipPath, closeLoop: false, extraLoopBeat: 0f, timeScale: 1.0f);
            }
        }

        int smoothedTransitions = SmoothAnimatorController(controller);
        FixAttackComboFlowInternal(controller);
        bool rbUpdated = EnablePlayerRigidbodyInterpolation();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[PlayerAnimationSmoother] DONE! Smoothed {smoothedClips} REAL Kapila clips (from AC_Player.controller), " +
            $"updated {smoothedTransitions} transitions + fixed 1->2->3->1 attack combo flow, Rigidbody2D.Interpolate={(rbUpdated ? "ON" : "already ON")}.\n" +
            $"Backup saved at '{BackupFolder}'. Run 'Tools -> Pie-Verse -> Restore Original Player Animations (Undo)' anytime to revert.");
    }

    [MenuItem("Tools/Pie-Verse/Fix 3-Hit Attack Combo Flow")]
    public static void FixAttackComboFlow()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"[PlayerAnimationSmoother] Could not load {ControllerPath}");
            return;
        }

        BackupAsset(ControllerPath);
        FixAttackComboFlowInternal(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PlayerAnimationSmoother] Fixed 3-hit attack combo flow (1 -> 2 -> 3 -> 1 -> 2 -> 3) in AC_Player.controller!");
    }

    [MenuItem("Tools/Pie-Verse/Add Flying Attack (Air Strike)")]
    public static void AddFlyingAttack()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"[PlayerAnimationSmoother] Could not load {ControllerPath}");
            return;
        }

        BackupAsset(ControllerPath);

        // 1. Create or update the rigged Flying Attack AnimationClip (0.36s @ 60fps)
        const string clipPath = "Assets/Characters/Player/player_flying_attack.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        bool isNew = clip == null;
        if (isNew)
        {
            clip = new AnimationClip { name = "player_flying_attack" };
        }
        else
        {
            clip.ClearCurves();
        }

        clip.frameRate = 60f;

        // Dynamic mid-air Flying Kick + Forward Strike pose on Kapila's exact bone rig
        // Timings: 0.00s wind-up -> 0.09s strike impact -> 0.22s hold extension -> 0.36s air recovery
        SetBoneZ(clip, "bone_1",
            (0.00f, 94f), (0.09f, 58f), (0.22f, 62f), (0.36f, 84f)); // Aggressive forward torso lean
        SetBoneZ(clip, "bone_1/bone_2",
            (0.00f, -4f), (0.09f, -10f), (0.22f, -8f), (0.36f, 0f));
        SetBoneZ(clip, "bone_1/bone_2/bone_3",
            (0.00f, 4f), (0.09f, 22f), (0.22f, 18f), (0.36f, 6f));   // Head looks forward into target

        // Front arm (bone_4 -> bone_5): whips forward into strike
        SetBoneZ(clip, "bone_1/bone_2/bone_4",
            (0.00f, 130f), (0.09f, 255f), (0.22f, 245f), (0.36f, 155f));
        SetBoneZ(clip, "bone_1/bone_2/bone_4/bone_5",
            (0.00f, 65f), (0.09f, 12f), (0.22f, 16f), (0.36f, 42f));

        // Back arm (bone_6 -> bone_7): sweeps back for airborne balance
        SetBoneZ(clip, "bone_1/bone_2/bone_6",
            (0.00f, -160f), (0.09f, -225f), (0.22f, -215f), (0.36f, -172f));
        SetBoneZ(clip, "bone_1/bone_2/bone_6/bone_7",
            (0.00f, 45f), (0.09f, 25f), (0.22f, 30f), (0.36f, 22f));

        // Lead leg (bone_8 -> bone_9): snaps forward into a flying kick!
        SetBoneZ(clip, "bone_1/bone_8",
            (0.00f, -210f), (0.09f, -108f), (0.22f, -112f), (0.36f, -168f));
        SetBoneZ(clip, "bone_1/bone_8/bone_9",
            (0.00f, -75f), (0.09f, -6f), (0.22f, -10f), (0.36f, -32f));

        // Trailing leg (bone_10 -> bone_11): tucks tightly underneath
        SetBoneZ(clip, "bone_1/bone_10",
            (0.00f, 175f), (0.09f, 232f), (0.22f, 225f), (0.36f, 182f));
        SetBoneZ(clip, "bone_1/bone_10/bone_11",
            (0.00f, -20f), (0.09f, -95f), (0.22f, -88f), (0.36f, -25f));

        // Enable Kapila's real Attack PolygonCollider2D hitbox during strike frames (0.07s .. 0.24s)
        AnimationCurve hitCurve = new AnimationCurve(
            new Keyframe(0.00f, 0f, float.PositiveInfinity, float.PositiveInfinity),
            new Keyframe(0.07f, 1f, float.PositiveInfinity, float.PositiveInfinity),
            new Keyframe(0.24f, 0f, float.PositiveInfinity, float.PositiveInfinity),
            new Keyframe(0.36f, 0f, float.PositiveInfinity, float.PositiveInfinity)
        );
        for (int i = 0; i < hitCurve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(hitCurve, i, AnimationUtility.TangentMode.Constant);
            AnimationUtility.SetKeyRightTangentMode(hitCurve, i, AnimationUtility.TangentMode.Constant);
        }
        clip.SetCurve("bone_1/Attack", typeof(PolygonCollider2D), "m_Enabled", hitCurve);

        AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
        clipSettings.loopTime = false;
        clipSettings.stopTime = 0.36f;
        AnimationUtility.SetAnimationClipSettings(clip, clipSettings);

        if (isNew)
            AssetDatabase.CreateAsset(clip, clipPath);
        else
            EditorUtility.SetDirty(clip);

        // 2. Wire player_flying_attack into AirStates in AC_Player.controller
        AnimatorStateMachine airSM = FindSubStateMachine(controller.layers[0].stateMachine, "AirStates");
        if (airSM == null)
        {
            Debug.LogError("[PlayerAnimationSmoother] Could not find 'AirStates' sub-state machine in AC_Player.controller.");
            return;
        }

        AnimatorState flyingState = null;
        AnimatorState jumpState = null, risingState = null, fallingState = null;
        foreach (var child in airSM.states)
        {
            string n = child.state.name.ToLowerInvariant();
            if (n == "player_flying_attack") flyingState = child.state;
            else if (n == "player_jump") jumpState = child.state;
            else if (n == "player_rising") risingState = child.state;
            else if (n == "player_falling") fallingState = child.state;
        }

        if (flyingState == null)
        {
            flyingState = airSM.AddState("player_flying_attack", new Vector3(460f, 120f, 0f));
        }
        flyingState.motion = clip;

        // Copy Attack 2's PlayOneShotBehaviour sound onto Flying Attack so it has crisp strike audio
        AnimatorState atk1 = null, atk2 = null, atk3 = null;
        FindAttackStatesRecursive(controller.layers[0].stateMachine, ref atk1, ref atk2, ref atk3);
        if (atk2 != null && flyingState.behaviours.Length == 0)
        {
            foreach (var b in atk2.behaviours)
            {
                if (b is PlayOneShotBehaviour srcAudio)
                {
                    var dstAudio = flyingState.AddStateMachineBehaviour<PlayOneShotBehaviour>();
                    dstAudio.soundToPlay = srcAudio.soundToPlay;
                    dstAudio.volume = srcAudio.volume;
                    dstAudio.playOnEnter = true;
                    dstAudio.playOnExit = false;
                    dstAudio.playAfterDelay = false;
                    break;
                }
            }
        }

        // Transitions INTO player_flying_attack from Jump, Rising, and Falling on 'attack' trigger
        EnsureAirAttackEntry(jumpState, flyingState);
        EnsureAirAttackEntry(risingState, flyingState);
        EnsureAirAttackEntry(fallingState, flyingState);

        // Clear and set clean exit transitions FROM player_flying_attack
        var existing = flyingState.transitions;
        for (int i = existing.Length - 1; i >= 0; i--)
            flyingState.RemoveTransition(existing[i]);

        // [0] Land-cancel immediately if player touches the ground mid-air-attack
        var toGroundExit = flyingState.AddExitTransition();
        toGroundExit.hasExitTime = false;
        toGroundExit.hasFixedDuration = true;
        toGroundExit.duration = 0.05f;
        toGroundExit.AddCondition(AnimatorConditionMode.If, 0f, "isGrounded");

        // [1] Return smoothly to player_falling once the flying strike finishes in mid-air
        if (fallingState != null)
        {
            var toFall = flyingState.AddTransition(fallingState);
            toFall.hasExitTime = true;
            toFall.exitTime = 0.95f;
            toFall.hasFixedDuration = true;
            toFall.duration = 0.06f;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[PlayerAnimationSmoother] Added rigged Flying Attack (player_flying_attack.anim + AirStates transitions + hitbox + audio)!");
    }

    [MenuItem("Tools/Pie-Verse/Add Crouch Animation & Wiring")]
    public static void AddCrouchAnimation()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"[PlayerAnimationSmoother] Could not load {ControllerPath}");
            return;
        }

        BackupAsset(ControllerPath);

        // 1. Create or update rigged Crouch AnimationClip (1.0s subtle breathing crouch loop @ 60fps)
        const string clipPath = "Assets/Characters/Player/player_crouch.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        bool isNew = clip == null;
        if (isNew)
            clip = new AnimationClip { name = "player_crouch" };
        else
            clip.ClearCurves();

        clip.frameRate = 60f;

        // Low combat crouch pose with gentle breathing loop (0.0s -> 0.5s -> 1.0s)
        SetBoneZ(clip, "bone_1",
            (0.00f, 64f), (0.50f, 61f), (1.00f, 64f));              // Hunched forward low
        SetBoneZ(clip, "bone_1/bone_2",
            (0.00f, -6f), (0.50f, -9f), (1.00f, -6f));
        SetBoneZ(clip, "bone_1/bone_2/bone_3",
            (0.00f, 22f), (0.50f, 25f), (1.00f, 22f));              // Head raised looking forward

        // Arms tucked in low guard
        SetBoneZ(clip, "bone_1/bone_2/bone_4",
            (0.00f, 168f), (0.50f, 174f), (1.00f, 168f));
        SetBoneZ(clip, "bone_1/bone_2/bone_4/bone_5",
            (0.00f, 72f), (0.50f, 78f), (1.00f, 72f));
        SetBoneZ(clip, "bone_1/bone_2/bone_6",
            (0.00f, -158f), (0.50f, -152f), (1.00f, -158f));
        SetBoneZ(clip, "bone_1/bone_2/bone_6/bone_7",
            (0.00f, 68f), (0.50f, 74f), (1.00f, 68f));

        // Legs bent deep in a crouch stance
        SetBoneZ(clip, "bone_1/bone_8",
            (0.00f, -126f), (0.50f, -122f), (1.00f, -126f));
        SetBoneZ(clip, "bone_1/bone_8/bone_9",
            (0.00f, -108f), (0.50f, -112f), (1.00f, -108f));
        SetBoneZ(clip, "bone_1/bone_10",
            (0.00f, 212f), (0.50f, 216f), (1.00f, 212f));
        SetBoneZ(clip, "bone_1/bone_10/bone_11",
            (0.00f, -92f), (0.50f, -96f), (1.00f, -92f));

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.stopTime = 1.0f;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew)
            AssetDatabase.CreateAsset(clip, clipPath);
        else
            EditorUtility.SetDirty(clip);

        // 2. Ensure 'isCrouching' bool parameter exists on AC_Player.controller
        bool hasCrouchParam = false;
        foreach (var p in controller.parameters)
        {
            if (p.name == "isCrouching") { hasCrouchParam = true; break; }
        }
        if (!hasCrouchParam)
            controller.AddParameter("isCrouching", AnimatorControllerParameterType.Bool);

        // 3. Wire player_crouch into GroundStates
        AnimatorStateMachine groundSM = FindSubStateMachine(controller.layers[0].stateMachine, "GroundStates");
        if (groundSM == null)
        {
            Debug.LogError("[PlayerAnimationSmoother] Could not find 'GroundStates' sub-state machine in AC_Player.controller.");
            return;
        }

        AnimatorState crouchState = null;
        AnimatorState idleState = null, walkState = null, runState = null;
        foreach (var child in groundSM.states)
        {
            string n = child.state.name.ToLowerInvariant();
            if (n == "player_crouch") crouchState = child.state;
            else if (n == "player_idle") idleState = child.state;
            else if (n == "player_walking") walkState = child.state;
            else if (n == "player_run") runState = child.state;
        }

        if (crouchState == null)
            crouchState = groundSM.AddState("player_crouch", new Vector3(320f, 240f, 0f));

        crouchState.motion = clip;

        // Transitions INTO player_crouch from Idle, Walk, Run when isCrouching == true
        EnsureBoolTransition(idleState, crouchState, "isCrouching", true, 0.08f);
        EnsureBoolTransition(walkState, crouchState, "isCrouching", true, 0.08f);
        EnsureBoolTransition(runState, crouchState, "isCrouching", true, 0.08f);

        // Clear and rebuild transitions OUT of player_crouch
        var existing = crouchState.transitions;
        for (int i = existing.Length - 1; i >= 0; i--)
            crouchState.RemoveTransition(existing[i]);

        // Stand back up cleanly
        if (idleState != null)
        {
            var toIdle = crouchState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.hasFixedDuration = true;
            toIdle.duration = 0.08f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isCrouching");
        }

        // Allow instant jump, attack, or fall out of crouch
        var toExitJump = crouchState.AddExitTransition();
        toExitJump.hasExitTime = false;
        toExitJump.hasFixedDuration = true;
        toExitJump.duration = 0.05f;
        toExitJump.AddCondition(AnimatorConditionMode.If, 0f, "jump");

        var toExitAttack = crouchState.AddExitTransition();
        toExitAttack.hasExitTime = false;
        toExitAttack.hasFixedDuration = true;
        toExitAttack.duration = 0.04f;
        toExitAttack.AddCondition(AnimatorConditionMode.If, 0f, "attack");

        var toExitAir = crouchState.AddExitTransition();
        toExitAir.hasExitTime = false;
        toExitAir.hasFixedDuration = true;
        toExitAir.duration = 0.06f;
        toExitAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "isGrounded");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[PlayerAnimationSmoother] Added rigged Crouch (player_crouch.anim + isCrouching param + GroundStates transitions)!");
    }

    private static void EnsureBoolTransition(AnimatorState fromState, AnimatorState toState, string param, bool value, float duration)
    {
        if (fromState == null || toState == null) return;
        foreach (var t in fromState.transitions)
        {
            if (t.destinationState == toState)
            {
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.duration = duration;
                return;
            }
        }
        var tr = fromState.AddTransition(toState);
        tr.hasExitTime = false;
        tr.hasFixedDuration = true;
        tr.duration = duration;
        tr.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
    }

    private static void SetBoneZ(AnimationClip clip, string path, params (float time, float z)[] keys)
    {
        Keyframe[] xKeys = new Keyframe[keys.Length];
        Keyframe[] yKeys = new Keyframe[keys.Length];
        Keyframe[] zKeys = new Keyframe[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            xKeys[i] = new Keyframe(keys[i].time, 0f);
            yKeys[i] = new Keyframe(keys[i].time, 0f);
            zKeys[i] = new Keyframe(keys[i].time, keys[i].z);
        }

        AnimationCurve cx = new AnimationCurve(xKeys);
        AnimationCurve cy = new AnimationCurve(yKeys);
        AnimationCurve cz = new AnimationCurve(zKeys);
        for (int i = 0; i < keys.Length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(cz, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(cz, i, AnimationUtility.TangentMode.ClampedAuto);
        }

        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.x"), cx);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.y"), cy);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.z"), cz);
    }

    private static AnimatorStateMachine FindSubStateMachine(AnimatorStateMachine sm, string targetName)
    {
        if (sm == null) return null;
        if (sm.name == targetName) return sm;
        foreach (var sub in sm.stateMachines)
        {
            var found = FindSubStateMachine(sub.stateMachine, targetName);
            if (found != null) return found;
        }
        return null;
    }

    private static void EnsureAirAttackEntry(AnimatorState fromState, AnimatorState flyingState)
    {
        if (fromState == null || flyingState == null) return;
        foreach (var t in fromState.transitions)
        {
            if (t.destinationState == flyingState)
            {
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.duration = 0.04f;
                return;
            }
        }
        var tr = fromState.AddTransition(flyingState);
        tr.hasExitTime = false;
        tr.hasFixedDuration = true;
        tr.duration = 0.04f;
        tr.AddCondition(AnimatorConditionMode.If, 0f, "attack");
    }

    private static void FixAttackComboFlowInternal(AnimatorController controller)
    {
        AnimatorState atk1 = null, atk2 = null, atk3 = null;
        foreach (var layer in controller.layers)
        {
            FindAttackStatesRecursive(layer.stateMachine, ref atk1, ref atk2, ref atk3);
        }

        if (atk1 == null || atk2 == null || atk3 == null)
        {
            Debug.LogWarning("[PlayerAnimationSmoother] Could not find all 3 attack states (player_attack1/2/3).");
            return;
        }

        // Rewire transitions so combo continuation ALWAYS has priority (index 0) over Exit (index 1)
        ConfigureAttackStateTransitions(atk1, atk2, comboExitTime: 0.65f, finishExitTime: 0.98f);
        ConfigureAttackStateTransitions(atk2, atk3, comboExitTime: 0.65f, finishExitTime: 0.98f);
        ConfigureAttackStateTransitions(atk3, atk1, comboExitTime: 0.72f, finishExitTime: 0.95f);

        EditorUtility.SetDirty(controller);
    }

    private static void FindAttackStatesRecursive(AnimatorStateMachine sm, ref AnimatorState atk1, ref AnimatorState atk2, ref AnimatorState atk3)
    {
        if (sm == null) return;
        foreach (var child in sm.states)
        {
            if (child.state == null) continue;
            string n = child.state.name.ToLowerInvariant();
            if (n == "player_attack1") atk1 = child.state;
            else if (n == "player_attack2") atk2 = child.state;
            else if (n == "player_attack3") atk3 = child.state;
        }
        foreach (var sub in sm.stateMachines)
            FindAttackStatesRecursive(sub.stateMachine, ref atk1, ref atk2, ref atk3);
    }

    private static void ConfigureAttackStateTransitions(AnimatorState fromState, AnimatorState nextComboState, float comboExitTime, float finishExitTime)
    {
        // Clear existing transitions on this attack state so priority order is guaranteed
        var existing = fromState.transitions;
        for (int i = existing.Length - 1; i >= 0; i--)
        {
            fromState.RemoveTransition(existing[i]);
        }

        // [0] Priority 1: Continue combo (attack1 -> attack2 -> attack3 -> attack1) when player clicked attack
        var toNext = fromState.AddTransition(nextComboState);
        toNext.hasExitTime = true;
        toNext.exitTime = comboExitTime;
        toNext.hasFixedDuration = true;
        toNext.duration = 0.05f;
        toNext.AddCondition(AnimatorConditionMode.If, 0f, "attack");

        // [1] Priority 2: Exit back to GroundStates if player stopped clicking
        var toExit = fromState.AddExitTransition();
        toExit.hasExitTime = true;
        toExit.exitTime = finishExitTime;
        toExit.hasFixedDuration = true;
        toExit.duration = 0.06f;
    }

    [MenuItem("Tools/Pie-Verse/Restore Original Player Animations (Undo)")]
    public static void RestoreOriginalPlayerAnimations()
    {
        if (!Directory.Exists(BackupFolder))
        {
            Debug.LogWarning($"[PlayerAnimationSmoother] No backup folder found at '{BackupFolder}'.");
            return;
        }

        int restored = 0;
        foreach (string srcFile in Directory.GetFiles(BackupFolder, "*", SearchOption.AllDirectories))
        {
            string relPath = srcFile.Substring(BackupFolder.Length + 1);
            string dstFile = Path.Combine(ProjectRoot, relPath);
            Directory.CreateDirectory(Path.GetDirectoryName(dstFile));
            File.Copy(srcFile, dstFile, overwrite: true);
            restored++;
        }

        AssetDatabase.Refresh();
        Debug.Log($"[PlayerAnimationSmoother] Restored {restored} original files from '{BackupFolder}'.");
    }

    private static void BackupAsset(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath)) return;
        string srcFull = Path.Combine(ProjectRoot, assetPath);
        string dstFull = Path.Combine(BackupFolder, assetPath);

        if (!File.Exists(srcFull) || File.Exists(dstFull))
            return; // Never overwrite the original backup!

        Directory.CreateDirectory(Path.GetDirectoryName(dstFull));
        File.Copy(srcFull, dstFull, overwrite: false);
    }

    private static void CollectClipsRecursive(AnimatorStateMachine sm, Dictionary<string, AnimationClip> outClips)
    {
        if (sm == null) return;
        foreach (var child in sm.states)
        {
            if (child.state != null && child.state.motion is AnimationClip clip)
            {
                string path = AssetDatabase.GetAssetPath(clip);
                if (!string.IsNullOrEmpty(path) && !outClips.ContainsKey(path))
                    outClips[path] = clip;
            }
        }
        foreach (var sub in sm.stateMachines)
        {
            CollectClipsRecursive(sub.stateMachine, outClips);
        }
    }

    private static int SmoothClip(AnimationClip clip, string assetPath, bool closeLoop, float extraLoopBeat, float timeScale)
    {
        if (clip == null) return 0;

        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
        if (bindings == null || bindings.Length == 0) return 0;

        float originalMaxTime = 0f;
        foreach (var b in bindings)
        {
            AnimationCurve c = AnimationUtility.GetEditorCurve(clip, b);
            if (c != null && c.length > 0)
            {
                float lastT = c.keys[c.length - 1].time;
                if (lastT > originalMaxTime) originalMaxTime = lastT;
            }
        }

        if (originalMaxTime <= 0.001f)
            return 0;

        float scaledMaxTime = originalMaxTime * timeScale;
        float targetEndTime = closeLoop ? (scaledMaxTime + extraLoopBeat) : scaledMaxTime;

        clip.frameRate = 60f;

        foreach (var binding in bindings)
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null || curve.length == 0) continue;

            bool isTransformCurve = binding.type == typeof(Transform);
            bool isRotationCurve = isTransformCurve &&
                (binding.propertyName.StartsWith("localEulerAnglesRaw") || binding.propertyName.StartsWith("m_LocalRotation"));

            var keys = new List<Keyframe>(curve.length + 1);
            for (int i = 0; i < curve.length; i++)
            {
                Keyframe k = curve.keys[i];
                k.time *= timeScale;
                keys.Add(k);
            }

            // Unwrap >180 degree Euler jumps so limbs always take the shortest arc
            if (isRotationCurve && keys.Count >= 2)
            {
                for (int i = 1; i < keys.Count; i++)
                {
                    float prev = keys[i - 1].value;
                    float curr = keys[i].value;
                    while (curr - prev > 180f) curr -= 360f;
                    while (curr - prev < -180f) curr += 360f;
                    Keyframe k = keys[i];
                    k.value = curr;
                    keys[i] = k;
                }
            }

            // Close looping clips cleanly back to exact t=0 pose
            if (closeLoop && isTransformCurve && keys.Count >= 1)
            {
                float startVal = keys[0].value;
                if (isRotationCurve)
                {
                    float prev = keys[keys.Count - 1].value;
                    while (startVal - prev > 180f) startVal -= 360f;
                    while (startVal - prev < -180f) startVal += 360f;
                }

                float lastT = keys[keys.Count - 1].time;
                if (targetEndTime - lastT > 0.01f)
                {
                    keys.Add(new Keyframe(targetEndTime, startVal));
                }
                else
                {
                    Keyframe last = keys[keys.Count - 1];
                    last.time = targetEndTime;
                    last.value = startVal;
                    keys[keys.Count - 1] = last;
                }
            }

            AnimationCurve newCurve = new AnimationCurve(keys.ToArray());

            if (isTransformCurve && newCurve.length >= 2)
            {
                for (int i = 0; i < newCurve.length; i++)
                {
                    AnimationUtility.SetKeyBroken(newCurve, i, false);
                    AnimationUtility.SetKeyLeftTangentMode(newCurve, i, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(newCurve, i, AnimationUtility.TangentMode.ClampedAuto);
                }

                // Match start & end tangent slopes for seamless looping
                if (closeLoop && newCurve.length >= 3)
                {
                    Keyframe k0 = newCurve.keys[0];
                    Keyframe k1 = newCurve.keys[1];
                    Keyframe kPrev = newCurve.keys[newCurve.length - 2];
                    Keyframe kEnd = newCurve.keys[newCurve.length - 1];

                    float dt = (k1.time - k0.time) + (kEnd.time - kPrev.time);
                    if (dt > 0.0001f)
                    {
                        float dv = (k1.value - k0.value) + (kEnd.value - kPrev.value);
                        float seamSlope = dv / dt;

                        AnimationUtility.SetKeyLeftTangentMode(newCurve, 0, AnimationUtility.TangentMode.Free);
                        AnimationUtility.SetKeyRightTangentMode(newCurve, 0, AnimationUtility.TangentMode.Free);
                        AnimationUtility.SetKeyLeftTangentMode(newCurve, newCurve.length - 1, AnimationUtility.TangentMode.Free);
                        AnimationUtility.SetKeyRightTangentMode(newCurve, newCurve.length - 1, AnimationUtility.TangentMode.Free);

                        k0 = newCurve.keys[0];
                        k0.inTangent = seamSlope;
                        k0.outTangent = seamSlope;
                        newCurve.MoveKey(0, k0);

                        kEnd = newCurve.keys[newCurve.length - 1];
                        kEnd.inTangent = seamSlope;
                        kEnd.outTangent = seamSlope;
                        newCurve.MoveKey(newCurve.length - 1, kEnd);
                    }
                }
            }

            AnimationUtility.SetEditorCurve(clip, binding, newCurve);
        }

        if (closeLoop)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.stopTime = targetEndTime;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }

        EditorUtility.SetDirty(clip);
        Debug.Log($"[PlayerAnimationSmoother] Smoothed {assetPath} (60fps, stop={targetEndTime:0.00}s, closeLoop={closeLoop})");
        return 1;
    }

    private static int SmoothAnimatorController(AnimatorController controller)
    {
        int updated = 0;
        foreach (var layer in controller.layers)
            updated += SmoothStateMachineRecursive(layer.stateMachine);

        EditorUtility.SetDirty(controller);
        return updated;
    }

    private static int SmoothStateMachineRecursive(AnimatorStateMachine sm)
    {
        if (sm == null) return 0;
        int count = 0;

        foreach (var t in sm.anyStateTransitions)
            if (ApplySmoothTransition(t, "AnyState")) count++;

        foreach (var childState in sm.states)
        {
            AnimatorState state = childState.state;
            foreach (var t in state.transitions)
                if (ApplySmoothTransition(t, state.name)) count++;
        }

        foreach (var sub in sm.stateMachines)
            count += SmoothStateMachineRecursive(sub.stateMachine);

        return count;
    }

    private static bool ApplySmoothTransition(AnimatorStateTransition t, string fromStateName)
    {
        if (t == null) return false;
        bool changed = false;

        string dstName = t.destinationState != null
            ? t.destinationState.name
            : (t.destinationStateMachine != null ? t.destinationStateMachine.name : "Exit");

        if (fromStateName == "Player_idle" && dstName == "Player_walking" && t.hasExitTime)
        {
            t.hasExitTime = false;
            changed = true;
        }

        if (t.duration <= 0.001f)
        {
            t.hasFixedDuration = true;
            if (dstName.Contains("attack") || HasCondition(t, "attack"))
                t.duration = 0.04f;
            else if (dstName.Contains("hit") || dstName.Contains("death"))
                t.duration = 0.05f;
            else if (dstName.Contains("jump") || dstName.Contains("rising") || dstName.Contains("falling") || HasCondition(t, "jump"))
                t.duration = 0.07f;
            else
                t.duration = 0.09f;

            changed = true;
        }

        return changed;
    }

    private static bool HasCondition(AnimatorStateTransition t, string paramName)
    {
        if (t.conditions == null) return false;
        foreach (var c in t.conditions)
            if (c.parameter == paramName) return true;
        return false;
    }

    private static bool EnablePlayerRigidbodyInterpolation()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (prefabRoot == null) return false;

        bool changed = false;
        Rigidbody2D rb = prefabRoot.GetComponent<Rigidbody2D>();
        if (rb != null && rb.interpolation != RigidbodyInterpolation2D.Interpolate)
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            changed = true;
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        }

        PrefabUtility.UnloadPrefabContents(prefabRoot);
        return changed;
    }
}
