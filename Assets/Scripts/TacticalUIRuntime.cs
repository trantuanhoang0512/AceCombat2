using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TacticalUIRuntime : MonoBehaviour
{
    private static bool installed;

    private bool cursorReleased;
    private int cursorSceneIndex = int.MinValue;

    private static readonly Color Panel = new Color(0.035f, 0.047f, 0.055f, 0.86f);
    private static readonly Color PanelSoft = new Color(0.06f, 0.075f, 0.08f, 0.72f);
    private static readonly Color Line = new Color(0.18f, 0.78f, 0.82f, 0.9f);
    private static readonly Color Amber = new Color(1f, 0.64f, 0.18f, 1f);
    private static readonly Color Text = new Color(0.88f, 0.96f, 0.96f, 1f);
    private static readonly Color Muted = new Color(0.55f, 0.68f, 0.7f, 1f);

    private static readonly string[] NonGameplayOverlayNames =
    {
        "TacticalTopBar",
        "TacticalTopAccent",
        "TacticalSceneTitle",
        "TacticalSceneSubtitle",
        "TacticalCommandPanel",
        "TacticalBriefingPanel",
        "TacticalDebriefPanel"
    };

    private static readonly string[] AllOverlayNames =
    {
        "TacticalBackdrop",
        "TacticalBottomVignette",
        "TacticalTopBar",
        "TacticalTopAccent",
        "TacticalSceneTitle",
        "TacticalSceneSubtitle",
        "TacticalCommandPanel",
        "TacticalBriefingPanel",
        "TacticalDebriefPanel"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (installed)
        {
            return;
        }

        installed = true;
        GameObject obj = new GameObject("TacticalUIRuntime");
        DontDestroyOnLoad(obj);
        obj.AddComponent<TacticalUIRuntime>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        ResetCursorForScene(SceneManager.GetActiveScene());
        StartCoroutine(ApplyAfterFrame(SceneManager.GetActiveScene()));
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        ApplyCursorState(true);
    }

    private void Update()
    {
        UpdateGameplayCursor();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResetCursorForScene(scene);
        StartCoroutine(ApplyAfterFrame(scene));
    }

    private IEnumerator ApplyAfterFrame(Scene scene)
    {
        yield return null;
        yield return null;
        StyleScene(scene);
    }

    private void StyleScene(Scene scene)
    {
        Canvas[] canvases = FindObjectsOfType<Canvas>(true);
        Canvas primaryCanvas = FindPrimaryCanvas(canvases, scene);

        foreach (Canvas canvas in canvases)
        {
            if (!canvas.gameObject.scene.IsValid() || canvas.gameObject.scene != scene)
            {
                continue;
            }

            if (canvas == primaryCanvas)
            {
                EnsureOverlay(canvas, scene);
            }
            else
            {
                RemoveGeneratedOverlay(canvas.transform);
            }

            StyleTexts(canvas);
            StyleButtons(canvas);
            StyleSliders(canvas);
            StylePanels(canvas);

            if (canvas == primaryCanvas)
            {
                LayoutScene(canvas, scene.buildIndex);
            }
        }
    }

    private Canvas FindPrimaryCanvas(Canvas[] canvases, Scene scene)
    {
        Canvas best = null;
        float bestScore = float.MinValue;

        foreach (Canvas canvas in canvases)
        {
            if (!canvas.gameObject.scene.IsValid() || canvas.gameObject.scene != scene)
            {
                continue;
            }

            RectTransform rect = canvas.transform as RectTransform;
            float area = rect == null ? 0f : Mathf.Abs(rect.rect.width * rect.rect.height);
            float score = area;

            if (canvas.isRootCanvas)
            {
                score += 1000000f;
            }

            if (canvas.name == "Menu" || canvas.name == "Canvas")
            {
                score += 10000000f;
            }

            if (score > bestScore)
            {
                best = canvas;
                bestScore = score;
            }
        }

        return best;
    }

    private void EnsureOverlay(Canvas canvas, Scene scene)
    {
        bool gameplay = IsGameplay(scene.buildIndex);

        EnsureBlock(canvas.transform, "TacticalBackdrop", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
            gameplay ? new Color(0f, 0f, 0f, 0.035f) : new Color(0.005f, 0.012f, 0.016f, 0.55f), 0);

        if (gameplay)
        {
            RemoveNamed(canvas.transform, NonGameplayOverlayNames);
            EnsureBlock(canvas.transform, "TacticalBottomVignette", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 28f), new Color(0f, 0f, 0f, 0.14f), 1);
            return;
        }

        RemoveNamed(canvas.transform, "TacticalBottomVignette");

        EnsureBlock(canvas.transform, "TacticalTopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 76f), Panel, 1);
        RectTransform accent = EnsureBlock(canvas.transform, "TacticalTopAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 3f), Line, 2);
        accent.anchoredPosition = new Vector2(0f, -76f);

        TextMeshProUGUI title = EnsureText(canvas.transform, "TacticalSceneTitle", SceneTitle(scene.buildIndex), 30f, Text, TextAlignmentOptions.Left, 3);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -12f), new Vector2(620f, 42f));
        title.fontStyle = FontStyles.Bold;

        TextMeshProUGUI subtitle = EnsureText(canvas.transform, "TacticalSceneSubtitle", SceneSubtitle(scene.buildIndex), 15f, Muted, TextAlignmentOptions.Left, 4);
        SetRect(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -48f), new Vector2(760f, 22f));

        RectTransform panel = EnsureBlock(canvas.transform, "TacticalCommandPanel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(270f, -10f), new Vector2(430f, 452f), PanelSoft, 3);
        EnsureBlock(panel, "TacticalPanelAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 3f), Amber, 0);

        if (scene.buildIndex == SceneIndexes.Introduction)
        {
            EnsureBlock(canvas.transform, "TacticalBriefingPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(190f, -20f), new Vector2(770f, 390f), PanelSoft, 4);
        }
        else
        {
            RemoveNamed(canvas.transform, "TacticalBriefingPanel");
        }

        if (scene.buildIndex == SceneIndexes.EndGame)
        {
            EnsureBlock(canvas.transform, "TacticalDebriefPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(120f, -28f), new Vector2(760f, 330f), PanelSoft, 4);
        }
        else
        {
            RemoveNamed(canvas.transform, "TacticalDebriefPanel");
        }
    }

    private void StyleTexts(Canvas canvas)
    {
        TextMeshProUGUI[] texts = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI tmp in texts)
        {
            if (tmp.name.StartsWith("Tactical"))
            {
                continue;
            }

            tmp.color = Text;
            tmp.raycastTarget = false;
            tmp.enableWordWrapping = true;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 11f;
            tmp.fontSizeMax = Mathf.Clamp(tmp.fontSize <= 0f ? 24f : tmp.fontSize, 16f, 32f);
            tmp.characterSpacing = 0f;

            if (!string.IsNullOrEmpty(tmp.text) && tmp.text.Length <= 24)
            {
                tmp.fontStyle = FontStyles.Bold;
            }

            Shadow shadow = EnsureComponent<Shadow>(tmp.gameObject);
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }

    private void StyleButtons(Canvas canvas)
    {
        Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            Image image = button.GetComponent<Image>();
            if (image == null)
            {
                image = button.gameObject.AddComponent<Image>();
            }

            image.color = new Color(0.08f, 0.105f, 0.11f, 0.94f);
            image.raycastTarget = true;

            Outline outline = EnsureComponent<Outline>(button.gameObject);
            outline.effectColor = new Color(0.2f, 0.78f, 0.82f, 0.72f);
            outline.effectDistance = new Vector2(1.3f, -1.3f);

            Shadow shadow = EnsureComponent<Shadow>(button.gameObject);
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(3f, -3f);

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.08f, 0.105f, 0.11f, 1f);
            colors.highlightedColor = new Color(0.18f, 0.26f, 0.27f, 1f);
            colors.pressedColor = new Color(0.85f, 0.46f, 0.08f, 1f);
            colors.selectedColor = new Color(0.15f, 0.22f, 0.23f, 1f);
            colors.disabledColor = new Color(0.08f, 0.08f, 0.08f, 0.45f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;

            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null)
            {
                label = CreateText(button.transform, "TacticalButtonLabel", LabelFromName(button.name), 18f, Text, TextAlignmentOptions.Center);
            }
            else if (string.IsNullOrWhiteSpace(label.text))
            {
                label.text = LabelFromName(button.name);
            }

            StretchToParent(label.rectTransform, 12f, 4f);
            label.text = label.text.Trim().ToUpperInvariant();
            label.color = Text;
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 0f;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.enableWordWrapping = false;
            label.fontSizeMin = 9f;
            label.fontSizeMax = 18f;
        }
    }

    private void StyleSliders(Canvas canvas)
    {
        Slider[] sliders = canvas.GetComponentsInChildren<Slider>(true);
        foreach (Slider slider in sliders)
        {
            Image[] images = slider.GetComponentsInChildren<Image>(true);
            foreach (Image image in images)
            {
                string lower = image.name.ToLowerInvariant();
                if (lower.Contains("fill"))
                {
                    image.color = Line;
                }
                else if (lower.Contains("handle"))
                {
                    image.color = Amber;
                }
                else
                {
                    image.color = new Color(0.045f, 0.055f, 0.06f, 0.86f);
                }
            }
        }
    }

    private void StylePanels(Canvas canvas)
    {
        Image[] images = canvas.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image.name.StartsWith("Tactical") || image.GetComponentInParent<Button>() != null || image.GetComponentInParent<Slider>() != null)
            {
                continue;
            }

            string lower = image.name.ToLowerInvariant();
            if (lower.Contains("background") || lower.Contains("settings") || lower.Contains("menu"))
            {
                image.color = PanelSoft;
                image.raycastTarget = false;
            }
        }
    }

    private void LayoutScene(Canvas canvas, int buildIndex)
    {
        switch (buildIndex)
        {
            case SceneIndexes.Menu:
                LayoutMenu(canvas);
                break;
            case SceneIndexes.Introduction:
                LayoutBriefing(canvas);
                break;
            case SceneIndexes.EndGame:
                LayoutEndGame(canvas);
                break;
            case SceneIndexes.Tutorial:
                LayoutTutorial(canvas);
                break;
        }
    }

    private void LayoutMenu(Canvas canvas)
    {
        RectTransform commandPanel = FindRect(canvas, "TacticalCommandPanel");
        if (commandPanel != null)
        {
            SetRect(commandPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(278f, -14f), new Vector2(430f, 452f));
        }

        PlaceNamed(canvas, "PlayGame", new Vector2(0f, 0.5f), new Vector2(278f, 118f), new Vector2(330f, 56f));
        PlaceNamed(canvas, "Introduction", new Vector2(0f, 0.5f), new Vector2(278f, 50f), new Vector2(330f, 56f));
        PlaceNamed(canvas, "Settings", new Vector2(0f, 0.5f), new Vector2(278f, -18f), new Vector2(330f, 56f));
        PlaceNamed(canvas, "QuitGame", new Vector2(0f, 0.5f), new Vector2(278f, -164f), new Vector2(330f, 56f));

        RectTransform settingsSound = FindRect(canvas, "SettingsSound");
        if (settingsSound != null)
        {
            SetRect(settingsSound, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300f, -44f), new Vector2(420f, 236f));

            PlaceChild(settingsSound, "MusicBtn", new Vector2(0.5f, 1f), new Vector2(-110f, -70f), new Vector2(140f, 44f));
            PlaceChild(settingsSound, "SFXBtn", new Vector2(0.5f, 1f), new Vector2(-110f, -132f), new Vector2(140f, 44f));

            Slider[] sliders = settingsSound.GetComponentsInChildren<Slider>(true);
            for (int i = 0; i < sliders.Length; i++)
            {
                float y = i == 0 ? -70f : -132f;
                SetRect(sliders[i].GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(92f, y), new Vector2(220f, 24f));
            }
        }

        TextMeshProUGUI logo = FindText(canvas, "Ace");
        if (logo != null)
        {
            SetTextBlock(logo, new Vector2(1f, 1f), new Vector2(-310f, -146f), new Vector2(520f, 82f), 28f, 54f, TextAlignmentOptions.Right);
        }
    }

    private void LayoutBriefing(Canvas canvas)
    {
        PlaceNamed(canvas, "BackToMenu", new Vector2(0f, 0.5f), new Vector2(278f, -166f), new Vector2(330f, 56f));

        TextMeshProUGUI body = FindLongestBodyText(canvas);
        if (body != null)
        {
            SetTextBlock(body, new Vector2(0.5f, 0.5f), new Vector2(190f, -16f), new Vector2(700f, 320f), 15f, 24f, TextAlignmentOptions.TopLeft);
        }
    }

    private void LayoutEndGame(Canvas canvas)
    {
        TextMeshProUGUI score = FindText(canvas, "Score");
        if (score != null)
        {
            SetTextBlock(score, new Vector2(0.5f, 0.5f), new Vector2(120f, 40f), new Vector2(700f, 170f), 20f, 34f, TextAlignmentOptions.Center);
            score.fontStyle = FontStyles.Bold;
        }

        PlaceNamed(canvas, "BackToMenu", new Vector2(0.5f, 0.5f), new Vector2(120f, -154f), new Vector2(340f, 58f));
    }

    private void LayoutTutorial(Canvas canvas)
    {
        TextMeshProUGUI move = FindText(canvas, "Move");
        if (move != null)
        {
            SetTextBlock(move, new Vector2(1f, 1f), new Vector2(-250f, -112f), new Vector2(420f, 104f), 13f, 19f, TextAlignmentOptions.TopLeft);
        }

        TextMeshProUGUI attack = FindText(canvas, "Attack");
        if (attack != null)
        {
            SetTextBlock(attack, new Vector2(1f, 1f), new Vector2(-250f, -244f), new Vector2(420f, 118f), 13f, 19f, TextAlignmentOptions.TopLeft);
        }

        PlaceNamed(canvas, "ToBattle", new Vector2(1f, 0f), new Vector2(-216f, 76f), new Vector2(300f, 56f));
    }

    private void PlaceNamed(Canvas canvas, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = FindRect(canvas, name);
        if (rect != null)
        {
            SetRect(rect, anchor, anchor, new Vector2(0.5f, 0.5f), position, size);
        }
    }

    private void PlaceChild(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = FindRect(parent, name);
        if (rect != null)
        {
            SetRect(rect, anchor, anchor, new Vector2(0.5f, 0.5f), position, size);
        }
    }

    private void SetTextBlock(TextMeshProUGUI tmp, Vector2 anchor, Vector2 position, Vector2 size, float minSize, float maxSize, TextAlignmentOptions alignment)
    {
        SetRect(tmp.rectTransform, anchor, anchor, new Vector2(0.5f, 0.5f), position, size);
        tmp.alignment = alignment;
        tmp.enableWordWrapping = true;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = minSize;
        tmp.fontSizeMax = maxSize;
        tmp.characterSpacing = 0f;
        tmp.raycastTarget = false;
    }

    private RectTransform EnsureBlock(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color, int siblingIndex)
    {
        RectTransform rect = FindDirectRect(parent, name);
        if (rect == null)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            rect = obj.GetComponent<RectTransform>();
        }

        SetRect(rect, anchorMin, anchorMax, pivot, position, size);
        Image image = rect.GetComponent<Image>();
        if (image == null)
        {
            image = rect.gameObject.AddComponent<Image>();
        }

        image.color = color;
        image.raycastTarget = false;
        rect.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));
        return rect;
    }

    private TextMeshProUGUI EnsureText(Transform parent, string name, string value, float size, Color color, TextAlignmentOptions alignment, int siblingIndex)
    {
        TextMeshProUGUI tmp = null;
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            tmp = existing.GetComponent<TextMeshProUGUI>();
        }

        if (tmp == null)
        {
            tmp = CreateText(parent, name, value, size, color, alignment);
        }

        tmp.text = value;
        tmp.fontSize = size;
        tmp.fontSizeMax = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.characterSpacing = 0f;
        tmp.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));
        return tmp;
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
        tmp.enableWordWrapping = true;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 9f;
        tmp.fontSizeMax = size;
        tmp.characterSpacing = 0f;
        return tmp;
    }

    private void StretchToParent(RectTransform rect, float horizontalPadding, float verticalPadding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(horizontalPadding, verticalPadding);
        rect.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
    }

    private void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private RectTransform FindRect(Canvas canvas, string name)
    {
        return FindRect(canvas.transform, name);
    }

    private RectTransform FindRect(Transform root, string name)
    {
        RectTransform[] rects = root.GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform rect in rects)
        {
            if (rect.name == name)
            {
                return rect;
            }
        }

        return null;
    }

    private RectTransform FindDirectRect(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        return child == null ? null : child.GetComponent<RectTransform>();
    }

    private TextMeshProUGUI FindText(Canvas canvas, string name)
    {
        TextMeshProUGUI[] texts = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI tmp in texts)
        {
            if (tmp.name == name)
            {
                return tmp;
            }
        }

        return null;
    }

    private TextMeshProUGUI FindLongestBodyText(Canvas canvas)
    {
        TextMeshProUGUI best = null;
        int bestLength = 0;
        TextMeshProUGUI[] texts = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);

        foreach (TextMeshProUGUI tmp in texts)
        {
            if (tmp.name.StartsWith("Tactical") || tmp.GetComponentInParent<Button>() != null || string.IsNullOrEmpty(tmp.text))
            {
                continue;
            }

            if (tmp.text.Length > bestLength)
            {
                best = tmp;
                bestLength = tmp.text.Length;
            }
        }

        return bestLength >= 80 ? best : null;
    }

    private void RemoveGeneratedOverlay(Transform parent)
    {
        RemoveNamed(parent, AllOverlayNames);
    }

    private void RemoveNamed(Transform parent, params string[] names)
    {
        foreach (string name in names)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                Destroy(child.gameObject);
            }
        }
    }

    private T EnsureComponent<T>(GameObject obj) where T : Component
    {
        T component = obj.GetComponent<T>();
        return component != null ? component : obj.AddComponent<T>();
    }

    private void UpdateGameplayCursor()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex != cursorSceneIndex)
        {
            ResetCursorForScene(scene);
        }

        bool combatScene = IsCombatScene(scene.buildIndex);
        if (!combatScene)
        {
            if (!cursorReleased || Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                cursorReleased = true;
                ApplyCursorState(true);
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            cursorReleased = !cursorReleased;
        }

        ApplyCursorState(cursorReleased);
    }

    private void ResetCursorForScene(Scene scene)
    {
        cursorSceneIndex = scene.buildIndex;
        cursorReleased = !IsCombatScene(scene.buildIndex);
        ApplyCursorState(cursorReleased);
    }

    private void ApplyCursorState(bool released)
    {
        Cursor.visible = released;
        Cursor.lockState = released ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private bool IsCombatScene(int buildIndex)
    {
        return buildIndex == SceneIndexes.Game1 ||
               buildIndex == SceneIndexes.Game2 ||
               buildIndex == SceneIndexes.Game3 ||
               buildIndex == SceneIndexes.Game4;
    }
    private bool IsGameplay(int buildIndex)
    {
        return buildIndex == SceneIndexes.Game1 ||
               buildIndex == SceneIndexes.Game2 ||
               buildIndex == SceneIndexes.Game3 ||
               buildIndex == SceneIndexes.Game4 ||
               buildIndex == SceneIndexes.Tutorial;
    }

    private string SceneTitle(int buildIndex)
    {
        switch (buildIndex)
        {
            case SceneIndexes.Menu:
                return "ACE AIR COMBAT";
            case SceneIndexes.Introduction:
                return "AIRCRAFT BRIEFING";
            case SceneIndexes.EndGame:
                return "MISSION RESULT";
            default:
                return "COMBAT SORTIE";
        }
    }

    private string SceneSubtitle(int buildIndex)
    {
        switch (buildIndex)
        {
            case SceneIndexes.Menu:
                return "Hangar command interface / select sortie, briefing, audio";
            case SceneIndexes.Introduction:
                return "Aircraft systems overview and mission context";
            case SceneIndexes.EndGame:
                return "Debrief, score and aircraft status";
            default:
                return "Maintain energy, acquire lock, fire within range";
        }
    }

    private string LabelFromName(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
        {
            return "COMMAND";
        }

        switch (objectName)
        {
            case "PlayGame": return "Deploy";
            case "Introduction": return "Briefing";
            case "Settings": return "Systems";
            case "QuitGame": return "Exit";
            case "BackToMenu": return "Return To Hangar";
            case "ToBattle": return "Start Sortie";
            case "MusicBtn": return "Music";
            case "SFXBtn": return "SFX";
        }

        string result = objectName[0].ToString();
        for (int i = 1; i < objectName.Length; i++)
        {
            char current = objectName[i];
            char previous = objectName[i - 1];
            if (char.IsUpper(current) && !char.IsWhiteSpace(previous))
            {
                result += " ";
            }
            result += current;
        }

        return result;
    }
}