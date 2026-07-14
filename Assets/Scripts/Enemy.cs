using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] public Plane controller = null;

    [Header("Physics")]
    [Tooltip("Current engine force")] public float thrust = 100f;
    [Tooltip("Pitch, Yaw, Roll")] public Vector3 turnTorque = new Vector3(92f, 25f, 54f);
    [Tooltip("Multiplier for all forces")] public float forceMult = 1000f;

    [Header("Air Combat Model")]
    [SerializeField] private float cruiseThrottle = 0.74f;
    [SerializeField] private float minEngineForce = 52f;
    [SerializeField] private float maxEngineForce = 150f;
    [SerializeField] private float afterburnerEngineForce = 185f;
    [SerializeField] private float liftCoefficient = 0.175f;
    [SerializeField] private float dragCoefficient = 0.018f;
    [SerializeField] private float inducedDragCoefficient = 0.024f;
    [SerializeField] private float controlDragCoefficient = 0.011f;
    [SerializeField] private float lateralDamping = 0.72f;
    [SerializeField] private float verticalDamping = 0.2f;
    [SerializeField] private float stallSpeed = 34f;
    [SerializeField] private float criticalStallAngle = 34f;
    [SerializeField] private float stallLiftRetained = 0.14f;
    [SerializeField] private float stallSinkForce = 20f;
    [SerializeField] private float stallNoseDropTorque = 28f;
    [SerializeField] private float turnAuthorityMinSpeed = 27f;
    [SerializeField] private float compressibilityStartSpeed = 165f;
    [SerializeField] private float maxStructuralSpeed = 225f;
    [SerializeField] private float maxHealth = 110f;
    [SerializeField] private float minimumEngineIntegrity = 0.55f;
    [SerializeField] private float minimumControlIntegrity = 0.5f;

    [Header("AI")]
    [SerializeField] private float desiredTailDistance = 430f;
    [SerializeField] private float breakAwayDistance = 180f;
    [SerializeField] private float verticalOffset = 65f;
    [SerializeField] private float lateralOffset = 135f;
    [SerializeField] private float minAltitude = 90f;
    [SerializeField] private float attackLeadTime = 1.2f;
    [SerializeField] private float defensiveConeAngle = 28f;
    [SerializeField] private float defensiveRange = 850f;
    [SerializeField] private float maneuverChangeInterval = 3.2f;

    [Header("Autopilot")]
    [Tooltip("Sensitivity for autopilot flight.")] public float sensitivity = 5f;
    [Tooltip("Angle at which airplane banks fully into target.")] public float aggressiveTurnAngle = 10f;

    [Header("Input")]
    [SerializeField][Range(-1f, 1f)] private float pitch = 0f;
    [SerializeField][Range(-1f, 1f)] private float yaw = 0f;
    [SerializeField][Range(-1f, 1f)] private float roll = 0f;

    [SerializeField] public bool islock;

    public float Pitch { set { pitch = Mathf.Clamp(value, -1f, 1f); } get { return pitch; } }
    public float Yaw { set { yaw = Mathf.Clamp(value, -1f, 1f); } get { return yaw; } }
    public float Roll { set { roll = Mathf.Clamp(value, -1f, 1f); } get { return roll; } }
    public float CurrentSpeed => rigid == null ? 0f : rigid.velocity.magnitude;
    public float Throttle01 => Mathf.Clamp01(tacticalThrottle);
    public bool IsAfterburner => tacticalThrottle > 0.95f;
    public float AngleOfAttack { get; private set; }
    public Rigidbody Rigidbody => rigid;

    private Rigidbody rigid;
    private Damageable damageable;
    private float sideSign = 1f;
    private float verticalSign = 1f;
    private float tacticalThrottle;
    private float maneuverTimer;
    private float engineIntegrity = 1f;
    private float controlIntegrity = 1f;

    private void Awake()
    {
        rigid = GetComponent<Rigidbody>();
        damageable = GetComponent<Damageable>();
        if (damageable == null)
        {
            damageable = gameObject.AddComponent<Damageable>();
        }

        damageable.Configure(maxHealth, false, 1);
        AfterburnerFlameController.ConfigureAll(gameObject);
    }

    private void OnEnable()
    {
        islock = false;
        sideSign = Random.value > 0.5f ? 1f : -1f;
        verticalSign = Random.value > 0.5f ? 1f : -1f;
        maneuverTimer = Random.Range(0f, maneuverChangeInterval);
        tacticalThrottle = cruiseThrottle;
        AfterburnerFlameController.ConfigureAll(gameObject);

        if (controller == null)
        {
            controller = Plane.Instance;
        }

        if (damageable != null)
        {
            damageable.RepairFull();
        }
    }

    private void OnDisable()
    {
        islock = false;
        if (Plane.Instance != null)
        {
            Plane.Instance.RemoveTargetEnemy(gameObject);
        }
    }

    private void Update()
    {
        if (controller == null)
        {
            controller = Plane.Instance;
        }

        if (controller == null)
        {
            Yaw = 0f;
            Pitch = 0f;
            Roll = 0f;
            return;
        }

        UpdateManeuverTimer();
        Vector3 flyTarget = GetDogfightTarget(controller.transform);
        RunAutopilot(flyTarget, out float autoYaw, out float autoPitch, out float autoRoll);
        Yaw = autoYaw;
        Pitch = autoPitch;
        Roll = autoRoll;
        thrust = Mathf.Lerp(minEngineForce, maxEngineForce, tacticalThrottle);
    }

    private void FixedUpdate()
    {
        if (rigid == null)
        {
            return;
        }

        UpdateFlightMetrics();
        UpdateDamageState();
        ApplyEngineForce();
        ApplyAerodynamics();
        ApplyControlTorque();
    }

    private void UpdateManeuverTimer()
    {
        maneuverTimer += Time.deltaTime;
        if (maneuverTimer < maneuverChangeInterval)
        {
            return;
        }

        maneuverTimer = 0f;
        sideSign = Random.value > 0.5f ? 1f : -1f;
        verticalSign = Random.value > 0.5f ? 1f : -1f;
    }

    private Vector3 GetDogfightTarget(Transform player)
    {
        Vector3 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;
        bool playerThreatening = IsPlayerThreatening(player, distance);
        bool overshooting = distance < breakAwayDistance;
        bool hasGunSolution = distance < 900f && Vector3.Angle(transform.forward, toPlayer) < 20f;

        Vector3 target;
        if (overshooting)
        {
            tacticalThrottle = 1f;
            target = transform.position + transform.forward * 520f + transform.right * sideSign * 330f + Vector3.up * 150f;
        }
        else if (playerThreatening)
        {
            tacticalThrottle = 1f;
            target = transform.position + transform.right * sideSign * 380f + transform.up * verticalSign * 240f + transform.forward * 360f;
        }
        else if (hasGunSolution)
        {
            tacticalThrottle = distance < desiredTailDistance * 0.75f ? 0.55f : 0.86f;
            Vector3 playerVelocity = CombatMath.GetVelocity(player.gameObject);
            target = player.position + playerVelocity * attackLeadTime;
        }
        else
        {
            float speedThrottle = CurrentSpeed < stallSpeed * 1.3f ? 1f : cruiseThrottle;
            tacticalThrottle = distance > desiredTailDistance * 1.6f ? 0.96f : speedThrottle;
            Vector3 weave = player.right * sideSign * lateralOffset + Vector3.up * (verticalOffset + verticalSign * 40f);
            target = player.position - player.forward * desiredTailDistance + weave;
        }

        if (target.y < minAltitude)
        {
            target.y = minAltitude;
        }

        return target;
    }

    private bool IsPlayerThreatening(Transform player, float distance)
    {
        if (distance > defensiveRange)
        {
            return false;
        }

        Vector3 playerToEnemy = transform.position - player.position;
        return Vector3.Angle(player.forward, playerToEnemy) < defensiveConeAngle;
    }

    private void UpdateFlightMetrics()
    {
        if (rigid.velocity.sqrMagnitude > 0.01f)
        {
            AngleOfAttack = Vector3.Angle(transform.forward, rigid.velocity.normalized);
        }
        else
        {
            AngleOfAttack = 0f;
        }
    }

    private void UpdateDamageState()
    {
        float health = damageable == null ? 1f : damageable.NormalizedHealth;
        engineIntegrity = Mathf.Lerp(minimumEngineIntegrity, 1f, Mathf.InverseLerp(0.18f, 0.82f, health));
        controlIntegrity = Mathf.Lerp(minimumControlIntegrity, 1f, Mathf.InverseLerp(0.12f, 0.76f, health));
    }
    private void ApplyEngineForce()
    {
        float altitudePower = Mathf.Lerp(1f, 0.74f, Mathf.Clamp01(transform.position.y / 2400f));
        float engineForce = tacticalThrottle > 0.95f ? afterburnerEngineForce : thrust;
        rigid.AddRelativeForce(Vector3.forward * engineForce * forceMult * altitudePower * engineIntegrity, ForceMode.Force);
    }
    private float GetStallSeverity(float speed)
    {
        float speedSeverity = Mathf.InverseLerp(stallSpeed * 1.08f, stallSpeed * 0.62f, speed);
        float aoaSeverity = Mathf.InverseLerp(criticalStallAngle, criticalStallAngle + 18f, AngleOfAttack);
        return Mathf.Clamp01(Mathf.Max(speedSeverity, aoaSeverity));
    }

    private void ApplyStallForces(float stallSeverity)
    {
        if (stallSeverity <= 0.01f)
        {
            return;
        }

        rigid.AddForce(Vector3.down * stallSinkForce * forceMult * stallSeverity, ForceMode.Force);

        Vector3 noseDropDirection = Vector3.ProjectOnPlane(Vector3.down, transform.right);
        if (noseDropDirection.sqrMagnitude <= 0.01f)
        {
            return;
        }

        Vector3 torqueAxis = Vector3.Cross(transform.forward, noseDropDirection.normalized);
        rigid.AddTorque(torqueAxis * stallNoseDropTorque * forceMult * stallSeverity, ForceMode.Force);
    }

    private void ApplyAerodynamics()
    {
        float speed = CurrentSpeed;
        if (speed <= 0.01f)
        {
            return;
        }

        Vector3 velocityDirection = rigid.velocity.normalized;
        Vector3 localVelocity = transform.InverseTransformDirection(rigid.velocity);
        float forwardEfficiency = Mathf.Clamp(Vector3.Dot(transform.forward, velocityDirection), -0.2f, 1f);
        float aoaEfficiency = Mathf.Clamp01(1f - Mathf.InverseLerp(22f, 44f, AngleOfAttack));
        float stallSeverity = GetStallSeverity(speed);
        float liftRetained = Mathf.Lerp(1f, stallLiftRetained, stallSeverity);
        float lift = speed * speed * liftCoefficient * Mathf.Max(0f, forwardEfficiency) * aoaEfficiency * liftRetained;

        float controlInput = Mathf.Abs(pitch) + Mathf.Abs(yaw) * 0.65f + Mathf.Abs(roll) * 0.35f;
        float inducedDrag = speed * speed * inducedDragCoefficient * Mathf.InverseLerp(8f, 36f, AngleOfAttack);
        float controlDrag = speed * speed * controlDragCoefficient * controlInput;
        float overspeed = Mathf.Max(0f, speed - maxStructuralSpeed);
        float stallDrag = speed * speed * dragCoefficient * Mathf.Lerp(0f, 3f, stallSeverity);
        float drag = speed * speed * dragCoefficient + inducedDrag + controlDrag + stallDrag + overspeed * overspeed * 0.08f;

        rigid.AddForce(transform.up * lift, ForceMode.Force);
        rigid.AddForce(-velocityDirection * drag, ForceMode.Force);
        rigid.AddRelativeForce(Vector3.right * -localVelocity.x * lateralDamping, ForceMode.Force);
        rigid.AddRelativeForce(Vector3.up * -localVelocity.y * verticalDamping, ForceMode.Force);
        ApplyStallForces(stallSeverity);
    }

    private void ApplyControlTorque()
    {
        float speed = CurrentSpeed;
        float lowSpeedAuthority = Mathf.InverseLerp(turnAuthorityMinSpeed, stallSpeed * 2.5f, speed);
        float compressibility = 1f - Mathf.InverseLerp(compressibilityStartSpeed, maxStructuralSpeed * 1.12f, speed) * 0.42f;
        float stallPenalty = Mathf.Lerp(1f, 0.3f, GetStallSeverity(speed));
        float authority = Mathf.Clamp(lowSpeedAuthority, 0.25f, 1.15f) * Mathf.Clamp(compressibility, 0.5f, 1f) * stallPenalty * controlIntegrity;

        rigid.AddRelativeTorque(new Vector3(turnTorque.x * pitch,
                                            turnTorque.y * yaw,
                                            -turnTorque.z * roll) * forceMult * authority,
                                ForceMode.Force);
    }

    private void RunAutopilot(Vector3 flyTarget, out float yaw, out float pitch, out float roll)
    {
        Vector3 directionToTarget = flyTarget - transform.position;
        Vector3 localFlyTarget = transform.InverseTransformPoint(flyTarget).normalized * sensitivity;
        float angleOffTarget = Vector3.Angle(transform.forward, directionToTarget);

        yaw = Mathf.Clamp(localFlyTarget.x, -1f, 1f);
        pitch = -Mathf.Clamp(localFlyTarget.y, -1f, 1f);

        float aggressiveRoll = Mathf.Clamp(localFlyTarget.x, -1f, 1f);
        float wingsLevelRoll = transform.right.y;
        float wingsLevelInfluence = Mathf.InverseLerp(0f, aggressiveTurnAngle, angleOffTarget);
        roll = Mathf.Lerp(wingsLevelRoll, aggressiveRoll, wingsLevelInfluence);
    }

    private void OnCollisionEnter(Collision collision)
    {
        GameObject other = collision.gameObject;
        if (other.CompareTag(GameTags.Enemy))
        {
            float impactDamage = 55f + collision.relativeVelocity.magnitude;
            Damageable otherDamage = other.GetComponentInParent<Damageable>();
            if (otherDamage != null)
            {
                otherDamage.ApplyDamage(impactDamage, gameObject);
            }

            if (damageable != null)
            {
                damageable.ApplyDamage(impactDamage, other);
            }
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag(GameTags.TargetLock) && Plane.Instance != null)
        {
            Plane.Instance.AddTargetEnemy(gameObject);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(GameTags.TargetLock) && Plane.Instance != null)
        {
            Plane.Instance.RemoveTargetEnemy(gameObject);
        }
    }
}

