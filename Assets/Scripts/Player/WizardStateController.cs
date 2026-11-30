using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public class WizardStateController : MonoBehaviour
{
    public enum WizardState
    {
        Idle = 0,
        Run = 1,
        Shoot = 2,
        Shield = 3,
        PowerShot = 4
    }

    [SerializeField] private Animator bodyAnimator;
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField, Min(0.01f)] private float shotAnimationDuration = 0.25f;
    [SerializeField, Min(0f)] private float movementThreshold = 0.05f;

    private static readonly int StateHash = Animator.StringToHash("State");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private Rigidbody2D rigidBody;
    private PlayerWeapon weapon;
    private PlayerShield shield;
    private PlayerChargedShot chargedShot;
    private float lastShotTime = float.NegativeInfinity;

    public WizardState CurrentState { get; private set; }
    public bool IsMoving { get; private set; }

    private void Awake()
    {
        rigidBody = GetComponent<Rigidbody2D>();
        weapon = GetComponent<PlayerWeapon>();
        shield = GetComponent<PlayerShield>();
        chargedShot = GetComponent<PlayerChargedShot>();
    }

    private void OnEnable()
    {
        lastShotTime = float.NegativeInfinity;
        if (weapon != null)
            weapon.ShotFired += OnShotFired;
    }

    private void OnDisable()
    {
        if (weapon != null)
            weapon.ShotFired -= OnShotFired;
        lastShotTime = float.NegativeInfinity;
        CurrentState = WizardState.Idle;
        IsMoving = false;
        if (bodyAnimator != null && bodyAnimator.runtimeAnimatorController != null)
        {
            bodyAnimator.SetInteger(StateHash, 0);
            bodyAnimator.SetFloat(SpeedHash, 0f);
        }
    }

    private void OnShotFired()
    {
        lastShotTime = Time.time;
    }

    private void LateUpdate()
    {
        // Read the results of the gameplay components after their Update calls.
        IsMoving = rigidBody.linearVelocity.sqrMagnitude >
            movementThreshold * movementThreshold;

        if (shield != null && shield.isActiveAndEnabled && shield.IsShieldActive)
        {
            CurrentState = WizardState.Shield;
            // Do not replay an old shot when the shield finishes.
            lastShotTime = float.NegativeInfinity;
        }
        else if (chargedShot != null && chargedShot.isActiveAndEnabled &&
                 chargedShot.IsLaserActive)
        {
            CurrentState = WizardState.PowerShot;
            lastShotTime = float.NegativeInfinity;
        }
        else if (weapon != null && weapon.isActiveAndEnabled &&
                 Time.time - lastShotTime < shotAnimationDuration)
        {
            CurrentState = WizardState.Shoot;
        }
        else
        {
            CurrentState = IsMoving ? WizardState.Run : WizardState.Idle;
        }

        if (bodyAnimator != null && bodyAnimator.runtimeAnimatorController != null)
        {
            bodyAnimator.SetInteger(StateHash, (int)CurrentState);
            bodyAnimator.SetFloat(SpeedHash, IsMoving ? 1f : 0f);
        }

        Vector2 direction = weapon != null
            ? weapon.AimDirection
            : rigidBody.linearVelocity;

        // Only mirror the body sprite; leave the player and weapon transforms alone.
        if (bodyRenderer != null && Mathf.Abs(direction.x) > 0.01f)
            bodyRenderer.flipX = direction.x < 0f;
    }
}

