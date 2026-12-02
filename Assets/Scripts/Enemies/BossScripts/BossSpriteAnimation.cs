using System;
using UnityEngine;
using Game.Combat;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(BossController), typeof(Health))]
public sealed class BossSpriteAnimation : MonoBehaviour
{
    [Serializable]
    public sealed class Clips
    {
        public Sprite[] idle = Array.Empty<Sprite>();
        public Sprite[] move = Array.Empty<Sprite>();
        public Sprite[] shoot = Array.Empty<Sprite>();
        public Sprite[] laser = Array.Empty<Sprite>();
        public Sprite[] hurt = Array.Empty<Sprite>();
        public Sprite[] transform = Array.Empty<Sprite>();
        public Sprite[] shockwave = Array.Empty<Sprite>();
        public Sprite[] death = Array.Empty<Sprite>();
    }

    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Clips knight = new Clips();
    [SerializeField] private Clips spirit = new Clips();
    [SerializeField, Min(0.1f)] private float idleFps = 6f;
    [SerializeField, Min(0.1f)] private float moveFps = 10f;
    [SerializeField, Min(0.1f)] private float attackFps = 12f;
    [SerializeField, Min(0.1f)] private float transformFps = 8f;
    [SerializeField, Min(0)] private int releaseFrame = 3;

    private BossController boss;
    private BossLaserAttack laser;
    private BossShockwaveAttack wave;
    private Health health;
    private Vector3 previousPosition;
    private float movedAt = float.NegativeInfinity;
    private float shotAt = float.NegativeInfinity;
    private float hurtAt = float.NegativeInfinity;
    private float transformedAt = float.NegativeInfinity;
    private float transformEndsAt = float.NegativeInfinity;
    private float diedAt = float.NegativeInfinity;
    private float castAt;
    private int castKind;
    private int previousHealth;
    private bool dying;

    public bool IsTransitioning => !dying && Time.time < transformEndsAt;

    private void Awake()
    {
        boss = GetComponent<BossController>();
        laser = GetComponent<BossLaserAttack>();
        wave = GetComponent<BossShockwaveAttack>();
        health = GetComponent<Health>();
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        if (body != null)
        {
            Animator oldAnimator = body.GetComponent<Animator>();
            if (oldAnimator != null) oldAnimator.enabled = false;
            SpriteFrameAnimator oldFrames = body.GetComponent<SpriteFrameAnimator>();
            if (oldFrames != null) oldFrames.enabled = false;
        }
    }

    private void OnEnable()
    {
        previousPosition = transform.position;
        previousHealth = health.Current;
        shotAt = hurtAt = movedAt = float.NegativeInfinity;
        transformedAt = transformEndsAt = diedAt = float.NegativeInfinity;
        dying = false;
        castKind = 0;
        boss.ShotFired += OnShot;
    }

    private void OnDisable() => boss.ShotFired -= OnShot;
    private void OnShot() => shotAt = Time.time;

    public void BeginTransformation()
    {
        transformedAt = Time.time;
        transformEndsAt = transformedAt + Duration(knight.transform, transformFps);
        shotAt = hurtAt = float.NegativeInfinity;
        castKind = 0;
    }

    public float PlayDeath()
    {
        dying = true;
        diedAt = Time.time;
        transformEndsAt = float.NegativeInfinity;
        Sprite[] frames = boss.IsPhaseTwo ? spirit.death : knight.hurt;
        return Duration(frames, attackFps);
    }

    private void LateUpdate()
    {
        if (body == null) return;
        Vector3 delta = transform.position - previousPosition;
        previousPosition = transform.position;
        if (delta.sqrMagnitude > 0.00000001f) movedAt = Time.time;
        if (health.Current < previousHealth && health.IsAlive) hurtAt = Time.time;
        previousHealth = health.Current;

        Clips clips = boss.IsPhaseTwo ? spirit : knight;
        if (dying)
        {
            Show(boss.IsPhaseTwo ? spirit.death : knight.hurt,
                attackFps, Time.time - diedAt, false);
            return;
        }
        if (!health.IsAlive) return;
        if (IsTransitioning)
        {
            Show(knight.transform, transformFps, Time.time - transformedAt, false);
            return;
        }

        // Shockwave is deliberately restricted to the spirit phase.
        int kind = boss.IsPhaseTwo && wave != null && wave.isActiveAndEnabled && wave.IsBusy ? 2 :
            laser != null && laser.isActiveAndEnabled && laser.IsBusy ? 1 : 0;
        if (kind != castKind) { castKind = kind; castAt = Time.time; }
        if (kind != 0)
        {
            Sprite[] cast = kind == 2 ? clips.shockwave : clips.laser;
            Show(cast, attackFps, Time.time - castAt, false, 4);
            return;
        }

        float lead = Mathf.Clamp(releaseFrame, 0, Mathf.Max(0, clips.shoot.Length - 1)) / attackFps;
        float recovery = Mathf.Max(0f, Duration(clips.shoot, attackFps) - lead);
        if (Time.time - shotAt < recovery)
        {
            Show(clips.shoot, attackFps, lead + Time.time - shotAt, false);
            return;
        }
        if (boss.enabled && boss.CanAnimateActions && boss.ShotCountdown > 0f && boss.ShotCountdown <= lead)
        {
            Show(clips.shoot, attackFps, lead - boss.ShotCountdown, false);
            return;
        }
        if (Time.time - hurtAt < Duration(clips.hurt, attackFps))
        {
            Show(clips.hurt, attackFps, Time.time - hurtAt, false);
            return;
        }
        bool moving = Time.time - movedAt < 0.1f;
        Show(moving ? clips.move : clips.idle, moving ? moveFps : idleFps, Time.time, true);
    }

    private static float Duration(Sprite[] frames, float fps) =>
        (frames == null ? 0 : frames.Length) / Mathf.Max(0.1f, fps);

    private void Show(Sprite[] frames, float fps, float elapsed, bool loop, int holdFrame = int.MaxValue)
    {
        if (frames == null || frames.Length == 0) return;
        int frame = Mathf.Max(0, Mathf.FloorToInt(elapsed * fps));
        frame = loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1, holdFrame);
        body.sprite = frames[frame];
    }
}
