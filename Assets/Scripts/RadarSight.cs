using UnityEngine;
using UnityEngine.UI;

public class RadarSight : MonoBehaviour
{
    [SerializeField] private float lockSoundInterval = 0.25f;

    private Image image;
    private float soundTimer;
    private MisslePod misslePod;

    private void Awake()
    {
        image = GetComponent<Image>();
    }

    private void Update()
    {
        if (misslePod == null && Plane.Instance != null)
        {
            misslePod = Plane.Instance.GetComponentInChildren<MisslePod>();
        }

        float lockProgress = misslePod != null ? misslePod.LockProgress : 0f;
        bool hasTarget = Plane.Instance != null && Plane.Instance.TargetLocked != null;
        bool hasLock = hasTarget && lockProgress >= 1f;

        SetColor(hasTarget, lockProgress);

        if (!hasLock)
        {
            soundTimer = 0f;
            return;
        }

        soundTimer += Time.deltaTime;
        if (soundTimer >= lockSoundInterval)
        {
            PlayLockSound();
            soundTimer = 0f;
        }
    }

    private void SetColor(bool hasTarget, float lockProgress)
    {
        if (image == null)
        {
            return;
        }

        if (!hasTarget)
        {
            image.color = new Color(0f, 0f, 0f, 0.35f);
            return;
        }

        Color locking = new Color(1f, 0.75f, 0.1f, 0.75f);
        Color locked = new Color(1f, 0.05f, 0.02f, 1f);
        image.color = Color.Lerp(locking, locked, lockProgress);
    }

    private void PlayLockSound()
    {
        AudioManager audioManager = AudioManager.Instance;
        if (audioManager != null)
        {
            audioManager.PlaySFX(SoundNames.TargetLocking, audioManager.SFXVolume);
        }
    }
}
