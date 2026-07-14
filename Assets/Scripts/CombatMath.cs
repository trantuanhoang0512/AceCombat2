using UnityEngine;

public static class CombatMath
{
    public static Vector3 GetVelocity(GameObject obj)
    {
        if (obj == null)
        {
            return Vector3.zero;
        }

        Rigidbody rigidbody = obj.GetComponentInParent<Rigidbody>();
        return rigidbody == null ? Vector3.zero : rigidbody.velocity;
    }

    public static bool TryGetInterceptDirection(Vector3 shooterPosition, Vector3 shooterVelocity, Vector3 targetPosition, Vector3 targetVelocity, float projectileSpeed, out Vector3 direction, out float interceptTime)
    {
        direction = (targetPosition - shooterPosition).normalized;
        interceptTime = 0f;

        if (projectileSpeed <= 0.01f)
        {
            return false;
        }

        Vector3 relativePosition = targetPosition - shooterPosition;
        if (relativePosition.sqrMagnitude <= 0.01f)
        {
            direction = Vector3.forward;
            return false;
        }

        Vector3 relativeVelocity = targetVelocity - shooterVelocity;
        float a = Vector3.Dot(relativeVelocity, relativeVelocity) - projectileSpeed * projectileSpeed;
        float b = 2f * Vector3.Dot(relativePosition, relativeVelocity);
        float c = Vector3.Dot(relativePosition, relativePosition);

        float t = 0f;
        if (Mathf.Abs(a) < 0.001f)
        {
            if (Mathf.Abs(b) < 0.001f)
            {
                return false;
            }

            t = -c / b;
        }
        else
        {
            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f)
            {
                return false;
            }

            float sqrt = Mathf.Sqrt(discriminant);
            float t1 = (-b - sqrt) / (2f * a);
            float t2 = (-b + sqrt) / (2f * a);
            t = SmallestPositive(t1, t2);
        }

        if (t <= 0.02f || float.IsNaN(t) || float.IsInfinity(t))
        {
            return false;
        }

        interceptTime = Mathf.Min(t, 8f);
        Vector3 futureTarget = targetPosition + targetVelocity * interceptTime;
        Vector3 futureShooter = shooterPosition + shooterVelocity * interceptTime;
        Vector3 aim = futureTarget - futureShooter;
        if (aim.sqrMagnitude <= 0.01f)
        {
            return false;
        }

        direction = aim.normalized;
        return true;
    }

    public static float ClosingSpeed(Vector3 relativePosition, Vector3 relativeVelocity)
    {
        if (relativePosition.sqrMagnitude <= 0.01f)
        {
            return 0f;
        }

        return -Vector3.Dot(relativeVelocity, relativePosition.normalized);
    }

    public static float LockQuality(Vector3 forward, Vector3 toTarget, float maxRange, float maxAngle)
    {
        if (toTarget.sqrMagnitude <= 0.01f || maxRange <= 0f || maxAngle <= 0f)
        {
            return 0f;
        }

        float range = toTarget.magnitude;
        float angle = Vector3.Angle(forward, toTarget);
        if (range > maxRange || angle > maxAngle)
        {
            return 0f;
        }

        float angleScore = 1f - Mathf.Clamp01(angle / maxAngle);
        float rangeScore = 1f - Mathf.Clamp01(range / maxRange);
        return Mathf.Clamp01(0.25f + angleScore * 0.55f + rangeScore * 0.2f);
    }

    private static float SmallestPositive(float a, float b)
    {
        bool aPositive = a > 0f;
        bool bPositive = b > 0f;

        if (aPositive && bPositive)
        {
            return Mathf.Min(a, b);
        }

        if (aPositive)
        {
            return a;
        }

        return bPositive ? b : -1f;
    }
}