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
