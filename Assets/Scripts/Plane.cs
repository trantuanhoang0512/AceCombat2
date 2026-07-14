using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody))]
public class Plane : Singleton<Plane>
{
    private const float InputOverrideThreshold = 0.25f;
    private const float KeyboardYawLimit = 1f;
    private const float KeyboardYawStep = 0.07f;

    [Header("Components")]
    [SerializeField] private MouseFlightController controller = null;

    [Header("Physics")]
    [Tooltip("Current engine force displayed by HUD")] public float thrust = 100f;
    [Tooltip("Pitch, Yaw, Roll")] public Vector3 turnTorque = new Vector3(96f, 26f, 58f);
    [Tooltip("Multiplier for all forces")] public float forceMult = 1000f;

    [Header("Air Combat Model")]
    [SerializeField] private float minEngineForce = 42f;
    [SerializeField] private float maxEngineForce = 155f;
    [SerializeField] private float afterburnerEngineForce = 205f;
    [SerializeField][Range(0f, 1f)] private float throttle = 0.68f;
    [SerializeField] private float throttleChangeRate = 0.38f;
    [SerializeField] private float liftCoefficient = 0.19f;
    [SerializeField] private float dragCoefficient = 0.016f;
    [SerializeField] private float inducedDragCoefficient = 0.025f;
    [SerializeField] private float controlDragCoefficient = 0.013f;
    [SerializeField] private float lateralDamping = 0.75f;
    [SerializeField] private float verticalDamping = 0.22f;
    [SerializeField] private float stallSpeed = 38f;
    [SerializeField] private float criticalStallAngle = 32f;
    [SerializeField] private float stallLiftRetained = 0.12f;
    [SerializeField] private float stallSinkForce = 24f;
    [SerializeField] private float stallNoseDropTorque = 34f;
    [SerializeField] private float turnAuthorityMinSpeed = 30f;
    [SerializeField] private float compressibilityStartSpeed = 175f;
    [SerializeField] private float maxStructuralSpeed = 245f;
    [SerializeField] private float airbrakeDragMultiplier = 2.4f;
    [SerializeField] private float maxSafeG = 8.5f;
    [SerializeField] private float overGDamagePerSecond = 5f;
    [SerializeField] private float overspeedDamagePerSecond = 8f;
    [SerializeField] private float collisionDamage = 80f;
    [SerializeField] private float maxHealth = 160f;
    [SerializeField] private float minimumEngineIntegrity = 0.52f;
    [SerializeField] private float minimumControlIntegrity = 0.48f;

    [Header("Sensors")]
    [SerializeField] private float targetDetectionRange = 3800f;
    [SerializeField] private float targetDetectionRadius = 180f;
    [SerializeField] private float targetDetectionAngle = 72f;
    [SerializeField] private float targetScanInterval = 0.18f;

    [Header("Autopilot")]
    [Tooltip("Sensitivity for autopilot flight.")] public float sensitivity = 5f;
    [Tooltip("Angle at which airplane banks fully into target.")] public float aggressiveTurnAngle = 10f;

    [Header("Control Feel")]
    [SerializeField] private float controlSmoothing = 7.5f;
    [SerializeField] private Vector3 angularDamping = new Vector3(0.9f, 0.55f, 0.75f);
    [SerializeField] private float maxAngularVelocity = 6.5f;

    [Header("Input")]
    [SerializeField][Range(-1f, 1f)] private float pitch = 0f;
    [SerializeField][Range(-1f, 1f)] private float yaw = 0f;
    [SerializeField][Range(-1f, 1f)] private float roll = 0f;

    [Header("List Target Lock")]
    [SerializeField] private List<GameObject> targetEnemy = new List<GameObject>();

    [Header("Target is locked")]
    [SerializeField] public GameObject TargetLocked;

    [Header("Score")]
    [SerializeField] public int score;

    public float Pitch { set { pitch = Mathf.Clamp(value, -1f, 1f); } get { return pitch; } }
    public float Yaw { set { yaw = Mathf.Clamp(value, -1f, 1f); } get { return yaw; } }
    public float Roll { set { roll = Mathf.Clamp(value, -1f, 1f); } get { return roll; } }
    public float Throttle01 => throttle;
    public bool IsAfterburner { get; private set; }
    public bool AirbrakeDeployed { get; private set; }
    public bool IsStalling => CurrentSpeed < stallSpeed || AngleOfAttack > criticalStallAngle;
    public bool IsOverspeeding => CurrentSpeed > maxStructuralSpeed;
    public float CurrentSpeed => rigid == null ? 0f : rigid.velocity.magnitude;
    public float CurrentSpeedKph => CurrentSpeed * 3.6f;
    public float Health01 => damageable == null ? 1f : damageable.NormalizedHealth;
    public float EngineIntegrity01 { get; private set; } = 1f;
    public float ControlIntegrity01 { get; private set; } = 1f;
    public float GLoad { get; private set; }
    public float AngleOfAttack { get; private set; }
    public float Energy01 { get; private set; }
    public Rigidbody Rigidbody => rigid;

