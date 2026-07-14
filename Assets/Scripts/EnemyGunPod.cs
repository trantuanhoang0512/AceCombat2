using UnityEngine;

public class EnemyGunPod : MonoBehaviour
{
    [SerializeField] private float time;
    [SerializeField] private float timeBtw;
    [SerializeField] private GameObject target;
    [SerializeField] private GameObject enemyBullet;
    [SerializeField] private float fireAngle = 10f;
    [SerializeField] private float fireRange = 950f;
    [SerializeField] private float projectileSpeed = 300f;
    [SerializeField] private float spreadAngle = 1.2f;
    [SerializeField] private float burstPause = 0.9f;
    [SerializeField] private int burstSize = 14;

    private int burstShotsRemaining;
    private float burstTimer;
    private Vector3 lastFireDirection;

    private void Start()
    {
        RefreshTarget();
        time = timeBtw;
        burstShotsRemaining = burstSize;
        lastFireDirection = transform.forward;
    }

    private void Update()
    {
        if (target == null || !target.activeSelf)
        {
            RefreshTarget();
        }

        if (target == null)
        {
            return;
        }

        if (!CanFireAtTarget())
        {
            RecoverBurst();
            return;
        }

        if (burstShotsRemaining <= 0)
        {
            burstTimer += Time.deltaTime;
            if (burstTimer >= burstPause)
            {
                burstShotsRemaining = burstSize;
                burstTimer = 0f;
            }
            return;
        }

        time += Time.deltaTime;
        if (time >= timeBtw)
        {
            FireController();
        }
    }

    private bool CanFireAtTarget()
    {
        Vector3 toTarget = target.transform.position - transform.position;
        if (toTarget.sqrMagnitude > fireRange * fireRange)
        {
            return false;
        }

        Vector3 inheritedVelocity = GetOwnerVelocity();
        Vector3 targetVelocity = CombatMath.GetVelocity(target);
        if (!CombatMath.TryGetInterceptDirection(transform.position, inheritedVelocity, target.transform.position, targetVelocity, projectileSpeed, out lastFireDirection, out _))
        {
            lastFireDirection = toTarget.normalized;
        }

        float angle = Vector3.Angle(lastFireDirection, transform.forward);
        return angle <= fireAngle;
    }

    private void FireController()
    {
        ObjectPooling pool = ObjectPooling.Instance;
        if (pool == null || enemyBullet == null)
        {
            return;
        }

        GameObject obj = pool.GetObject(enemyBullet);
        if (obj == null)
        {
            return;
        }

        Vector3 fireDirection = GetSpreadDirection(lastFireDirection);
        Vector3 inheritedVelocity = GetOwnerVelocity();

        RigidbodyUtility.Reset(obj);
        obj.transform.position = transform.position;
        obj.transform.forward = fireDirection;
        obj.SetActive(true);

        BulletEnemyController bulletController = obj.GetComponent<BulletEnemyController>();
        if (bulletController != null)
        {
            bulletController.Launch(fireDirection, inheritedVelocity);
        }

        burstShotsRemaining--;
        time = 0f;
    }

    private Vector3 GetOwnerVelocity()
    {
        Rigidbody owner = GetComponentInParent<Rigidbody>();
        return owner == null ? Vector3.zero : owner.velocity;
    }

    private Vector3 GetSpreadDirection(Vector3 forward)
    {
        if (spreadAngle <= 0f)
        {
            return forward.normalized;
        }

        Quaternion spread = Quaternion.Euler(Random.Range(-spreadAngle, spreadAngle),
                                             Random.Range(-spreadAngle, spreadAngle),
                                             0f);
        return (spread * forward).normalized;
    }

    private void RecoverBurst()
    {
        if (burstShotsRemaining < burstSize)
        {
            burstTimer += Time.deltaTime;
            if (burstTimer >= burstPause)
            {
                burstShotsRemaining = burstSize;
                burstTimer = 0f;
            }
        }
    }

    private void RefreshTarget()
    {
        target = Plane.Instance != null ? Plane.Instance.gameObject : null;
    }
}