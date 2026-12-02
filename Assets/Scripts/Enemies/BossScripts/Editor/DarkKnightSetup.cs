#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class DarkKnightSetup
{
    private const string Folder = "Assets/Art/Sprites/Enemies/Boss/";
    private static readonly string[] KnightRows = { "Idle", "Move", "Shoot", "Laser", "Hurt", "Transform" };
    private static readonly string[] SpiritRows = { "Idle", "Move", "Shoot", "Laser", "Shockwave", "Death" };

    [MenuItem("Tools/Piv Anima/Setup Dark Knight")]
    private static void Setup()
    {
        GameObject selected = Selection.activeGameObject;
        BossController boss = selected == null ? null : selected.GetComponentInParent<BossController>();
        if (boss == null)
        {
            EditorUtility.DisplayDialog("Dark Knight", "Select the boss in the Hierarchy or open its prefab first.", "OK");
            return;
        }

        string knightPath = Folder + "Boss_Knight.png";
        string spiritPath = Folder + "Boss_Spirit.png";
        Slice(knightPath, "Knight", KnightRows, true);
        Slice(spiritPath, "Spirit", SpiritRows, false);

        BossSpriteAnimation animation = boss.GetComponent<BossSpriteAnimation>();
        if (animation == null) animation = Undo.AddComponent<BossSpriteAnimation>(boss.gameObject);
        Undo.RecordObject(animation, "Set boss animations");
        SerializedObject settings = new SerializedObject(animation);
        SpriteRenderer body = settings.FindProperty("body").objectReferenceValue as SpriteRenderer;
        if (body == null) body = boss.GetComponentInChildren<SpriteRenderer>();
        if (body == null) body = Undo.AddComponent<SpriteRenderer>(boss.gameObject);
        settings.FindProperty("body").objectReferenceValue = body;
        Fill(settings.FindProperty("knight"), knightPath, "Knight", KnightRows);
        Fill(settings.FindProperty("spirit"), spiritPath, "Spirit", SpiritRows);
        settings.ApplyModifiedProperties();

        Undo.RecordObject(body, "Set knight sprite");
        body.sprite = FindSprite(knightPath, "Knight_Idle_00");
        body.flipX = false;
        body.flipY = false;
        body.drawMode = SpriteDrawMode.Simple;
        body.color = Color.white;
        Animator previousAnimator = body.GetComponent<Animator>();
        if (previousAnimator != null) { Undo.RecordObject(previousAnimator, "Disable old animation"); previousAnimator.enabled = false; }
        SpriteFrameAnimator previousFrames = body.GetComponent<SpriteFrameAnimator>();
        if (previousFrames != null) { Undo.RecordObject(previousFrames, "Disable old frame animation"); previousFrames.enabled = false; }

        SerializedObject bossSettings = new SerializedObject(boss);
        SerializedProperty pointProperty = bossSettings.FindProperty("firePoint");
        Transform point = pointProperty.objectReferenceValue as Transform;
        if (point == null)
        {
            GameObject muzzle = new GameObject("FirePoint");
            Undo.RegisterCreatedObjectUndo(muzzle, "Create left hand fire point");
            muzzle.transform.SetParent(body.transform, false);
            point = muzzle.transform;
            pointProperty.objectReferenceValue = point;
            bossSettings.ApplyModifiedProperties();
        }
        // The left hand is on the viewer's RIGHT. Keep the gameplay origin at that palm.
        if (point != boss.transform && !body.transform.IsChildOf(point))
        {
            Undo.RecordObject(point, "Move fire point to left hand");
            float ppu = body.sprite.pixelsPerUnit;
            point.position = body.transform.TransformPoint(new Vector3(55.5f / ppu, 128.5f / ppu, 0f));
        }
        EditorUtility.SetDirty(body);
        EditorUtility.SetDirty(animation);
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        PrefabUtility.RecordPrefabInstancePropertyModifications(animation);
        if (point != null) PrefabUtility.RecordPrefabInstancePropertyModifications(point);
        Selection.activeGameObject = boss.gameObject;
        Debug.Log("Dark Knight ready: 72 animation frames, spirit-only shockwave, left-hand FirePoint. Use Knight_MagicOrb for the projectile sprite.", boss);
    }

    private static void Slice(string assetPath, string prefix, string[] rows, bool addOrb)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Missing sprite sheet: " + assetPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 96f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (texture.width % 6 != 0 || texture.height % 6 != 0)
            throw new InvalidOperationException("The atlas must divide evenly into six rows and columns.");

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null) throw new InvalidOperationException("Enable the 2D Sprite package in Package Manager.");
        provider.InitSpriteEditorDataProvider();
        var existing = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        SpriteRect[] rects = new SpriteRect[36 + (addOrb ? 1 : 0)];
        float w = texture.width / 6f, h = texture.height / 6f;
        for (int row = 0; row < 6; row++)
        for (int frame = 0; frame < 6; frame++)
        {
            string name = prefix + "_" + rows[row] + "_" + frame.ToString("00");
            rects[row * 6 + frame] = new SpriteRect
            {
                name = name,
                spriteID = existing.TryGetValue(name, out GUID id) ? id : GUID.Generate(),
                rect = new Rect(frame * w, texture.height - (row + 1) * h, w, h),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 0.05f)
            };
        }
        if (addOrb)
        {
            const string name = "Knight_MagicOrb";
            rects[36] = new SpriteRect
            {
                name = name,
                spriteID = existing.TryGetValue(name, out GUID id) ? id : GUID.Generate(),
                rect = new Rect(140, texture.height - 89, 40, 40),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }
        provider.SetSpriteRects(rects);
        ISpriteNameFileIdDataProvider names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null) names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
    }

    private static void Fill(SerializedProperty phase, string path, string prefix, string[] rows)
    {
        for (int row = 0; row < rows.Length; row++)
        {
            SerializedProperty frames = phase.FindPropertyRelative(rows[row].ToLowerInvariant());
            frames.arraySize = 6;
            for (int i = 0; i < 6; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = FindSprite(path, prefix + "_" + rows[row] + "_" + i.ToString("00"));
        }
    }

    private static Sprite FindSprite(string path, string name) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(s => s.name == name);
}
#endif
