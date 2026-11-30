using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WizardVfxLoop : MonoBehaviour
{
    [SerializeField, Min(1f)] private float framesPerSecond = 12f;
    [SerializeField] private Sprite[] spriteFrames = Array.Empty<Sprite>();
    [SerializeField] private Texture2D[] laserFrames = Array.Empty<Texture2D>();

    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTex = Shader.PropertyToID("_MainTex");

    private SpriteRenderer spriteRenderer;
    private LineRenderer laserRenderer;
    private MaterialPropertyBlock laserProperties;
    private int laserTextureProperty;
    private int frameCount;
    private int currentFrame;
    private float elapsed;

    private void Awake()
    {
        if (TryGetComponent(out laserRenderer))
        {
            frameCount = laserFrames?.Length ?? 0;
            Material material = laserRenderer.sharedMaterial;
            if (material == null || (!material.HasProperty(BaseMap) && !material.HasProperty(MainTex)))
            {
                Debug.LogWarning("WizardVfxLoop: assign a laser material with a Base Map or Main Texture.", this);
                enabled = false;
                return;
            }

            laserTextureProperty = material.HasProperty(BaseMap) ? BaseMap : MainTex;
            laserProperties = new MaterialPropertyBlock();
        }
        else if (TryGetComponent(out spriteRenderer))
        {
            frameCount = spriteFrames?.Length ?? 0;
        }

        if (frameCount == 0)
        {
            Debug.LogWarning("WizardVfxLoop: assign the frames for this Sprite Renderer or Line Renderer.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        elapsed = 0f;
        currentFrame = -1;
    }

    private void LateUpdate()
    {
        if (laserRenderer != null && !laserRenderer.enabled)
        {
            elapsed = 0f;
            currentFrame = -1;
            return;
        }

        float rate = Mathf.Max(1f, framesPerSecond);
        int frame = Mathf.Min(frameCount - 1, Mathf.FloorToInt(elapsed * rate));
        if (frame != currentFrame)
        {
            ShowFrame(frame);
            currentFrame = frame;
        }

        elapsed = Mathf.Repeat(elapsed + Time.deltaTime, frameCount / rate);
    }

    private void ShowFrame(int frame)
    {
        if (laserRenderer != null)
        {
            Texture2D texture = laserFrames[frame];
            if (texture == null)
                return;

            laserRenderer.GetPropertyBlock(laserProperties);
            laserProperties.SetTexture(laserTextureProperty, texture);
            laserRenderer.SetPropertyBlock(laserProperties);
            return;
        }

        Sprite sprite = spriteFrames[frame];
        if (sprite != null)
            spriteRenderer.sprite = sprite;
    }
}

