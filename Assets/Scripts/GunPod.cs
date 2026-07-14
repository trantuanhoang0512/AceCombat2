using UnityEngine;

public class GunPod : MonoBehaviour
{
    [SerializeField] private float time;
    [SerializeField] private float timeBtw;
    [SerializeField] private GameObject bullet;
    [SerializeField] private GameObject plane;

    [Header("Ammo")]
    [SerializeField] private int magazineSize = 140;
    [SerializeField] private int reserveAmmo = 560;
    [SerializeField] private float reloadTime = 2.4f;
    [SerializeField] private float spreadAngle = 0.8f;

    [Header("Ballistics")]
    [SerializeField] private float projectileSpeed = 330f;
    [SerializeField] private float leadAssistAngle = 30f;
    [SerializeField] private float leadAssistRange = 1350f;

    private int currentAmmo;
    private float reloadTimer;
    private bool reloading;

    public int CurrentAmmo => currentAmmo;
    public int ReserveAmmo => reserveAmmo;
    public bool IsReloading => reloading;
    public float ReloadProgress => reloadTime <= 0f ? 1f : Mathf.Clamp01(reloadTimer / reloadTime);

    private void Start()
    {
        time = timeBtw;
        currentAmmo = magazineSize;
    }

    private void Update()
    {
        if (reloading)
        {
            UpdateReload();
            return;
        }

        time += Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.R))
        {
            StartReload();
        }

        if ((Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space)) && time >= timeBtw)
        {
            FireController();
        }
    }

    private void FireController()
    {
        if (currentAmmo <= 0)
        {
            StartReload();
            return;
        }

        ObjectPooling pool = ObjectPooling.Instance;
        if (pool == null || bullet == null)
        {
            return;
        }

        Transform planeTransform = plane != null ? plane.transform : transform.root;
        Rigidbody ownerRigidbody = planeTransform != null ? planeTransform.GetComponent<Rigidbody>() : GetComponentInParent<Rigidbody>();
        Vector3 inheritedVelocity = ownerRigidbody == null ? Vector3.zero : ownerRigidbody.velocity;
        Vector3 fireDirection = GetFireDirection(planeTransform, inheritedVelocity);

        GameObject obj = pool.GetObject(bullet);
        if (obj == null)
        {
            return;
        }

        RigidbodyUtility.Reset(obj);
        obj.transform.position = transform.position;
        obj.transform.rotation = Quaternion.LookRotation(fireDirection, planeTransform != null ? planeTransform.up : transform.up);
        obj.SetActive(true);

        BulletController bulletController = obj.GetComponent<BulletController>();
        if (bulletController != null)
        {
            bulletController.Launch(fireDirection, inheritedVelocity);
        }
        else
        {
            obj.transform.forward = fireDirection;
        }

        AudioManager audioManager = AudioManager.Instance;
        if (audioManager != null)
        {
            audioManager.PlaySFX(SoundNames.Shoot, audioManager.SFXVolume);
        }

        currentAmmo--;
        time = 0f;

        if (currentAmmo <= 0)
        {
            StartReload();
        }
    }

    private Vector3 GetFireDirection(Transform planeTransform, Vector3 inheritedVelocity)
    {
        Vector3 baseForward = planeTransform != null ? planeTransform.forward : transform.forward;
        Vector3 direction = baseForward;

        GameObject target = Plane.Instance != null ? Plane.Instance.TargetLocked : null;
        if (target != null && target.activeSelf)
        {
            Vector3 toTarget = target.transform.position - transform.position;
            if (toTarget.sqrMagnitude <= leadAssistRange * leadAssistRange && Vector3.Angle(baseForward, toTarget) <= leadAssistAngle)
            {
                Vector3 targetVelocity = CombatMath.GetVelocity(target);
                if (CombatMath.TryGetInterceptDirection(transform.position, inheritedVelocity, target.transform.position, targetVelocity, projectileSpeed, out Vector3 leadDirection, out _))
                {
                    direction = leadDirection;
                }
                else
                {
                    direction = toTarget.normalized;
                }
            }
        }

        return GetSpreadDirection(direction);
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

    private void StartReload()
    {
        if (reloading || currentAmmo >= magazineSize || reserveAmmo <= 0)
        {
            return;
        }

        reloading = true;
        reloadTimer = 0f;
    }

    private void UpdateReload()
    {
        reloadTimer += Time.deltaTime;
        if (reloadTimer < reloadTime)
        {
            return;
        }

        int needed = magazineSize - currentAmmo;
        int loaded = Mathf.Min(needed, reserveAmmo);
        currentAmmo += loaded;
        reserveAmmo -= loaded;
        reloading = false;
        reloadTimer = 0f;
    }
}