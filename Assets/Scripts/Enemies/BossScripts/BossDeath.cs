using System.Collections;
using Game.Combat;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class BossDeath : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameEndController gameEndController;

    private Health health;
    private bool deathHandled;

    private void Awake() => health = GetComponent<Health>();
    private void OnEnable() => health.Died += HandleDeath;
    private void OnDisable() => health.Died -= HandleDeath;

    private void HandleDeath()
    {
        if (deathHandled) return;
        deathHandled = true;
        StartCoroutine(FinishDeath());
    }

    private IEnumerator FinishDeath()
    {
        BossController controller = GetComponent<BossController>();
        if (controller != null) controller.enabled = false;
        foreach (Collider2D hitbox in GetComponentsInChildren<Collider2D>())
            hitbox.enabled = false;

        BossSpriteAnimation animation = GetComponent<BossSpriteAnimation>();
        if (animation != null && animation.isActiveAndEnabled)
        {
            float duration = animation.PlayDeath();
            if (duration > 0f) yield return new WaitForSeconds(duration);
        }

        gameObject.SetActive(false);
        if (gameEndController != null) gameEndController.ShowVictory();
        else Debug.LogWarning("BossDeath: Game End Controller is not assigned.", this);
        Destroy(gameObject);
    }
}
