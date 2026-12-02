using Game.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Health))]
public class PlayerDeath : MonoBehaviour
{
    [Header("Respawn Settings")]
    [SerializeField]
    private string respawnSceneName = "Lvl_0";

    private Health health;
    private bool isDead;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        health.Died += OnDied;
    }

    private void OnDisable()
    {
        health.Died -= OnDied;
    }

    private void OnDied()
    {
        if (isDead)
            return;

        isDead = true;

        Time.timeScale = 1f;

        SceneManager.LoadScene(respawnSceneName);
    }
}
