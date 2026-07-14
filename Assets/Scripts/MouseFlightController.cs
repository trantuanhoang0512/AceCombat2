using System.Collections.Generic;
using UnityEngine;

public class MouseFlightController : MonoBehaviour
{
    [Header("Components")]
    [SerializeField]
    [Tooltip("Transform of the aircraft the rig follows and references")]
    private Transform aircraft = null;
    [SerializeField]
    [Tooltip("Transform of the object the mouse rotates to generate MouseAim position")]
    private Transform mouseAim = null;
    [SerializeField]
    [Tooltip("Transform of the object on the rig which the camera is attached to")]
    private Transform cameraRig = null;
    [SerializeField]
    [Tooltip("Transform of the camera itself")]
    private Transform cam = null;

    [Header("Options")]
    [SerializeField]
    [Tooltip("Follow aircraft using fixed update loop")]
    private bool useFixed = false;

    [SerializeField]
    [Tooltip("How quickly the camera tracks the mouse aim point.")]
    private float camSmoothSpeed = 5f;

    [SerializeField]
    [Tooltip("Mouse sensitivity for the mouse flight target")]
    private float mouseSensitivity = 3f;

    [SerializeField]
    [Tooltip("How far the boresight and mouse flight are from the aircraft")]
    private float aimDistance = 500f;

    [Header("Camera Feel")]
    [SerializeField] private bool dynamicFov = true;
    [SerializeField] private float baseFov = 60f;
    [SerializeField] private float minimumBaseFov = 66f;
    [SerializeField] private float speedFovBoost = 20f;
    [SerializeField] private float afterburnerFovBoost = 9f;
    [SerializeField] private float fovDamp = 7.5f;
    [SerializeField] private float fovSpeedReferenceKph = 760f;
    [SerializeField] private float accelerationFovBoost = 7f;
    [SerializeField] private float decelerationFovDip = 2.6f;
    [SerializeField] private float maxDynamicFov = 98f;
    [SerializeField] private float cameraFollowSmoothing = 28f;
    [SerializeField] private float playerViewDistance = 7800f;
    [SerializeField] private float minimumAimDistance = 900f;
    [SerializeField] private int targetFrameRate = 60;

    [Header("World Visibility")]
    [SerializeField] private float mapScale = 1.75f;
    [SerializeField] private bool terrainRuntimeCulling = false;
    [SerializeField] private float terrainRenderDistance = 5200f;
    [SerializeField] private float terrainCullInterval = 0.75f;
    [SerializeField] private float terrainBasemapDistance = 1600f;
    [SerializeField] private float terrainTreeDistance = 1700f;
    [SerializeField] private float terrainDetailDistance = 45f;
    [SerializeField] private float terrainHeightmapPixelError = 32f;
    [SerializeField] private float lodBias = 1.05f;

    [Space]
    [SerializeField]
    [Tooltip("Show aim debug gizmos")]
    private bool showDebugInfo = false;

    private static readonly HashSet<int> ExpandedTerrainIds = new HashSet<int>();

    private Vector3 frozenDirection = Vector3.forward;
    private Vector3 smoothedRigPosition;
    private bool hasSmoothedRigPosition;
    private bool isMouseAimFrozen = false;
    private Camera cameraComponent;
    private Terrain[] cachedTerrains;
    private float terrainCullTimer;
    private float previousSpeedKph;
    private float accelerationFovOffset;

    public Vector3 BoresightPos
    {
        get
        {
            return aircraft == null
                ? transform.forward * aimDistance
                : aircraft.forward * aimDistance + aircraft.position;
        }
    }

    public Vector3 MouseAimPos
    {
        get
        {
            if (mouseAim == null)
            {
                return transform.forward * aimDistance;
            }

            return isMouseAimFrozen
                ? GetFrozenMouseAimPos()
                : mouseAim.position + mouseAim.forward * aimDistance;
        }
    }

    private void Start()
    {
        if (aircraft == null && Plane.Instance != null)
        {
            aircraft = Plane.Instance.transform;
        }

        if (cam == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null)
            {
                cam = childCamera.transform;
            }
        }

        cameraComponent = cam != null ? cam.GetComponent<Camera>() : GetComponentInChildren<Camera>();
        aimDistance = Mathf.Max(aimDistance, minimumAimDistance);
        speedFovBoost = Mathf.Clamp(speedFovBoost, 16f, 24f);
        afterburnerFovBoost = Mathf.Clamp(afterburnerFovBoost, 7f, 12f);
        fovDamp = Mathf.Max(fovDamp, 6.5f);
        previousSpeedKph = Plane.Instance != null ? Plane.Instance.CurrentSpeedKph : 0f;
        useFixed = false;
        Application.targetFrameRate = Mathf.Max(Application.targetFrameRate, targetFrameRate);

