using UnityEngine;

public class MissleController : MonoBehaviour
{
    [SerializeField] public GameObject target;
    [SerializeField] private float speed = 310f;
    [SerializeField] private float rotateSpeed = 92f;
    [SerializeField] private float launchSpeed = 80f;
    [SerializeField] private float acceleration = 170f;
    [SerializeField] private float maxTurnRate = 122f;
    [SerializeField] private float minTurnRate = 62f;
    [SerializeField] private float damage = 88f;
    [SerializeField] private float proximityRadius = 10f;
    [SerializeField] private float blastRadius = 18f;
    [SerializeField] private float armingTime = 0.25f;
    [SerializeField] private float lostTargetMemory = 1.2f;

    [SerializeField] private float timeLasting = 15f;
    [SerializeField] private float timeCount;

    private float currentSpeed;
    private float lostTargetTimer;

    public float CurrentSpeed => currentSpeed;

    public void SetTarget(GameObject newTarget)
    {
        target = newTarget;
        timeCount = 0f;
        lostTargetTimer = 0f;
    }

    private void OnEnable()
    {
        timeCount = 0f;
        lostTargetTimer = 0f;
        currentSpeed = Mathf.Max(launchSpeed, speed * 0.35f);
        if (target == null && Plane.Instance != null)
        {
            target = Plane.Instance.TargetLocked;
        }
    }

    private void OnDisable()
    {
        target = null;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        timeCount += dt;
        if (timeCount > timeLasting)
        {
            gameObject.SetActive(false);
            return;
        }

        currentSpeed = Mathf.MoveTowards(currentSpeed, speed, acceleration * dt);
        Vector3 desiredDirection = GetDesiredDirection(dt);
        float normalizedSpeed = speed <= 0f ? 0f : Mathf.Clamp01(currentSpeed / speed);
        float turnRate = Mathf.Lerp(maxTurnRate, minTurnRate, normalizedSpeed) + rotateSpeed * 0.15f;
        transform.up = Vector3.RotateTowards(transform.up, desiredDirection, turnRate * Mathf.Deg2Rad * dt, 0f);
        transform.position += transform.up * currentSpeed * dt;

        TryProximityFuse();
    }

    private Vector3 GetDesiredDirection(float dt)
    {
        if (target == null || !target.activeSelf)
        {
            lostTargetTimer += dt;
            if (lostTargetTimer > lostTargetMemory)
            {
                target = null;
            }
            return transform.up;
        }

        lostTargetTimer = 0f;
        Vector3 targetVelocity = CombatMath.GetVelocity(target);
        float leadSpeed = Mathf.Max(currentSpeed, speed * 0.75f);
        if (CombatMath.TryGetInterceptDirection(transform.position, Vector3.zero, target.transform.position, targetVelocity, leadSpeed, out Vector3 leadDirection, out _))
        {
            return leadDirection;
        }

        Vector3 toTarget = target.transform.position - transform.position;
        return toTarget.sqrMagnitude <= 0.01f ? transform.up : toTarget.normalized;
    }

    private void TryProximityFuse()
    {
        if (timeCount < armingTime || target == null || !target.activeSelf)
        {
            return;
        }

        Vector3 toTarget = target.transform.position - transform.position;
        if (toTarget.sqrMagnitude <= proximityRadius * proximityRadius)
        {
            Detonate(target);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (timeCount < armingTime)
        {
            return;
        }

        Detonate(collision.gameObject);
    }

    private void Detonate(GameObject hitObject)
    {
        ApplyBlastDamage(hitObject);
        gameObject.SetActive(false);
    }

    private void ApplyBlastDamage(GameObject directHit)
    {
        bool damagedDirect = false;
        Damageable directDamageable = directHit != null ? directHit.GetComponentInParent<Damageable>() : null;
        if (directDamageable != null)
        {
            directDamageable.ApplyDamage(damage, gameObject);
            ReportPlayerDamageFeedback(damage, directDamageable);
            damagedDirect = true;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, blastRadius);
        foreach (Collider hit in hits)
        {
            Damageable damageable = hit.GetComponentInParent<Damageable>();
            if (damageable == null || (damagedDirect && damageable == directDamageable))
            {
                continue;
            }

            float distance = Vector3.Distance(transform.position, damageable.transform.position);
            float multiplier = Mathf.Lerp(0.35f, 0.85f, 1f - Mathf.Clamp01(distance / blastRadius));
            float appliedDamage = damage * multiplier;
            damageable.ApplyDamage(appliedDamage, gameObject);
            ReportPlayerDamageFeedback(appliedDamage, damageable);
        }
    }

    private void ReportPlayerDamageFeedback(float appliedDamage, Damageable damageable)
    {
        if (damageable != null && damageable.CompareTag(GameTags.Enemy))
        {
            CombatFeedback.ReportHit(appliedDamage, damageable);
        }
    }
}