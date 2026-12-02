using UnityEngine;

namespace Game.Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class SkeletonGunnerAnimation : MonoBehaviour
    {
        public enum AnimationState
        {
            Idle = 0,
            Run = 1,
            Shoot = 2
        }

        [Header("References")]
        [SerializeField] private Animator bodyAnimator;
        [SerializeField] private EnemyWeapon weapon;

        [Header("Settings")]
        [SerializeField, Min(0.01f)]
        private float shotAnimationDuration = 0.33f;

        [SerializeField, Min(0f)]
        private float movementThreshold = 0.05f;

        private static readonly int StateHash =
            Animator.StringToHash("State");

        private Rigidbody2D rigidBody;

        private float lastShotTime =
            float.NegativeInfinity;

        public AnimationState CurrentState
        {
            get;
            private set;
        }

        private void Awake()
        {
            rigidBody = GetComponent<Rigidbody2D>();

            if (bodyAnimator == null)
            {
                bodyAnimator =
                    GetComponentInChildren<Animator>();
            }

            if (weapon == null)
            {
                weapon =
                    GetComponentInChildren<EnemyWeapon>();
            }
        }

        private void OnEnable()
        {
            lastShotTime = float.NegativeInfinity;

            if (weapon != null)
            {
                weapon.ShotFired += OnShotFired;
            }
        }

        private void OnDisable()
        {
            if (weapon != null)
            {
                weapon.ShotFired -= OnShotFired;
            }
        }

        private void OnShotFired()
        {
            lastShotTime = Time.time;
        }

        private void LateUpdate()
        {
            if (bodyAnimator == null ||
                !rigidBody.simulated)
            {
                return;
            }

            bool isMoving =
                rigidBody.linearVelocity.sqrMagnitude >
                movementThreshold * movementThreshold;

            bool isShooting =
                Time.time - lastShotTime <
                shotAnimationDuration;

            if (isMoving)
            {
                CurrentState = AnimationState.Run;
            }
            else if (isShooting)
            {
                CurrentState = AnimationState.Shoot;
            }
            else
            {
                CurrentState = AnimationState.Idle;
            }

            bodyAnimator.SetInteger(
                StateHash,
                (int)CurrentState
            );
        }
    }
}