    private Rigidbody rigid;
    private Damageable damageable;
    private Vector3 previousVelocity;
    private float keyboardYaw = 0f;
    private float targetScanTimer;
    private float smoothedPitch;
    private float smoothedYaw;
    private float smoothedRoll;

    protected override void Awake()
    {
        base.Awake();
        rigid = GetComponent<Rigidbody>();
        if (rigid != null)
        {
            rigid.interpolation = RigidbodyInterpolation.Interpolate;
            rigid.maxAngularVelocity = maxAngularVelocity;
        }

        damageable = GetComponent<Damageable>();
        if (damageable == null)
        {
            damageable = gameObject.AddComponent<Damageable>();
        }

        damageable.Configure(maxHealth, true, 0);
        previousVelocity = rigid != null ? rigid.velocity : Vector3.zero;
        ConfigureTargetSensor();
        AfterburnerFlameController.ConfigureAll(gameObject);
    }

    private void Start()
    {
        if (Instance != this)
        {
            return;
        }

        if (controller == null)
        {
            controller = FindObjectOfType<MouseFlightController>();
        }

        PlaySceneMusic();
        score = 0;

        if (controller == null)
        {
            Debug.LogError(name + ": Plane - Missing reference to MouseFlightController!");
        }
    }

    private void Update()
    {
        RemoveMissingGameObjectEnemy();
        TargetLocked = targetEnemy.Count > 0 ? LockedTarget() : null;

        ThrottleController();
        UpdateFlightInput();
        UpdateEnergyState();
    }

    private void FixedUpdate()
    {
        if (rigid == null)
        {
            return;
        }

        UpdateFlightMetrics();
        UpdateDamageState();
        UpdateSmoothedControls();
        ApplyEngineForce();
        ApplyAerodynamics();
        ApplyControlTorque();
        ApplyStructuralStress();
    }

    public void AddTargetEnemy(GameObject target)
    {
        if (target != null && !targetEnemy.Contains(target))
        {
            targetEnemy.Add(target);
        }
    }

    public void RemoveTargetEnemy(GameObject target)
    {
        if (target != null)
        {
            targetEnemy.Remove(target);
        }
    }

    public void RemoveMissingGameObjectEnemy()
    {
        for (int i = targetEnemy.Count - 1; i >= 0; i--)
        {
            if (targetEnemy[i] == null || !targetEnemy[i].activeSelf)
            {
                targetEnemy.RemoveAt(i);
            }
        }
    }


    private void UpdateTargetSensors()
    {
        targetScanTimer -= Time.deltaTime;
        if (targetScanTimer > 0f)
        {
            return;
        }

        targetScanTimer = targetScanInterval;
        for (int i = targetEnemy.Count - 1; i >= 0; i--)
        {
            GameObject target = targetEnemy[i];
            if (target == null || !target.activeSelf || !IsInsideTargetSensor(target))
            {
                targetEnemy.RemoveAt(i);
            }
        }

        Enemy[] enemies = FindObjectsOfType<Enemy>();
        for (int i = 0; i < enemies.Length; i++)
        {
            Enemy enemy = enemies[i];
            if (enemy == null || !enemy.gameObject.activeInHierarchy || !IsInsideTargetSensor(enemy.gameObject))
            {
                continue;
            }

            AddTargetEnemy(enemy.gameObject);
        }
    }

    private bool IsInsideTargetSensor(GameObject target)
    {
        if (target == null)
        {
            return false;
        }

        Vector3 toTarget = target.transform.position - transform.position;
        if (toTarget.sqrMagnitude > targetDetectionRange * targetDetectionRange)
        {
            return false;
        }

        return Vector3.Angle(transform.forward, toTarget) <= targetDetectionAngle;
    }

    public GameObject LockedTarget()
    {
        GameObject bestTarget = null;
        float bestScore = float.MinValue;

        for (int i = 0; i < targetEnemy.Count; i++)
        {
            GameObject target = targetEnemy[i];
            if (target == null || !target.activeSelf)
            {
                continue;
            }

            Vector3 toTarget = target.transform.position - transform.position;
            float distance = toTarget.magnitude;
            float angle = Vector3.Angle(transform.forward, toTarget);
            float angleScore = 1f - Mathf.Clamp01(angle / 55f);
            float rangeScore = 1f - Mathf.Clamp01(distance / targetDetectionRange);
            float scoreValue = angleScore * 2.2f + rangeScore;

            if (scoreValue > bestScore)
            {
                bestScore = scoreValue;
                bestTarget = target;
            }
        }

        return bestTarget;
    }

