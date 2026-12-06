using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UIImage = UnityEngine.UI.Image;
using UIButton = UnityEngine.UI.Button;

/// <summary>
/// Main menu with a New Game button. New Game plays the intro text
/// (click to advance), fades out, then loads the first level.
///
/// Put this on an empty GameObject in a "MainMenu" scene. All UI is built
/// from code. Add both the menu scene and Level1 to File > Build Profiles
/// (Build Settings) > Scenes In Build.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Scene")]
    public string firstLevelName = "Level1";

    [Header("Text")]
    public string gameTitle = "EXTINCTION EVENT";
    public string subtitle = "Destroy the past. Save the future.";
    public float charsPerSecond = 40f;

    [TextArea(2, 5)]
    public string[] introPages = new string[]
    {
        "Humanity's future did not end with a bang. It ended slowly, and then all at once.",
        "Chickens. Pigeons. Gulls. Every bird on Earth began to change, devolving back into the dinosaurs they once were.",
        "They hunted in packs. Within a generation, the cities fell, and the human race was nearly wiped out.",
        "The cause was traced back millions of years, to a single source: a mother T-Rex, and the eggs she lays.",
        "You are the last mission. One way back through time.",
        "Destroy the eggs. Kill the mother. Save the future.",
    };

    [Header("Optional")]
    [Tooltip("Background art for the menu. Leave empty for plain black.")]
    public Sprite backgroundSprite;
    public AudioSource menuMusic;
    [Tooltip("Leave empty to use TextMeshPro's default font.")]
    public TMP_FontAsset font;

    private CanvasGroup menuGroup;
    private CanvasGroup introGroup;
    private UIImage fadeImage;
    private TextMeshProUGUI introText;
    private TextMeshProUGUI continueArrow;

    private bool advance;
    private bool skip;
    private bool starting;

    private void Awake()
    {
        // In case we arrived here from a paused / slowed-down game
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        BuildUI();
        RunTimer.Stop();
    }

    private void Update()
    {
        if (continueArrow != null && continueArrow.gameObject.activeSelf)
            continueArrow.alpha = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
    }

    // ------------------------------------------------------------------
    // Flow
    // ------------------------------------------------------------------

    private void OnNewGame()
    {
        if (starting)
            return;

        starting = true;
        StartCoroutine(IntroSequence());
    }

    private IEnumerator IntroSequence()
    {
        menuGroup.interactable = false;
        menuGroup.blocksRaycasts = false;

        yield return FadeGroup(menuGroup, 1f, 0f, 0.6f);

        introGroup.blocksRaycasts = true;
        introGroup.interactable = true;
        yield return FadeGroup(introGroup, 0f, 1f, 0.6f);

        foreach (string page in introPages)
        {
            if (skip)
                break;

            yield return ShowPage(page);
        }

        // Fade to black, then load the level
        yield return FadeGroup(introGroup, 1f, 0f, 0.6f);
        yield return FadeGraphic(fadeImage, 0f, 1f, 0.8f);

        if (menuMusic != null)
            menuMusic.Stop();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        RunTimer.Begin();
        SceneManager.LoadScene(firstLevelName);
    }

    private IEnumerator ShowPage(string page)
    {
        introText.text = page;
        introText.maxVisibleCharacters = 0;
        continueArrow.gameObject.SetActive(false);

        int total = introText.GetParsedText().Length;
        float shown = 0f;
        advance = false;

        // Typewriter (click to finish the page instantly)
        while (shown < total && !skip)
        {
            shown += charsPerSecond * Time.unscaledDeltaTime;
            introText.maxVisibleCharacters = Mathf.FloorToInt(shown);

            if (advance)
                break;

            yield return null;
        }

        introText.maxVisibleCharacters = 99999;
        advance = false;

        // Wait for a click to continue
        continueArrow.gameObject.SetActive(true);
        while (!advance && !skip)
            yield return null;

        advance = false;
        continueArrow.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Utilities
    // ------------------------------------------------------------------

    private static IEnumerator FadeGraphic(Graphic g, float from, float to, float duration)
    {
        Color c = g.color;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(from, to, t / duration);
            g.color = c;
            yield return null;
        }
        c.a = to;
        g.color = c;
    }

    private static IEnumerator FadeGroup(CanvasGroup g, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        g.alpha = to;
    }

    // ------------------------------------------------------------------
    // UI construction (all code, no prefab needed)
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        EnsureEventSystem();

        GameObject canvasGO = new GameObject("MainMenuCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        RectTransform root = canvasGO.GetComponent<RectTransform>();

        // Background
        UIImage bg = MakeImage("Background", root,
            backgroundSprite != null ? Color.white : new Color(0.03f, 0.03f, 0.04f, 1f));
        Stretch(bg.rectTransform);
        bg.sprite = backgroundSprite;
        bg.raycastTarget = false;

        // ---- Menu ----
        RectTransform menu = MakeRect("Menu", root);
        Stretch(menu);
        menuGroup = menu.gameObject.AddComponent<CanvasGroup>();

        TextMeshProUGUI title = MakeText("Title", menu, 140f, TextAlignmentOptions.Center,
            new Color(0.95f, 0.85f, 0.35f));
        title.fontStyle = FontStyles.Bold;
        title.text = gameTitle;
        RectTransform tr = title.rectTransform;
        tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(1700f, 200f);
        tr.anchoredPosition = new Vector2(0f, 220f);

        TextMeshProUGUI sub = MakeText("Subtitle", menu, 44f, TextAlignmentOptions.Center,
            new Color(0.8f, 0.8f, 0.8f));
        sub.text = subtitle;
        RectTransform sr = sub.rectTransform;
        sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(0.5f, 0.5f);
        sr.sizeDelta = new Vector2(1400f, 80f);
        sr.anchoredPosition = new Vector2(0f, 90f);

        UIButton newGame = MakeButton("NewGameButton", menu, "New Game",
            new Vector2(560f, 120f), new Vector2(0f, -120f), out _);
        newGame.onClick.AddListener(OnNewGame);

        // ---- Intro ----
        RectTransform intro = MakeRect("Intro", root);
        Stretch(intro);
        introGroup = intro.gameObject.AddComponent<CanvasGroup>();
        introGroup.alpha = 0f;
        introGroup.blocksRaycasts = false;
        introGroup.interactable = false;

        // Click anywhere to advance
        UIImage catchImage = MakeImage("ClickCatcher", intro, new Color(0f, 0f, 0f, 0f));
        Stretch(catchImage.rectTransform);
        UIButton catcher = catchImage.gameObject.AddComponent<UIButton>();
        catcher.transition = Selectable.Transition.None;
        catcher.onClick.AddListener(() => advance = true);

        introText = MakeText("IntroText", intro, 52f, TextAlignmentOptions.Center, Color.white);
        RectTransform ir = introText.rectTransform;
        ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0.5f, 0.5f);
        ir.sizeDelta = new Vector2(1400f, 500f);
        ir.anchoredPosition = Vector2.zero;

        continueArrow = MakeText("ContinueArrow", intro, 44f, TextAlignmentOptions.Center, Color.white);
        continueArrow.text = "\u25BC";
        RectTransform ar = continueArrow.rectTransform;
        ar.anchorMin = ar.anchorMax = ar.pivot = new Vector2(0.5f, 0f);
        ar.sizeDelta = new Vector2(80f, 80f);
        ar.anchoredPosition = new Vector2(0f, 90f);
        continueArrow.gameObject.SetActive(false);

        UIButton skipButton = MakeButton("SkipButton", intro, "Skip",
            new Vector2(220f, 80f), Vector2.zero, out TextMeshProUGUI skipLabel);
        skipLabel.fontSize = 32f;
        RectTransform skr = skipButton.GetComponent<RectTransform>();
        skr.anchorMin = skr.anchorMax = skr.pivot = new Vector2(1f, 0f);
        skr.anchoredPosition = new Vector2(-50f, 40f);
        skipButton.onClick.AddListener(() => skip = true);

        // ---- Final fade to black ----
        fadeImage = MakeImage("Fade", root, new Color(0f, 0f, 0f, 0f));
        Stretch(fadeImage.rectTransform);
        fadeImage.raycastTarget = false;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    private RectTransform MakeRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    private UIImage MakeImage(string name, Transform parent, Color color)
    {
        RectTransform r = MakeRect(name, parent);
        UIImage img = r.gameObject.AddComponent<UIImage>();
        img.color = color;
        return img;
    }

    private TextMeshProUGUI MakeText(string name, Transform parent, float size,
        TextAlignmentOptions align, Color color)
    {
        RectTransform r = MakeRect(name, parent);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    private UIButton MakeButton(string name, Transform parent, string labelText,
        Vector2 size, Vector2 position, out TextMeshProUGUI label)
    {
        UIImage img = MakeImage(name, parent, new Color(0.1f, 0.1f, 0.12f, 0.95f));
        RectTransform r = img.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = position;

        UIButton button = img.gameObject.AddComponent<UIButton>();
        button.targetGraphic = img;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.85f, 0.5f);
        colors.pressedColor = new Color(0.7f, 0.55f, 0.25f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        label = MakeText("Label", r, 48f, TextAlignmentOptions.Center, Color.white);
        label.text = labelText;
        Stretch(label.rectTransform);
        return button;
    }
}