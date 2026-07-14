using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class AfterburnerFlameController : MonoBehaviour
{
    [SerializeField] private TrailRenderer softTrail;
    [SerializeField] private float idleLength = 2.6f;
    [SerializeField] private float burnerLength = 8.4f;
    [SerializeField] private float outerWidth = 1.45f;
    [SerializeField] private float coreWidth = 0.62f;
    [SerializeField] private float hardTrailTime = 0.045f;
    [SerializeField] private float hardTrailWidth = 0.72f;
    [SerializeField] private float minVertexDistance = 10f;
    [SerializeField] private float response = 14f;

    private Plane playerPlane;
    private Enemy enemyPlane;
    private LineRenderer outerFlame;
    private LineRenderer coreFlame;
    private Material outerMaterial;
    private Material coreMaterial;
    private float flameStrength;

    public static void ConfigureAll(GameObject root)
    {
        if (root == null)
        {
            return;
        }

        TrailRenderer[] trails = root.GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < trails.Length; i++)
        {
            TrailRenderer trail = trails[i];
            if (trail == null || !trail.gameObject.name.ToLowerInvariant().Contains("afterburner"))
            {
                continue;
            }

            AfterburnerFlameController controller = trail.GetComponent<AfterburnerFlameController>();
            if (controller == null)
            {
                controller = trail.gameObject.AddComponent<AfterburnerFlameController>();
            }

            controller.softTrail = trail;
            controller.Configure();
        }
    }

    private void Awake()
    {
        if (softTrail == null)
        {
            softTrail = GetComponent<TrailRenderer>();
        }

        Configure();
    }

    private void OnEnable()
    {
        if (softTrail != null)
        {
            softTrail.Clear();
        }
    }

    private void Update()
    {
        ConfigureIfNeeded();
        float targetStrength = GetTargetStrength();
        flameStrength = Mathf.Lerp(flameStrength, targetStrength, 1f - Mathf.Exp(-response * Time.deltaTime));
        UpdateRigidFlame(flameStrength);
    }

    private void ConfigureIfNeeded()
    {
        if (outerFlame == null || coreFlame == null)
        {
            Configure();
        }
    }

    private void Configure()
    {
        playerPlane = GetComponentInParent<Plane>();
        enemyPlane = GetComponentInParent<Enemy>();

        ConfigureSoftTrail();
        outerFlame = EnsureLineRenderer("RigidFlameOuter", outerFlame, outerWidth, CreateGradient(new Color(1f, 0.42f, 0.08f, 1f), new Color(1f, 0.08f, 0.72f, 0.78f)));
        coreFlame = EnsureLineRenderer("RigidFlameCore", coreFlame, coreWidth, CreateGradient(new Color(1f, 0.98f, 0.78f, 1f), new Color(0.55f, 0.96f, 1f, 0.92f)));
        UpdateRigidFlame(flameStrength);
    }

    private void ConfigureSoftTrail()
    {
        if (softTrail == null)
        {
            return;
        }

        softTrail.time = hardTrailTime;
        softTrail.widthMultiplier = hardTrailWidth;
        softTrail.minVertexDistance = minVertexDistance;
        softTrail.numCornerVertices = 0;
        softTrail.numCapVertices = 0;
        softTrail.textureMode = LineTextureMode.Stretch;
        softTrail.alignment = LineAlignment.View;
        softTrail.shadowCastingMode = ShadowCastingMode.Off;
        softTrail.receiveShadows = false;
        softTrail.Clear();
    }

    private LineRenderer EnsureLineRenderer(string childName, LineRenderer current, float width, Gradient gradient)
    {
        if (current != null)
        {
            ConfigureLineRenderer(current, width, gradient);
            return current;
        }

        Transform child = transform.Find(childName);
        if (child == null)
        {
            GameObject childObject = new GameObject(childName);
            childObject.transform.SetParent(transform, false);
            child = childObject.transform;
        }

        LineRenderer line = child.GetComponent<LineRenderer>();
        if (line == null)
        {
            line = child.gameObject.AddComponent<LineRenderer>();
        }

        ConfigureLineRenderer(line, width, gradient);
        return line;
    }

    private void ConfigureLineRenderer(LineRenderer line, float width, Gradient gradient)
    {
        line.useWorldSpace = false;
        line.positionCount = 2;
        line.numCornerVertices = 0;
        line.numCapVertices = 1;
        line.textureMode = LineTextureMode.Stretch;
        line.alignment = LineAlignment.TransformZ;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.widthMultiplier = width;
        line.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.68f, 0.78f), new Keyframe(1f, 0.34f));
        line.colorGradient = gradient;
        line.material = width > coreWidth ? GetOuterMaterial() : GetCoreMaterial();
        line.SetPosition(0, Vector3.zero);
        line.SetPosition(1, Vector3.back * idleLength);
    }

    private Material GetOuterMaterial()
    {
        if (outerMaterial == null)
        {
            outerMaterial = CreateFlameMaterial(new Color(1f, 0.34f, 0.04f, 1f));
        }

        return outerMaterial;
    }

    private Material GetCoreMaterial()
    {
        if (coreMaterial == null)
        {
            coreMaterial = CreateFlameMaterial(new Color(0.95f, 1f, 1f, 1f));
        }

        return coreMaterial;
    }

    private Material CreateFlameMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        Material material = new Material(shader);
        material.name = "Runtime Rigid Afterburner";
        material.color = color;
        return material;
    }

    private Gradient CreateGradient(Color start, Color end)
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(start, 0f),
                new GradientColorKey(Color.Lerp(start, end, 0.45f), 0.62f),
                new GradientColorKey(end, 1f)
            },
            new[]
            {
                new GradientAlphaKey(start.a, 0f),
                new GradientAlphaKey(Mathf.Max(start.a, end.a), 0.45f),
                new GradientAlphaKey(0.22f, 1f)
            });
        return gradient;
    }

    private float GetTargetStrength()
    {
        if (playerPlane != null)
        {
            float throttleStrength = Mathf.InverseLerp(0.62f, 1f, playerPlane.Throttle01);
            return playerPlane.IsAfterburner ? 1f : throttleStrength * 0.58f;
        }

        if (enemyPlane != null)
        {
            float throttleStrength = Mathf.InverseLerp(0.58f, 1f, enemyPlane.Throttle01);
            float speedStrength = Mathf.InverseLerp(50f, 180f, enemyPlane.CurrentSpeed);
            float strength = Mathf.Max(throttleStrength, speedStrength * 0.72f);
            return enemyPlane.IsAfterburner ? 1f : Mathf.Lerp(0.5f, 0.92f, strength);
        }

        return 0.65f;
    }

    private void UpdateRigidFlame(float strength)
    {
        bool visible = strength > 0.04f;
        float length = Mathf.Lerp(idleLength, burnerLength, strength);
        float widthScale = Mathf.Lerp(0.72f, 1.18f, strength);

        if (outerFlame != null)
        {
            outerFlame.enabled = visible;
            outerFlame.widthMultiplier = outerWidth * widthScale;
            outerFlame.SetPosition(0, Vector3.zero);
            outerFlame.SetPosition(1, Vector3.back * length);
        }

        if (coreFlame != null)
        {
            coreFlame.enabled = visible;
            coreFlame.widthMultiplier = coreWidth * Mathf.Lerp(0.62f, 1.12f, strength);
            coreFlame.SetPosition(0, Vector3.zero);
            coreFlame.SetPosition(1, Vector3.back * length * 0.9f);
        }

        if (softTrail != null)
        {
            softTrail.emitting = strength > 0.12f;
            softTrail.time = Mathf.Lerp(0.022f, hardTrailTime, strength);
            softTrail.widthMultiplier = hardTrailWidth * Mathf.Lerp(0.62f, 1.08f, strength);
        }
    }
}