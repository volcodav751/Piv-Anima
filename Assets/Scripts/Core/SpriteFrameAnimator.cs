using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
[AddComponentMenu("Animation/Sprite Frame Animator")]
public sealed class SpriteFrameAnimator : MonoBehaviour
{
    [Tooltip("Sprites in playback order. An empty slot hides the sprite for that frame.")]
    [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();
    [SerializeField, Min(0.01f)] private float framesPerSecond = 8f;
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool loop = true;

    private SpriteRenderer spriteRenderer;
    private int frameIndex;
    private int direction;
    private bool isLooping;
    private double elapsedFrames;

    private int FrameCount => frames?.Length ?? 0;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        direction = 0;
        if (FrameCount == 0)
            return;

        ShowFrame(0);
        if (playOnEnable)
            StartPlayback(1, loop);
    }

    private void Update()
    {
        int frameCount = FrameCount;
        if (direction == 0 || frameCount < 2)
            return;

        elapsedFrames += Time.deltaTime * Math.Max(0.01f, framesPerSecond);
        double steps = Math.Floor(elapsedFrames);
        if (steps < 1)
            return;

        elapsedFrames -= steps;
        if (isLooping)
        {
            ShowFrame((int)((frameIndex + steps) % frameCount));
            return;
        }

        int last = frameCount - 1;
        int next = (int)Math.Clamp(frameIndex + direction * steps, 0, last);
        ShowFrame(next);
        if (next == (direction > 0 ? last : 0))
            direction = 0;
    }

    public void Play()
    {
        if (!isActiveAndEnabled || FrameCount == 0)
            return;

        ShowFrame(0);
        StartPlayback(1, loop);
    }

    public void PlayForward()
    {
        StartPlayback(1, false);
    }

    public void PlayBackward()
    {
        StartPlayback(-1, false);
    }

    private void StartPlayback(int step, bool repeat)
    {
        if (!isActiveAndEnabled || FrameCount == 0)
            return;

        int endpoint = step > 0 ? FrameCount - 1 : 0;
        elapsedFrames = 0;
        isLooping = repeat;
        direction = FrameCount < 2 || (!repeat && frameIndex == endpoint) ? 0 : step;
    }

    private void ShowFrame(int index)
    {
        frameIndex = index;
        Sprite nextSprite = frames[index];
        if (spriteRenderer.sprite == nextSprite)
            return;

        Vector2 surfaceSize = spriteRenderer.size;
        spriteRenderer.sprite = nextSprite;
        if (spriteRenderer.drawMode != SpriteDrawMode.Simple)
            spriteRenderer.size = surfaceSize;
    }
}