        if (aircraft != null)
        {
            smoothedRigPosition = aircraft.position;
            transform.position = smoothedRigPosition;
            hasSmoothedRigPosition = true;
        }

        if (cameraComponent != null)
        {
            baseFov = Mathf.Max(cameraComponent.fieldOfView, minimumBaseFov);
            cameraComponent.fieldOfView = baseFov;
            ConfigureCamera(cameraComponent, playerViewDistance);
        }

        ConfigureWorldVisibility();

        if (aircraft == null)
        {
            Debug.LogError(name + ": MouseFlightController - No aircraft transform assigned!");
        }
        if (mouseAim == null)
        {
            Debug.LogError(name + ": MouseFlightController - No mouse aim transform assigned!");
        }
        if (cameraRig == null)
        {
            Debug.LogError(name + ": MouseFlightController - No camera rig transform assigned!");
        }
        if (cam == null)
        {
            Debug.LogError(name + ": MouseFlightController - No camera transform assigned!");
        }

        transform.parent = null;
    }

    private void Update()
    {
        RotateRig();
        UpdateCameraFov();
        if (terrainRuntimeCulling)
        {
            UpdateTerrainVisibility(false);
        }
    }

    private void LateUpdate()
    {
        UpdateCameraPos(Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (useFixed)
        {
            UpdateCameraPos(Time.fixedDeltaTime);
        }
    }

    private void ConfigureWorldVisibility()
    {
        RenderSettings.fog = false;
        RenderSettings.fogEndDistance = Mathf.Max(RenderSettings.fogEndDistance, playerViewDistance);
        QualitySettings.lodBias = Mathf.Min(Mathf.Max(QualitySettings.lodBias, 1f), lodBias);
        QualitySettings.maximumLODLevel = 1;

        cachedTerrains = Terrain.activeTerrains;
        for (int i = 0; i < cachedTerrains.Length; i++)
        {
            ConfigureTerrain(cachedTerrains[i]);
        }

        if (terrainRuntimeCulling)
        {
            UpdateTerrainVisibility(true);
        }
    }

    private void ConfigureCamera(Camera targetCamera, float farClip)
    {
        if (targetCamera == null)
        {
            return;
        }

        targetCamera.farClipPlane = Mathf.Clamp(Mathf.Max(targetCamera.farClipPlane, farClip), 1000f, farClip);
    }

    private void ConfigureTerrain(Terrain terrain)
    {
        if (terrain == null || terrain.terrainData == null)
        {
            return;
        }

        terrain.basemapDistance = terrainBasemapDistance;
        terrain.treeDistance = terrainTreeDistance;
        terrain.detailObjectDistance = terrainDetailDistance;
        terrain.heightmapPixelError = terrainHeightmapPixelError;
        terrain.drawInstanced = true;
        terrain.drawHeightmap = true;
        terrain.drawTreesAndFoliage = true;

        int terrainId = terrain.GetInstanceID();
        if (mapScale <= 1.01f || ExpandedTerrainIds.Contains(terrainId))
        {
            return;
        }

        ExpandedTerrainIds.Add(terrainId);
        TerrainData runtimeData = Instantiate(terrain.terrainData);
        runtimeData.name = terrain.terrainData.name + "_RuntimeExpanded";
        Vector3 size = runtimeData.size;
        runtimeData.size = new Vector3(size.x * mapScale, size.y, size.z * mapScale);
        terrain.terrainData = runtimeData;

        TerrainCollider terrainCollider = terrain.GetComponent<TerrainCollider>();
        if (terrainCollider != null)
        {
            terrainCollider.terrainData = runtimeData;
        }

        Vector3 position = terrain.transform.position;
        terrain.transform.position = new Vector3(position.x * mapScale, position.y, position.z * mapScale);
    }

    private void UpdateTerrainVisibility(bool force)
    {
        if (cachedTerrains == null || cachedTerrains.Length == 0 || aircraft == null)
        {
            return;
        }

        terrainCullTimer -= Time.deltaTime;
        if (!force && terrainCullTimer > 0f)
        {
            return;
        }

        terrainCullTimer = terrainCullInterval;
        Vector3 aircraftPosition = aircraft.position;
        float renderDistanceSqr = terrainRenderDistance * terrainRenderDistance;

        for (int i = 0; i < cachedTerrains.Length; i++)
        {
            Terrain terrain = cachedTerrains[i];
            if (terrain == null || terrain.terrainData == null)
            {
                continue;
            }

            Vector3 size = terrain.terrainData.size;
            Vector3 center = terrain.transform.position + new Vector3(size.x * 0.5f, 0f, size.z * 0.5f);
            float dx = center.x - aircraftPosition.x;
            float dz = center.z - aircraftPosition.z;
            bool shouldDraw = dx * dx + dz * dz <= renderDistanceSqr;

            terrain.drawHeightmap = shouldDraw;
            terrain.drawTreesAndFoliage = shouldDraw;
        }
    }

    private void RotateRig()
    {
        if (mouseAim == null || cam == null || cameraRig == null)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            isMouseAimFrozen = true;
            frozenDirection = mouseAim.forward;
        }
        else if (Input.GetKeyUp(KeyCode.C))
        {
            isMouseAimFrozen = false;
            mouseAim.forward = frozenDirection;
        }

        if (Cursor.visible && Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = -Input.GetAxis("Mouse Y") * mouseSensitivity;
        mouseAim.Rotate(cam.right, mouseY, Space.World);
        mouseAim.Rotate(cam.up, mouseX, Space.World);

        Vector3 upVec = Mathf.Abs(mouseAim.forward.y) > 0.9f ? cameraRig.up : Vector3.up;
        cameraRig.rotation = Damp(cameraRig.rotation,
                                  Quaternion.LookRotation(mouseAim.forward, upVec),
                                  camSmoothSpeed,
                                  Time.deltaTime);
    }

    private Vector3 GetFrozenMouseAimPos()
    {
        return mouseAim == null
            ? transform.forward * aimDistance
            : mouseAim.position + frozenDirection * aimDistance;
    }

    private void UpdateCameraPos(float dt)
    {
        if (aircraft == null)
        {
            return;
        }

        if (!hasSmoothedRigPosition)
        {
            smoothedRigPosition = aircraft.position;
            hasSmoothedRigPosition = true;
        }

        float follow = 1f - Mathf.Exp(-cameraFollowSmoothing * Mathf.Max(dt, 0f));
        smoothedRigPosition = Vector3.Lerp(smoothedRigPosition, aircraft.position, follow);
        transform.position = smoothedRigPosition;
    }

    private void UpdateCameraFov()
    {
        if (!dynamicFov || cameraComponent == null || Plane.Instance == null)
        {
            return;
        }

        Plane plane = Plane.Instance;
        float currentSpeedKph = plane.CurrentSpeedKph;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float speed01 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(currentSpeedKph / Mathf.Max(fovSpeedReferenceKph, 1f)));
        float speedBoost = speed01 * speedFovBoost;

        float speedDeltaPerSecond = (currentSpeedKph - previousSpeedKph) / dt;
        previousSpeedKph = currentSpeedKph;
        float acceleration01 = Mathf.Clamp(speedDeltaPerSecond / 520f, -1f, 1f);
        float targetAccelerationKick = acceleration01 >= 0f
            ? acceleration01 * accelerationFovBoost
            : acceleration01 * decelerationFovDip;
        accelerationFovOffset = Mathf.Lerp(accelerationFovOffset,
                                           targetAccelerationKick,
                                           1f - Mathf.Exp(-fovDamp * 1.35f * dt));

        float burnerBoost = plane.IsAfterburner ? afterburnerFovBoost : 0f;
        float minFov = minimumBaseFov - decelerationFovDip;
        float targetFov = Mathf.Clamp(baseFov + speedBoost + burnerBoost + accelerationFovOffset, minFov, maxDynamicFov);
        cameraComponent.fieldOfView = Mathf.Lerp(cameraComponent.fieldOfView, targetFov, 1f - Mathf.Exp(-fovDamp * dt));
    }

    private Quaternion Damp(Quaternion a, Quaternion b, float lambda, float dt)
    {
        return Quaternion.Slerp(a, b, 1f - Mathf.Exp(-lambda * dt));
    }

    private void OnDrawGizmos()
    {
        if (!showDebugInfo)
        {
            return;
        }

        Color oldColor = Gizmos.color;

        if (aircraft != null)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(BoresightPos, 10f);
        }

        if (mouseAim != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(MouseAimPos, 10f);

            Gizmos.color = Color.blue;
            Gizmos.DrawRay(mouseAim.position, mouseAim.forward * 50f);
            Gizmos.color = Color.green;
            Gizmos.DrawRay(mouseAim.position, mouseAim.up * 50f);
            Gizmos.color = Color.red;
            Gizmos.DrawRay(mouseAim.position, mouseAim.right * 50f);
        }

        Gizmos.color = oldColor;
    }
}