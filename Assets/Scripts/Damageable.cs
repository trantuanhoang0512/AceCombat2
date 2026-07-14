using UnityEngine;

public class Damageable : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth = 100f;
    [SerializeField] private bool resetOnEnable = true;
    [SerializeField] private bool destroyOnDeath;
    [SerializeField] private int scoreValue = 1;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public float NormalizedHealth => maxHealth <= 0f ? 0f : Mathf.Clamp01(currentHealth / maxHealth);
    public bool IsDead => currentHealth <= 0f;

    private void OnEnable()
    {
        if (resetOnEnable)
        {
            currentHealth = maxHealth;
        }
    }

    public void Configure(float health, bool destroyWhenDead, int scoreOnDeath)
    {
        maxHealth = Mathf.Max(1f, health);
        destroyOnDeath = destroyWhenDead;
        scoreValue = Mathf.Max(0, scoreOnDeath);

        currentHealth = maxHealth;
    }

    public void ApplyDamage(float amount, GameObject instigator = null)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth <= 0f)
        {
            Die(instigator);
        }
    }

    public void RepairFull()
    {
        currentHealth = maxHealth;
    }

    private void Die(GameObject instigator)
    {
        AwardScore(instigator);

        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void AwardScore(GameObject instigator)
    {
        if (!CompareTag(GameTags.Enemy) || scoreValue <= 0)
        {
            return;
        }

        bool killedByPlayer = instigator != null &&
            (instigator.CompareTag(GameTags.Bullet) || instigator.CompareTag(GameTags.MisslePlan) || instigator.CompareTag(GameTags.Player));

        if (!killedByPlayer || Plane.Instance == null)
        {
            return;
        }

        Plane.Instance.score += scoreValue;

        AudioManager audioManager = AudioManager.Instance;
        if (audioManager != null)
        {
            audioManager.PlaySFX(SoundNames.Kill, audioManager.SFXVolume);
        }
    }
}

