using UnityEngine;

public class MisslePod : MonoBehaviour
{
    [SerializeField] private float time;
    [SerializeField] private float timeBtw;
    [SerializeField] private GameObject missle;
    [SerializeField] private GameObject plane;

    [Header("Lock")]
    [SerializeField] private float lockTime = 1.55f;
    [SerializeField] private float lockAngle = 20f;
    [SerializeField] private float lockRange = 3400f;
    [SerializeField] private float lockDecayRate = 1.8f;

    [Header("Ammo")]
    [SerializeField] private int maxAmmo = 4;
    [SerializeField] private float reloadTime = 4.2f;

    private int currentAmmo;
    private float lockTimer;
    private float reloadTimer;
    private bool reloading;
    private GameObject lockedCandidate;
    private float lockQuality;
    private float currentRange;
    private float currentAspectAngle;

    public int CurrentAmmo => currentAmmo;
    public bool IsReloading => reloading;
    public float ReloadProgress => reloadTime <= 0f ? 1f : Mathf.Clamp01(reloadTimer / reloadTime);
    public float LockProgress => lockTime <= 0f ? 1f : Mathf.Clamp01(lockTimer / lockTime);
    public bool HasLock => lockedCandidate != null && LockProgress >= 1f;
    public GameObject LockedCandidate => lockedCandidate;
    public float LockQuality => lockQuality;
    public float CurrentRange => currentRange;
    public float CurrentAspectAngle => currentAspectAngle;

    private void Start()
    {
        time = timeBtw;
        currentAmmo = maxAmmo;
    }

    private void Update()
    {
        time += Time.deltaTime;
        UpdateLock();
        UpdateReload();

        if (Input.GetKey(KeyCode.X) && time >= timeBtw && !reloading)
        {
            FireController();
        }
    }

    private void UpdateLock()
    {
        GameObject target = Plane.Instance != null ? Plane.Instance.TargetLocked : null;
        if (target == null || !target.activeSelf)
        {
            ClearLockState();
            return;
        }

        Transform planeTransform = plane != null ? plane.transform : transform.root;
        Vector3 toTarget = target.transform.position - planeTransform.position;
        currentRange = toTarget.magnitude;
        currentAspectAngle = Vector3.Angle(planeTransform.forward, toTarget);
        float quality = CombatMath.LockQuality(planeTransform.forward, toTarget, lockRange, lockAngle);

        if (quality <= 0f)
        {
            lockTimer = Mathf.Max(0f, lockTimer - lockDecayRate * Time.deltaTime);
            lockQuality = 0f;
            if (lockTimer <= 0f)
            {
                lockedCandidate = null;
            }
            return;
        }

        if (lockedCandidate != target)
        {
            lockedCandidate = target;
            lockTimer = 0f;
        }

        lockQuality = quality;
        lockTimer += Time.deltaTime * Mathf.Lerp(0.55f, 1.45f, quality);
    }

    private void ClearLockState()
    {
        lockedCandidate = null;
        lockTimer = 0f;
        lockQuality = 0f;
        currentRange = 0f;
        currentAspectAngle = 0f;
    }

    private void FireController()
    {
        if (!HasLock || currentAmmo <= 0)
        {
            return;
        }

        ObjectPooling pool = ObjectPooling.Instance;
        if (pool == null || missle == null)
        {
            return;
        }

        Transform planeTransform = plane != null ? plane.transform : transform.root;
        GameObject obj = pool.GetObject(missle);
        if (obj == null)
        {
            return;
        }

        Vector3 inheritedVelocity = planeTransform != null && planeTransform.TryGetComponent(out Rigidbody ownerRigidbody) ? ownerRigidbody.velocity : Vector3.zero;
        Vector3 launchDirection = GetLaunchDirection(planeTransform, inheritedVelocity);

        RigidbodyUtility.Reset(obj);
        obj.transform.position = transform.position;
        obj.transform.rotation = Quaternion.LookRotation(planeTransform != null ? planeTransform.forward : transform.forward, launchDirection);
        obj.transform.up = launchDirection;

        MissleController missileController = obj.GetComponent<MissleController>();
        if (missileController != null)
        {
            missileController.SetTarget(lockedCandidate);
        }

        obj.SetActive(true);

        AudioManager audioManager = AudioManager.Instance;
        if (audioManager != null)
        {
            audioManager.PlaySFX(SoundNames.LaunchMissle, audioManager.SFXVolume);
        }

        currentAmmo--;
        time = 0f;
        lockTimer = 0f;

        if (currentAmmo <= 0)
        {
            StartReload();
        }
    }

    private Vector3 GetLaunchDirection(Transform planeTransform, Vector3 inheritedVelocity)
    {
        Vector3 forward = planeTransform != null ? planeTransform.forward : transform.forward;
        if (lockedCandidate == null)
        {
            return forward;
        }

        Vector3 targetVelocity = CombatMath.GetVelocity(lockedCandidate);
        if (CombatMath.TryGetInterceptDirection(transform.position, inheritedVelocity, lockedCandidate.transform.position, targetVelocity, 210f, out Vector3 leadDirection, out _))
        {
            return Vector3.Slerp(forward, leadDirection, 0.45f).normalized;
        }

        return forward;
    }

    private void StartReload()
    {
        if (reloading || currentAmmo >= maxAmmo)
        {
            return;
        }

        reloading = true;
        reloadTimer = 0f;
    }

    private void UpdateReload()
    {
        if (!reloading)
        {
            return;
        }

        reloadTimer += Time.deltaTime;
        if (reloadTimer < reloadTime)
        {
            return;
        }

        currentAmmo = maxAmmo;
        reloading = false;
        reloadTimer = 0f;
    }
}