    private void ConfigureTargetSensor()
    {
        Collider[] sensors = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < sensors.Length; i++)
        {
            Collider sensor = sensors[i];
            if (sensor == null || !sensor.CompareTag(GameTags.TargetLock))
            {
                continue;
            }

            CapsuleCollider capsule = sensor as CapsuleCollider;
            if (capsule == null)
            {
                continue;
            }

            capsule.isTrigger = true;
            capsule.direction = 1;
            capsule.radius = 0.5f;
            capsule.height = 2f;

            float triggerRange = Mathf.Min(targetDetectionRange, 1400f);
            float triggerRadius = Mathf.Min(targetDetectionRadius, 90f);
            Transform sensorTransform = capsule.transform;
            sensorTransform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sensorTransform.localPosition = new Vector3(0f, 0f, triggerRange * 0.5f);
            sensorTransform.localScale = new Vector3(triggerRadius * 2f,
                                                     triggerRange * 0.5f,
                                                     triggerRadius * 2f);
        }
    }
    private void PlaySceneMusic()
    {
        AudioManager audioManager = AudioManager.Instance;
        if (audioManager == null)
        {
            return;
        }

        string musicName = SceneManager.GetActiveScene().buildIndex == SceneIndexes.Menu
            ? SoundNames.Background
            : SoundNames.Fly;
        audioManager.PlayMusic(musicName, audioManager.MusicVolume);
    }

    private void UpdateFlightInput()
    {
        bool rollOverride = false;
        bool pitchOverride = false;
        bool yawOverride = false;

        float keyboardRoll = Input.GetAxis("Horizontal");
        if (Mathf.Abs(keyboardRoll) > InputOverrideThreshold)
        {
            rollOverride = true;
        }

        float keyboardPitch = Input.GetAxis("Vertical");
        if (Mathf.Abs(keyboardPitch) > InputOverrideThreshold)
        {
            pitchOverride = true;
            rollOverride = true;
        }

        if (Input.GetKey(KeyCode.Q))
        {
            yawOverride = true;
            keyboardYaw = Mathf.Max(keyboardYaw - KeyboardYawStep, -KeyboardYawLimit);
        }
        else if (Input.GetKey(KeyCode.E))
        {
            yawOverride = true;
            keyboardYaw = Mathf.Min(keyboardYaw + KeyboardYawStep, KeyboardYawLimit);
        }
        else
        {
            keyboardYaw = 0f;
        }

        float autoYaw = 0f;
        float autoPitch = 0f;
        float autoRoll = 0f;
        if (controller != null)
        {
            RunAutopilot(controller.MouseAimPos, out autoYaw, out autoPitch, out autoRoll);
        }

        Yaw = yawOverride ? keyboardYaw : autoYaw;
        Pitch = pitchOverride ? keyboardPitch : autoPitch;
        Roll = rollOverride ? keyboardRoll : autoRoll;
    }

    private void ThrottleController()
    {
        if (Input.GetKey(KeyCode.LeftShift))
        {
            throttle += throttleChangeRate * Time.deltaTime;
        }
        else if (Input.GetKey(KeyCode.LeftControl))
        {
            throttle -= throttleChangeRate * Time.deltaTime;
        }

        throttle = Mathf.Clamp01(throttle);
        AirbrakeDeployed = Input.GetKey(KeyCode.B);
        IsAfterburner = throttle > 0.95f && Input.GetKey(KeyCode.LeftShift) && !AirbrakeDeployed;
        thrust = IsAfterburner ? afterburnerEngineForce : Mathf.Lerp(minEngineForce, maxEngineForce, throttle);
    }

    private void UpdateFlightMetrics()
    {
        float dt = Mathf.Max(Time.fixedDeltaTime, 0.0001f);
        Vector3 acceleration = (rigid.velocity - previousVelocity) / dt;
        GLoad = acceleration.magnitude / Mathf.Max(Physics.gravity.magnitude, 0.01f);
        previousVelocity = rigid.velocity;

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
        float health = Health01;
        EngineIntegrity01 = Mathf.Lerp(minimumEngineIntegrity, 1f, Mathf.InverseLerp(0.18f, 0.82f, health));
        ControlIntegrity01 = Mathf.Lerp(minimumControlIntegrity, 1f, Mathf.InverseLerp(0.12f, 0.76f, health));

        if (health < 0.28f)
        {
            float sputter = Mathf.Lerp(0.82f, 1f, Mathf.PingPong(Time.time * 5.5f, 1f));
            EngineIntegrity01 *= sputter;
        }
    }
    private void UpdateEnergyState()
    {
        float speedEnergy = Mathf.Clamp01(CurrentSpeed / maxStructuralSpeed);
        float altitudeEnergy = Mathf.Clamp01(transform.position.y / 1600f);
        Energy01 = Mathf.Clamp01(speedEnergy * 0.72f + altitudeEnergy * 0.28f);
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


    private void UpdateSmoothedControls()
    {
        float response = 1f - Mathf.Exp(-controlSmoothing * Time.fixedDeltaTime);
        smoothedPitch = Mathf.Lerp(smoothedPitch, pitch, response);
        smoothedYaw = Mathf.Lerp(smoothedYaw, yaw, response);
        smoothedRoll = Mathf.Lerp(smoothedRoll, roll, response);
    }

    private void ApplyAngularDamping(float authority)
    {
        Vector3 localAngularVelocity = transform.InverseTransformDirection(rigid.angularVelocity);
        Vector3 dampingTorque = new Vector3(-localAngularVelocity.x * angularDamping.x,
                                            -localAngularVelocity.y * angularDamping.y,
                                            -localAngularVelocity.z * angularDamping.z);
        rigid.AddRelativeTorque(dampingTorque * forceMult * Mathf.Clamp(authority, 0.35f, 1.2f), ForceMode.Force);
    }

    private void ApplyEngineForce()
    {
        float altitudePower = Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(transform.position.y / 2400f));
        rigid.AddRelativeForce(Vector3.forward * thrust * forceMult * altitudePower * EngineIntegrity01, ForceMode.Force);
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

        float controlInput = Mathf.Abs(smoothedPitch) + Mathf.Abs(smoothedYaw) * 0.65f + Mathf.Abs(smoothedRoll) * 0.35f;
        float inducedDrag = speed * speed * inducedDragCoefficient * Mathf.InverseLerp(8f, 36f, AngleOfAttack);
        float controlDrag = speed * speed * controlDragCoefficient * controlInput;
        float brakeDrag = AirbrakeDeployed ? speed * speed * dragCoefficient * airbrakeDragMultiplier : 0f;
        float stallDrag = speed * speed * dragCoefficient * Mathf.Lerp(0f, 3.2f, stallSeverity);
        float overspeedDrag = Mathf.Max(0f, speed - maxStructuralSpeed) * Mathf.Max(0f, speed - maxStructuralSpeed) * 0.09f;
        float drag = speed * speed * dragCoefficient + inducedDrag + controlDrag + brakeDrag + stallDrag + overspeedDrag;

        rigid.AddForce(transform.up * lift, ForceMode.Force);
        rigid.AddForce(-velocityDirection * drag, ForceMode.Force);
        rigid.AddRelativeForce(Vector3.right * -localVelocity.x * lateralDamping, ForceMode.Force);
        rigid.AddRelativeForce(Vector3.up * -localVelocity.y * verticalDamping, ForceMode.Force);
        ApplyStallForces(stallSeverity);
    }

    private void ApplyControlTorque()
    {
        float speed = CurrentSpeed;
        float lowSpeedAuthority = Mathf.InverseLerp(turnAuthorityMinSpeed, stallSpeed * 2.4f, speed);
        float compressibility = 1f - Mathf.InverseLerp(compressibilityStartSpeed, maxStructuralSpeed * 1.12f, speed) * 0.45f;
        float stallPenalty = Mathf.Lerp(1f, 0.28f, GetStallSeverity(speed));
        float authority = Mathf.Clamp(lowSpeedAuthority, 0.22f, 1.18f) * Mathf.Clamp(compressibility, 0.48f, 1f) * stallPenalty * ControlIntegrity01;

        Vector3 torque = new Vector3(turnTorque.x * smoothedPitch,
                                     turnTorque.y * smoothedYaw,
                                     -turnTorque.z * smoothedRoll) * forceMult * authority;
        rigid.AddRelativeTorque(torque, ForceMode.Force);
        ApplyAngularDamping(authority);
    }

    private void ApplyStructuralStress()
    {
        if (damageable == null)
        {
            return;
        }

        float overG = Mathf.Max(0f, GLoad - maxSafeG);
        if (overG > 0f)
        {
            damageable.ApplyDamage(overG * overGDamagePerSecond * Time.fixedDeltaTime, gameObject);
        }

        float overspeed = Mathf.Max(0f, CurrentSpeed - maxStructuralSpeed * 1.04f);
        if (overspeed > 0f)
        {
            damageable.ApplyDamage((overspeed / Mathf.Max(maxStructuralSpeed, 1f)) * overspeedDamagePerSecond * Time.fixedDeltaTime, gameObject);
        }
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
            float impactDamage = collision.relativeVelocity.magnitude * 1.15f + collisionDamage;
            if (damageable != null)
            {
                damageable.ApplyDamage(impactDamage, other);
            }

            Damageable enemyDamage = other.GetComponentInParent<Damageable>();
            if (enemyDamage != null)
            {
                enemyDamage.ApplyDamage(impactDamage, gameObject);
            }
        }
    }
}

