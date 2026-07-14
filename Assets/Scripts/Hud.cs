using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Hud : MonoBehaviour
{
    private static readonly Color Panel = new Color(0.018f, 0.023f, 0.026f, 0.72f);
    private static readonly Color PanelStrong = new Color(0.012f, 0.016f, 0.018f, 0.84f);
    private static readonly Color Line = new Color(0.18f, 0.78f, 0.82f, 0.95f);
    private static readonly Color Amber = new Color(1f, 0.64f, 0.18f, 1f);
    private static readonly Color Danger = new Color(1f, 0.18f, 0.1f, 1f);
    private static readonly Color Text = new Color(0.88f, 0.96f, 0.96f, 1f);
    private static readonly Color Muted = new Color(0.55f, 0.68f, 0.7f, 1f);

    [Header("Components")]
    [SerializeField] private MouseFlightController mouseFlight = null;

    [Header("HUD Elements")]
    [SerializeField] private RectTransform boresight = null;
    [SerializeField] private RectTransform radarsight = null;
    [SerializeField] private RectTransform mousePos = null;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI textSpeed;
    [SerializeField] private TextMeshProUGUI textHeight;
    [SerializeField] private TextMeshProUGUI textPoint;

    private Camera playerCam = null;
    private GunPod gunPod;
    private MisslePod misslePod;
    private ChaffController chaffController;

    private RectTransform tacticalPanel;
    private RectTransform targetPill;
    private RectTransform healthFill;
    private RectTransform throttleFill;
    private RectTransform energyFill;
    private RectTransform lockFill;
    private Image healthFillImage;
    private Image throttleFillImage;
    private Image energyFillImage;
    private Image lockFillImage;
    private Image targetPillImage;
    private TextMeshProUGUI systemsText;
    private TextMeshProUGUI weaponsText;
    private TextMeshProUGUI targetText;

    private void Start()
    {
        if (mouseFlight == null)
        {
            mouseFlight = FindObjectOfType<MouseFlightController>();
        }

        if (mouseFlight == null)
        {
            Debug.LogError(name + ": Hud - Mouse Flight Controller not assigned!");
            return;
        }

        playerCam = mouseFlight.GetComponentInChildren<Camera>();
        if (playerCam == null)
        {
            Debug.LogError(name + ": Hud - No camera found on assigned Mouse Flight Controller!");
        }

        BindWeapons();
        CreateTacticalPanel();
        HideLegacyHudText();
    }

    private void Update()
    {
        if (mouseFlight == null || playerCam == null)
        {
            return;
        }

        Plane plane = Plane.Instance;
        if (plane == null)
        {
            return;
        }

        if (gunPod == null || misslePod == null || chaffController == null)
        {
            BindWeapons();
        }

        UpdateText(plane);
        UpdateTacticalPanel(plane);
        UpdateGraphics(mouseFlight);
    }

    private void BindWeapons()
    {
        Plane plane = Plane.Instance;
        if (plane == null)
        {
            return;
        }

        gunPod = plane.GetComponentInChildren<GunPod>();
        misslePod = plane.GetComponentInChildren<MisslePod>();
        chaffController = plane.GetComponentInChildren<ChaffController>();
    }

    private void HideLegacyHudText()
    {
        if (textSpeed != null)
        {
            textSpeed.gameObject.SetActive(false);
        }

        if (textHeight != null)
        {
            textHeight.gameObject.SetActive(false);
        }

        if (textPoint != null)
        {
            textPoint.gameObject.SetActive(false);
        }
    }

    private void CreateTacticalPanel()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || canvas.transform.Find("TacticalHudPanel") != null)
        {
            return;
        }

        tacticalPanel = CreateBlock(canvas.transform, "TacticalHudPanel", Panel);
        SetRect(tacticalPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -72f), new Vector2(352f, 166f));

        RectTransform accent = CreateBlock(tacticalPanel, "Accent", Line);
        SetRect(accent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));

        TextMeshProUGUI title = CreateText(tacticalPanel, "HUDTitle", "COMBAT HUD", 12f, Text, TextAlignmentOptions.Left);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 0.5f;
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(-24f, 18f));

        systemsText = CreateText(tacticalPanel, "SystemsText", string.Empty, 11f, Muted, TextAlignmentOptions.Left);
        systemsText.fontSizeMin = 8f;
        SetRect(systemsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -28f), new Vector2(-24f, 18f));

        healthFill = CreateBar(tacticalPanel, "HP", new Vector2(12f, -54f), Danger, out healthFillImage);
        throttleFill = CreateBar(tacticalPanel, "THR", new Vector2(12f, -76f), Amber, out throttleFillImage);
        energyFill = CreateBar(tacticalPanel, "ENG", new Vector2(12f, -98f), Line, out energyFillImage);
        lockFill = CreateBar(tacticalPanel, "LCK", new Vector2(12f, -120f), Line, out lockFillImage);

        weaponsText = CreateText(tacticalPanel, "WeaponsText", string.Empty, 11f, Text, TextAlignmentOptions.Left);
        weaponsText.fontSizeMin = 8f;
        SetRect(weaponsText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(12f, 10f), new Vector2(-24f, 18f));

        targetPill = CreateBlock(canvas.transform, "TacticalTargetPill", PanelStrong);
        targetPillImage = targetPill.GetComponent<Image>();
        SetRect(targetPill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(540f, 30f));
        targetText = CreateText(targetPill, "TacticalTargetText", string.Empty, 13f, Amber, TextAlignmentOptions.Center);
        targetText.fontStyle = FontStyles.Bold;
        targetText.characterSpacing = 0.4f;
        SetRect(targetText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20f, -6f));
        targetPill.gameObject.SetActive(false);
    }

    private RectTransform CreateBar(Transform parent, string label, Vector2 position, Color fillColor, out Image fillImage)
    {
        TextMeshProUGUI text = CreateText(parent, label + "Label", label, 10f, Muted, TextAlignmentOptions.Left);
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 0.2f;
        SetRect(text.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), position, new Vector2(44f, 14f));

        RectTransform background = CreateBlock(parent, label + "Bar", new Color(0.01f, 0.014f, 0.016f, 0.96f));
        SetRect(background, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), position + new Vector2(48f, 1f), new Vector2(-60f, 10f));

        RectTransform fill = CreateBlock(background, label + "Fill", fillColor);
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(1f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        fillImage = fill.GetComponent<Image>();
        return fill;
    }

    private void UpdateText(Plane plane)
    {
        if (textSpeed != null && textSpeed.gameObject.activeSelf)
        {
            string afterburner = plane.IsAfterburner ? " AB" : string.Empty;
            string stall = plane.IsStalling ? " STALL" : string.Empty;
            textSpeed.text = "SPD " + Mathf.RoundToInt(plane.CurrentSpeedKph) + " km/h | THR " + Mathf.RoundToInt(plane.Throttle01 * 100f) + "%" + afterburner + stall;
        }

        if (textHeight != null && textHeight.gameObject.activeSelf)
        {
            textHeight.text = "ALT " + Mathf.RoundToInt(plane.transform.position.y) + " m | HP " + Mathf.RoundToInt(plane.Health01 * 100f) + "%";
        }

        if (textPoint != null && textPoint.gameObject.activeSelf)
        {
            string gun = gunPod == null ? "GUN --" : "GUN " + gunPod.CurrentAmmo + "/" + gunPod.ReserveAmmo + (gunPod.IsReloading ? " RLD" : string.Empty);
            string missile = misslePod == null ? "MSL --" : "MSL " + misslePod.CurrentAmmo + " | LCK " + Mathf.RoundToInt(misslePod.LockProgress * 100f) + "%" + (misslePod.IsReloading ? " RLD" : string.Empty);
            textPoint.text = "Score " + plane.score + " | " + gun + " | " + missile;
        }
    }

    private void UpdateTacticalPanel(Plane plane)
    {
        if (tacticalPanel == null)
        {
            CreateTacticalPanel();
        }

        if (systemsText != null)
        {
            string flags = string.Empty;
            if (plane.IsAfterburner)
            {
                flags += " AB";
            }
            if (plane.AirbrakeDeployed)
            {
                flags += " BRK";
            }
            if (plane.EngineIntegrity01 < 0.82f)
            {
                flags += " ENG";
            }
            if (plane.ControlIntegrity01 < 0.82f)
            {
                flags += " CTRL";
            }

            systemsText.text = Mathf.RoundToInt(plane.CurrentSpeedKph) + " KM/H  " + Mathf.RoundToInt(plane.transform.position.y) + " M  G " + plane.GLoad.ToString("0.0") + "  AOA " + Mathf.RoundToInt(plane.AngleOfAttack) + flags;
        }

        SetBar(healthFill, healthFillImage, plane.Health01, plane.Health01 < 0.35f ? Danger : Line);
        SetBar(throttleFill, throttleFillImage, plane.Throttle01, plane.IsAfterburner ? Danger : Amber);
        SetBar(energyFill, energyFillImage, plane.Energy01, plane.Energy01 < 0.28f ? Danger : Line);
        SetBar(lockFill, lockFillImage, misslePod != null ? misslePod.LockProgress : 0f, misslePod != null && misslePod.HasLock ? Danger : Line);

        if (weaponsText != null)
        {
            string gun = gunPod == null ? "GUN --" : "GUN " + gunPod.CurrentAmmo + "/" + gunPod.ReserveAmmo + (gunPod.IsReloading ? " RLD" : string.Empty);
            string missile = misslePod == null ? "MSL --" : "MSL " + misslePod.CurrentAmmo + (misslePod.IsReloading ? " RLD" : string.Empty);
            string chaff = chaffController == null ? "CHF --" : "CHF " + chaffController.CurrentCharges + "/" + chaffController.MaxCharges + (chaffController.IsReady ? string.Empty : " " + Mathf.RoundToInt(chaffController.Cooldown01 * 100f) + "%");
            weaponsText.text = gun + "   " + missile + "   " + chaff + "   SCORE " + plane.score;
        }

        UpdateTargetText(plane);
    }

    private void UpdateTargetText(Plane plane)
    {
        if (targetText == null)
        {
            return;
        }

        EnemyMissleController incoming = GetNearestIncomingMissile(plane, out float missileDistance, out float missileClosing);
        if (incoming != null)
        {
            Color flash = Color.Lerp(Amber, Danger, Mathf.PingPong(Time.time * 5f, 1f));
            SetTargetMessage("MISSILE " + Mathf.RoundToInt(missileDistance) + "M | " + Mathf.RoundToInt(Mathf.Max(0f, missileClosing)) + "M/S | V CHAFF", flash);
            return;
        }

        if (CombatFeedback.HasMessage)
        {
            SetTargetMessage(CombatFeedback.Message, CombatFeedback.Color);
            return;
        }

        bool hasTarget = misslePod != null && misslePod.LockedCandidate != null;
        if (!hasTarget)
        {
            if (plane.transform.position.y < 65f)
            {
                SetTargetMessage("TERRAIN - PULL UP", Danger);
            }
            else if (plane.IsOverspeeding)
            {
                SetTargetMessage("OVERSPEED - BRAKE", Danger);
            }
            else if (plane.IsStalling)
            {
                SetTargetMessage("STALL - LOWER NOSE", Danger);
            }
            else if (plane.AirbrakeDeployed)
            {
                SetTargetMessage("AIRBRAKE", Amber);
            }
            else
            {
                SetTargetMessage(string.Empty, Amber);
            }
            return;
        }

        GameObject target = misslePod.LockedCandidate;
        Vector3 toTarget = target.transform.position - plane.transform.position;
        Vector3 relativeVelocity = CombatMath.GetVelocity(target) - (plane.Rigidbody == null ? Vector3.zero : plane.Rigidbody.velocity);
        float range = toTarget.magnitude;
        float closing = CombatMath.ClosingSpeed(toTarget, relativeVelocity);
        string closure = closing >= 0f ? "CLS " : "OPN ";
        string lockState = misslePod.HasLock ? "LOCK FIRE" : "LOCK " + Mathf.RoundToInt(misslePod.LockProgress * 100f) + "%";
        SetTargetMessage(lockState + " | R " + Mathf.RoundToInt(range) + "M | " + closure + Mathf.Abs(Mathf.RoundToInt(closing)) + "M/S", misslePod.HasLock ? Danger : Amber);
    }

    private EnemyMissleController GetNearestIncomingMissile(Plane plane, out float distance, out float closing)
    {
        distance = 0f;
        closing = 0f;
        EnemyMissleController nearest = null;
        float nearestDistance = float.MaxValue;
        EnemyMissleController[] missiles = FindObjectsOfType<EnemyMissleController>();

        foreach (EnemyMissleController missile in missiles)
        {
            if (missile == null || missile.target != plane.gameObject)
            {
                continue;
            }

            Vector3 toMissile = missile.transform.position - plane.transform.position;
            float missileDistance = toMissile.magnitude;
            if (missileDistance < nearestDistance)
            {
                Vector3 relativeVelocity = CombatMath.GetVelocity(missile.gameObject) - (plane.Rigidbody == null ? Vector3.zero : plane.Rigidbody.velocity);
                nearest = missile;
                nearestDistance = missileDistance;
                distance = missileDistance;
                closing = CombatMath.ClosingSpeed(toMissile, relativeVelocity);
            }
        }

        return nearest;
    }

    private void SetTargetMessage(string message, Color color)
    {
        bool visible = !string.IsNullOrEmpty(message);
        if (targetPill != null)
        {
            targetPill.gameObject.SetActive(visible);
        }

        if (targetPillImage != null)
        {
            bool dangerColor = color.r > 0.8f && color.g < 0.35f;
            targetPillImage.color = dangerColor ? new Color(0.14f, 0.02f, 0.015f, 0.88f) : PanelStrong;
        }

        if (targetText != null)
        {
            targetText.text = message;
            targetText.color = color;
        }
    }

    private void SetBar(RectTransform fill, Image image, float value, Color color)
    {
        if (fill == null)
        {
            return;
        }

        fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        if (image != null)
        {
            image.color = color;
        }
    }

    private void UpdateGraphics(MouseFlightController controller)
    {
        SetScreenPosition(boresight, controller.BoresightPos);
        SetScreenPosition(radarsight, controller.BoresightPos);
        SetScreenPosition(mousePos, controller.MouseAimPos);
    }

    private void SetScreenPosition(RectTransform element, Vector3 worldPosition)
    {
        if (element == null)
        {
            return;
        }

        Vector3 screenPosition = playerCam.WorldToScreenPoint(worldPosition);
        element.position = screenPosition;
        element.gameObject.SetActive(screenPosition.z > 1f);
    }

    private RectTransform CreateBlock(Transform parent, string name, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return obj.GetComponent<RectTransform>();
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string value, float size, Color color, TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = value;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 8f;
        tmp.fontSizeMax = size;
        return tmp;
    }

    private void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
    }

    public void SetReferenceMouseFlight(MouseFlightController controller)
    {
        mouseFlight = controller;
        playerCam = mouseFlight != null ? mouseFlight.GetComponentInChildren<Camera>() : null;
    }
}