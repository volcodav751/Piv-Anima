#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class WizardAnimatorSetup
{
    public const string SheetPath = "Assets/Art/Sprites/WizardStates.png";
    public const string AnimationFolder = "Assets/Art/Animations/Wizard";
    public const string ControllerPath = AnimationFolder + "/WizardMage.controller";

    private static readonly string[] ClipNames =
        { "Idle", "Run", "Shoot", "ShootRun", "Shield", "PowerShot" };
    private static readonly float[] FrameRates = { 6f, 10f, 32f, 32f, 8f, 10f };

    [MenuItem("Tools/Piv Anima/Wizard/Apply to selected player")]
    public static void ApplyToSelectedPlayer()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            Debug.LogError("Select Player in the Hierarchy or its prefab in Project.");
            return;
        }

        string prefabPath = AssetDatabase.GetAssetPath(selected);
        if (PrefabUtility.IsPartOfPrefabAsset(selected) &&
            !string.IsNullOrEmpty(prefabPath) &&
            prefabPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (Apply(contents))
                    PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
        else
        {
            PlayerController player = selected.GetComponentInParent<PlayerController>();
            if (player == null)
            {
                Debug.LogError("The selection must belong to a PlayerController.");
                return;
            }
            Apply(player.gameObject);
        }
    }

    private static bool Apply(GameObject root)
    {
        if (root.GetComponent<PlayerController>() == null)
        {
            Debug.LogError("PlayerController is missing.", root);
            return false;
        }

        if (root.GetComponent<PlayerWeapon>() == null)
        {
            Debug.LogError("PlayerWeapon is missing. Restore PlayerWeapon.cs.meta from the updated package and let Unity reimport the script.", root);
            return false;
        }

        Transform spriteTransform = root.transform.Find("Visual/Sprite");
        SpriteRenderer body = spriteTransform != null
            ? spriteTransform.GetComponent<SpriteRenderer>() : null;

        if (body == null)
        {
            Animator existingAnimator = root.GetComponentInChildren<Animator>(true);
            if (existingAnimator != null)
                body = existingAnimator.GetComponent<SpriteRenderer>();
        }

        if (body == null)
        {
            Debug.LogError("Cannot find the body SpriteRenderer at Visual/Sprite.", root);
            return false;
        }

        float ppu = 40f;
        Vector2 pivot = new Vector2(0.5f, 0.5f);
        if (body.sprite != null)
        {
            ppu = body.sprite.pixelsPerUnit;
            if (!body.sprite.name.StartsWith("Wizard_", StringComparison.Ordinal))
            {
                ppu = 40f / body.sprite.bounds.size.y;
                pivot = new Vector2(
                    body.sprite.pivot.x / body.sprite.rect.width,
                    body.sprite.pivot.y / body.sprite.rect.height);
            }
            else
            {
                pivot = new Vector2(
                    body.sprite.pivot.x / body.sprite.rect.width,
                    body.sprite.pivot.y / body.sprite.rect.height);
            }
        }

        AnimatorController controller = BuildAssets(ppu, pivot);
        Animator animator = body.GetComponent<Animator>();
        if (animator == null)
            animator = Undo.AddComponent<Animator>(body.gameObject);

        WizardStateController state = root.GetComponent<WizardStateController>();
        if (state == null)
            state = Undo.AddComponent<WizardStateController>(root);

        Undo.RecordObject(animator, "Set wizard animator");
        Undo.RecordObject(body, "Set wizard sprite");
        Undo.RecordObject(state, "Configure wizard states");

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        body.sprite = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
            .OfType<Sprite>().First(s => s.name == "Wizard_Idle_00");

        SerializedObject settings = new SerializedObject(state);
        settings.FindProperty("bodyAnimator").objectReferenceValue = animator;
        settings.FindProperty("bodyRenderer").objectReferenceValue = body;
        settings.FindProperty("shotAnimationDuration").floatValue = 0.25f;
        settings.ApplyModifiedProperties();

        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        PrefabUtility.RecordPrefabInstancePropertyModifications(state);
        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(body);
        EditorUtility.SetDirty(state);
        AssetDatabase.SaveAssets();
        Debug.Log("Wizard ready: Idle, Run, Shoot, Shield, PowerShot. Save the scene/prefab.", root);
        return true;
    }

    [MenuItem("Tools/Piv Anima/Wizard/Build animation assets")]
    private static void BuildFromMenu()
    {
        BuildAssets(40f, new Vector2(0.5f, 0.5f));
    }

    public static AnimatorController BuildAssets(float pixelsPerUnit, Vector2 pivot)
    {
        EnsureFolder("Assets/Art");
        EnsureFolder("Assets/Art/Animations");
        EnsureFolder(AnimationFolder);

        TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException("Missing " + SheetPath);
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(SheetPath) == null)
            throw new InvalidOperationException($"Unity did not import {SheetPath}. Restore its .meta file from the updated package and reimport the PNG.");

        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != 136 || height != 240)
            throw new InvalidOperationException($"{SheetPath} must be 136 x 240. Unity read {width} x {height}. Check the PNG and its TextureImporter metadata.");

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = Mathf.Max(0.01f, pixelsPerUnit);
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null)
            throw new InvalidOperationException("Unity could not open WizardStates.png as a sprite sheet. Use the TextureImporter metadata from the updated package.");

        provider.InitSpriteEditorDataProvider();
        Dictionary<string, SpriteRect> previousSlices = provider.GetSpriteRects()
            .ToDictionary(slice => slice.name);
        var slices = new List<SpriteRect>();
        for (int row = 0; row < ClipNames.Length; row++)
        {
            for (int frame = 0; frame < 8; frame++)
            {
                string name = "Wizard_" + ClipNames[row] + "_" + frame.ToString("00");
                if (!previousSlices.TryGetValue(name, out SpriteRect slice))
                    slice = new SpriteRect { name = name, spriteID = GUID.Generate() };

                slice.rect = new Rect(frame * 17, height - (row + 1) * 40, 17, 40);
                slice.alignment = SpriteAlignment.Custom;
                slice.pivot = pivot;
                slices.Add(slice);
            }
        }
        provider.SetSpriteRects(slices.ToArray());
        ISpriteNameFileIdDataProvider spriteIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        spriteIds?.SetNameFileIdPairs(slices.Select(slice => new SpriteNameFileIdPair(slice.name, slice.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
            .OfType<Sprite>().ToDictionary(s => s.name);
        if (sprites.Count != 48)
            throw new InvalidOperationException("Expected 48 wizard sprites.");

        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        for (int row = 0; row < ClipNames.Length; row++)
        {
            string name = ClipNames[row];
            string clipPath = AnimationFolder + "/Wizard_" + name + ".anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = "Wizard_" + name };
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            clip.frameRate = FrameRates[row];
            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[9];
            for (int frame = 0; frame < 8; frame++)
                keys[frame] = new ObjectReferenceKeyframe
                {
                    time = frame / FrameRates[row],
                    value = sprites["Wizard_" + name + "_" + frame.ToString("00")]
                };
            keys[8] = new ObjectReferenceKeyframe
                { time = 8f / FrameRates[row], value = keys[0].value };

            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
            clipSettings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
            EditorUtility.SetDirty(clip);
            clips[name] = clip;
        }

        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        EnsureParameter(controller, "State", AnimatorControllerParameterType.Int);
        EnsureParameter(controller, "Speed", AnimatorControllerParameterType.Float);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        AnimatorState idle = EnsureState(machine, "Idle", clips["Idle"], new Vector3(300, 0));
        EnsureState(machine, "Run", clips["Run"], new Vector3(300, 70));

        AnimatorState shoot = EnsureState(machine, "Shoot", null, new Vector3(300, 140));
        BlendTree tree = shoot.motion as BlendTree;
        if (tree == null)
        {
            tree = new BlendTree { name = "Wizard shooting locomotion" };
            AssetDatabase.AddObjectToAsset(tree, controller);
        }
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.children = new[]
        {
            new ChildMotion { motion = clips["Shoot"], threshold = 0f, timeScale = 1f },
            new ChildMotion { motion = clips["ShootRun"], threshold = 1f, timeScale = 1f }
        };
        shoot.motion = tree;
        EditorUtility.SetDirty(tree);

        EnsureState(machine, "Shield", clips["Shield"], new Vector3(300, 210));
        EnsureState(machine, "PowerShot", clips["PowerShot"], new Vector3(300, 280));
        machine.defaultState = idle;

        for (int mode = 0; mode < 5; mode++)
        {
            string name = ((WizardStateController.WizardState)mode).ToString();
            AnimatorState target = machine.states.First(s => s.state.name == name).state;
            AnimatorStateTransition transition = machine.anyStateTransitions.FirstOrDefault(
                t => t.destinationState == target && t.conditions.Any(
                    c => c.parameter == "State" &&
                         c.mode == AnimatorConditionMode.Equals && c.threshold == mode));
            if (transition == null)
            {
                transition = machine.AddAnyStateTransition(target);
                transition.AddCondition(AnimatorConditionMode.Equals, mode, "State");
            }
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = 0f;
            transition.canTransitionToSelf = false;
            EditorUtility.SetDirty(transition);
        }

        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void EnsureParameter(AnimatorController controller, string name,
        AnimatorControllerParameterType type)
    {
        AnimatorControllerParameter parameter =
            controller.parameters.FirstOrDefault(p => p.name == name);
        if (parameter == null)
            controller.AddParameter(name, type);
        else if (parameter.type != type)
            throw new InvalidOperationException("Wrong Animator parameter type: " + name);
    }

    private static AnimatorState EnsureState(AnimatorStateMachine machine, string name,
        Motion motion, Vector3 position)
    {
        AnimatorState state = machine.states.FirstOrDefault(s => s.state.name == name).state;
        if (state == null)
            state = machine.AddState(name, position);
        if (motion != null)
            state.motion = motion;
        state.writeDefaultValues = false;
        EditorUtility.SetDirty(state);
        return state;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
#endif

