using UnityEngine;

public class MinimapCamera : MonoBehaviour
{
    [SerializeField] private float heightOffset = 950f;
    [SerializeField] private float farClip = 3500f;
    [SerializeField] private float orthographicSize = 1300f;
    [SerializeField] private bool forceOrthographic = true;
    [SerializeField] private bool manualRenderToTexture = true;
    [SerializeField] private float renderInterval = 0.14f;

    private Camera minimapCamera;
    private float renderTimer;

    private void Awake()
    {
        minimapCamera = GetComponent<Camera>();
        ConfigureCamera();

        if (manualRenderToTexture && minimapCamera != null && minimapCamera.targetTexture != null)
        {
            minimapCamera.enabled = false;
        }
    }

    private void LateUpdate()
    {
        Plane plane = Plane.Instance;
        if (plane == null)
        {
            return;
        }

        Transform planeTransform = plane.transform;
        transform.position = new Vector3(planeTransform.position.x,
                                         planeTransform.position.y + heightOffset,
                                         planeTransform.position.z);

        RenderMinimapIfNeeded();
    }

    private void ConfigureCamera()
    {
        if (minimapCamera == null)
        {
            minimapCamera = GetComponent<Camera>();
        }

        if (minimapCamera == null)
        {
            return;
        }

        minimapCamera.farClipPlane = farClip;
        if (forceOrthographic)
        {
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = orthographicSize;
        }
    }

    private void RenderMinimapIfNeeded()
    {
        if (minimapCamera == null || minimapCamera.enabled || minimapCamera.targetTexture == null)
        {
            return;
        }

        renderTimer -= Time.deltaTime;
        if (renderTimer > 0f)
        {
            return;
        }

        renderTimer = renderInterval;
        minimapCamera.Render();
    }
}