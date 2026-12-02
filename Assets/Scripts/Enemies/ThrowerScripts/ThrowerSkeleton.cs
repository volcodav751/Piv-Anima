
using System.Collections;
using Game.Combat;
using Game.Enemies;
using UnityEngine;

namespace Game.Enemies.Thrower
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(EnemyPathfinder2D))]
    public class ThrowerSkeleton : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField]
        private ThrowerEnemyData data;

        [Header("References")]
        [SerializeField]
        private SpriteRenderer bodyRenderer;

        [SerializeField]
        private Transform throwPoint;

        [SerializeField]
        private Transform target;

        [SerializeField]
        private string playerTag = "Player";

        [Header("Animation")]
        [SerializeField]
        private Animator bodyAnimator;

        [SerializeField, Min(0f)]
        private float throwReleaseDelay = 0.25f;

        [SerializeField, Min(0.01f)]
        private float throwAnimationDuration = 0.5f;

        [SerializeField, Min(0.01f)]
        private float deathAnimationDuration = 1.25f;

        private static readonly int StateHash =
            Animator.StringToHash("State");

        private enum AnimationState
        {
            Idle = 0,
            Run = 1,
            Throw = 2,
            Death = 3
        }

        private Rigidbody2D rb;
        private Health health;
        private EnemyPathfinder2D pathfinder;
        private Collider2D[] colliders;

        private IDamageable targetHealth;

        private float nextThrowTime;

        private bool isDead;
        private bool isThrowing;

        private Coroutine throwRoutine;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            pathfinder = GetComponent<EnemyPathfinder2D>();

            colliders =
                GetComponentsInChildren<Collider2D>();

            if (bodyRenderer == null)
            {
                bodyRenderer =
                    GetComponentInChildren<SpriteRenderer>();
            }

            if (bodyAnimator == null &&
                bodyRenderer != null)
            {
                bodyAnimator =
                    bodyRenderer.GetComponent<Animator>();
            }

            if (data == null)
            {
                Debug.LogError(
                    $"{name}: ThrowerEnemyData is not assigned.",
                    this
                );

                enabled = false;
                return;
            }

            health.SetMaxHealth(data.maxHealth);
        }

        private void OnEnable()
        {
            if (health != null)
            {
                health.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Died -= OnDied;
            }

            if (throwRoutine != null)
            {
                StopCoroutine(throwRoutine);
                throwRoutine = null;
            }

            isThrowing = false;
        }

        private void Start()
        {
            FindTarget();

            SetAnimation(AnimationState.Idle);
        }

        private void FixedUpdate()
        {
            if (isDead)
            {
                return;
            }

            if (isThrowing)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            if (!HasValidTarget())
            {
                FindTarget();

                rb.linearVelocity = Vector2.zero;

                SetAnimation(AnimationState.Idle);
                return;
            }

            Vector2 toTarget =
                (Vector2)target.position - rb.position;

            float distance = toTarget.magnitude;

            if (distance > data.detectionRadius)
            {
                rb.linearVelocity = Vector2.zero;

                SetAnimation(AnimationState.Idle);
                return;
            }

            UpdateFacing(toTarget);

            TryThrowMolotov(distance);

            if (isThrowing)
            {
                return;
            }

            if (distance < data.retreatDistance)
            {
                MoveAwayFromTarget(toTarget);

                return;
            }

            if (distance > data.preferredDistance)
            {
                MoveTowardsTarget();

                return;
            }

            rb.linearVelocity = Vector2.zero;

            SetAnimation(AnimationState.Idle);
        }

        private void MoveTowardsTarget()
        {
            Vector2 direction =
                pathfinder.GetDirection(
                    rb.position,
                    target.position
                );

            if (direction == Vector2.zero)
            {
                direction =
                    ((Vector2)target.position -
                     rb.position).normalized;
            }

            rb.linearVelocity =
                direction * data.moveSpeed;

            SetAnimation(AnimationState.Run);
        }

        private void MoveAwayFromTarget(Vector2 toTarget)
        {
            Vector2 direction =
                -toTarget.normalized;

            rb.linearVelocity =
                direction * data.moveSpeed;

            SetAnimation(AnimationState.Run);
        }

        private void TryThrowMolotov(float distance)
        {
            if (isDead || isThrowing)
            {
                return;
            }

            if (distance > data.throwRange)
            {
                return;
            }

            if (Time.time < nextThrowTime)
            {
                return;
            }

            if (data.molotovPrefab == null)
            {
                Debug.LogWarning(
                    $"{name}: Molotov prefab is not assigned.",
                    this
                );

                return;
            }

            if (!HasValidTarget())
            {
                return;
            }

            throwRoutine =
                StartCoroutine(ThrowRoutine());
        }

        private IEnumerator ThrowRoutine()
        {
            isThrowing = true;

            nextThrowTime =
                Time.time + data.throwCooldown;

            rb.linearVelocity = Vector2.zero;

            SetAnimation(AnimationState.Throw);

            float releaseDelay = Mathf.Clamp(
                throwReleaseDelay,
                0f,
                throwAnimationDuration
            );

            yield return new WaitForSeconds(releaseDelay);

            if (!isDead && HasValidTarget())
            {
                UpdateFacing(
                    (Vector2)target.position - rb.position
                );

                Vector3 spawnPosition =
                    throwPoint != null
                        ? throwPoint.position
                        : transform.position;

                MolotovProjectile molotov =
                    Instantiate(
                        data.molotovPrefab,
                        spawnPosition,
                        Quaternion.identity
                    );

                molotov.Launch(target.position);
            }

            float remainingTime =
                throwAnimationDuration - releaseDelay;

            if (remainingTime > 0f)
            {
                yield return new WaitForSeconds(remainingTime);
            }

            isThrowing = false;
            throwRoutine = null;

            nextThrowTime = Mathf.Max(
                nextThrowTime,
                Time.time + 0.1f
            );

            if (!isDead)
            {
                SetAnimation(AnimationState.Idle);
            }
        }

        private void FindTarget()
        {
            GameObject player =
                GameObject.FindGameObjectWithTag(playerTag);

            if (player == null)
            {
                target = null;
                targetHealth = null;
                return;
            }

            target = player.transform;

            targetHealth =
                player.GetComponentInParent<IDamageable>();
        }

        private bool HasValidTarget()
        {
            if (target == null)
            {
                return false;
            }

            if (!target.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (targetHealth != null &&
                !targetHealth.IsAlive)
            {
                return false;
            }

            return true;
        }

        private void UpdateFacing(Vector2 direction)
        {
            if (bodyRenderer == null)
            {
                return;
            }

            if (Mathf.Abs(direction.x) < 0.01f)
            {
                return;
            }

            bodyRenderer.flipX =
                direction.x < 0f;
        }

        private void SetAnimation(AnimationState animationState)
        {
            if (bodyAnimator == null ||
                bodyAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            int newState = (int)animationState;

            if (bodyAnimator.GetInteger(StateHash) != newState)
            {
                bodyAnimator.SetInteger(StateHash, newState);
            }
        }

        private void OnDied()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            isThrowing = false;

            if (throwRoutine != null)
            {
                StopCoroutine(throwRoutine);
                throwRoutine = null;
            }

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            rb.simulated = false;

            foreach (Collider2D collider in colliders)
            {
                if (collider != null)
                {
                    collider.enabled = false;
                }
            }

            SetAnimation(AnimationState.Death);

            Destroy(gameObject, deathAnimationDuration);
        }

        private void OnDrawGizmosSelected()
        {
            if (data == null)
            {
                return;
            }

            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                transform.position,
                data.retreatDistance
            );

            Gizmos.color = Color.green;

            Gizmos.DrawWireSphere(
                transform.position,
                data.preferredDistance
            );

            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                transform.position,
                data.throwRange
            );

            Gizmos.color = Color.white;

            Gizmos.DrawWireSphere(
                transform.position,
                data.detectionRadius
            );
        }
    }
}
