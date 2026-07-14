using UnityEngine;

public class EnemyMisslePod : MonoBehaviour
{
    [SerializeField] private float time;
    [SerializeField] private float timeBtw;
    [SerializeField] private GameObject missle;
    [SerializeField] private GameObject plane;

    [Header("Lock")]
    [SerializeField] private float lockTime = 1.45f;
    [SerializeField] private float lockRange = 2800f;
    [SerializeField] private float lockAngle = 20f;
    [SerializeField] private float lockDecayRate = 1.5f;

    private Enemy enemy;
    private float lockTimer;

    private void Awake()
    {
        enemy = GetComponentInParent<Enemy>();
    }

    private void Start()
    {
        time = timeBtw;
    }

    private void Update()
    {
        time += Time.deltaTime;
        Plane targetPlane = Plane.Instance;
        if (enemy == null || targetPlane == null || !enemy.islock)
        {
            lockTimer = Mathf.Max(0f, lockTimer - lockDecayRate * Time.deltaTime);
            return;
        }

        float quality = GetLockQuality(targetPlane.transform);
        if (quality <= 0f)
        {
            lockTimer = Mathf.Max(0f, lockTimer - lockDecayRate * Time.deltaTime);
            return;
        }

        lockTimer += Time.deltaTime * Mathf.Lerp(0.55f, 1.25f, quality);
        if (lockTimer >= lockTime && time >= timeBtw)
        {
            FireController(targetPlane);
        }
    }

    private float GetLockQuality(Transform target)
    {
        Transform orientation = plane != null ? plane.transform : transform.root;
        Vector3 toTarget = target.position - transform.position;
        return CombatMath.LockQuality(orientation.forward, toTarget, lockRange, lockAngle);
    }

    private void FireController(Plane targetPlane)
    {
        ObjectPooling pool = ObjectPooling.Instance;
        if (pool == null || missle == null || targetPlane == null)
        {
            return;
        }

        GameObject obj = pool.GetObject(missle);
        if (obj == null)
        {
            return;
        }

        Transform orientation = plane != null ? plane.transform : transform.root;
        Vector3 ownerVelocity = orientation != null && orientation.TryGetComponent(out Rigidbody ownerRigidbody) ? ownerRigidbody.velocity : Vector3.zero;
        Vector3 targetVelocity = targetPlane.Rigidbody == null ? Vector3.zero : targetPlane.Rigidbody.velocity;
        Vector3 launchDirection = orientation != null ? orientation.forward : transform.forward;
        if (CombatMath.TryGetInterceptDirection(transform.position, ownerVelocity, targetPlane.transform.position, targetVelocity, 190f, out Vector3 leadDirection, out _))
        {
            launchDirection = Vector3.Slerp(launchDirection, leadDirection, 0.35f).normalized;
        }

        RigidbodyUtility.Reset(obj);
        obj.transform.position = transform.position;
        obj.transform.up = launchDirection;

        EnemyMissleController missileController = obj.GetComponent<EnemyMissleController>();
        if (missileController != null)
        {
            missileController.SetTarget(targetPlane.gameObject);
        }

        obj.SetActive(true);
        lockTimer = 0f;
        time = 0f;
    }
}