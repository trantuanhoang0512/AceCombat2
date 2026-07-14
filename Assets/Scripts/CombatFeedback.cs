using UnityEngine;

public static class CombatFeedback
{
    private static string message;
    private static Color color = Color.white;
    private static float expiresAt;
    private static int hitStreak;
    private static float lastHitAt;

    public static bool HasMessage => Time.time < expiresAt && !string.IsNullOrEmpty(message);
    public static string Message => HasMessage ? message : string.Empty;
    public static Color Color => color;

    public static void ReportHit(float damage, Damageable target)
    {
        if (target == null)
        {
            return;
        }

        if (Time.time - lastHitAt > 1.2f)
        {
            hitStreak = 0;
        }

        hitStreak++;
        lastHitAt = Time.time;

        if (target.IsDead)
        {
            Report("TARGET DESTROYED", new Color(1f, 0.78f, 0.18f, 1f), 1.45f);
            return;
        }

        if (target.NormalizedHealth <= 0.35f || damage >= target.MaxHealth * 0.24f)
        {
            Report("CRITICAL HIT", new Color(1f, 0.26f, 0.12f, 1f), 1.1f);
            return;
        }

        string suffix = hitStreak > 1 ? " x" + hitStreak : string.Empty;
        Report("HIT" + suffix, new Color(0.18f, 0.78f, 0.82f, 1f), 0.75f);
    }

    public static void ReportSystem(string value, Color valueColor, float duration = 0.85f)
    {
        Report(value, valueColor, duration);
    }

    private static void Report(string value, Color valueColor, float duration)
    {
        message = value;
        color = valueColor;
        expiresAt = Time.time + duration;
    }
}