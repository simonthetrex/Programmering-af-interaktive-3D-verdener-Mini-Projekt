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
/// Game over screen: time slows to a stop while the screen fades to dark red,
/// then shows "YOU DIED" with Try Again and Main Menu buttons.
///
/// Put this on its OWN empty GameObject in each level (never on the player,
/// since the player may be destroyed on death). Trigger it by calling
/// GameOverScreen.Instance.Show() when the player dies.
/// </summary>
public class GameOverScreen : MonoBehaviour
{
    public static GameOverScreen Instance { get; private set; }

    [Header("Text")]
    public string title = "YOU DIED";
    public string subtitle = "The future is lost.";

    [Header("Scenes")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Timing")]
    [Tooltip("Real-time seconds for the slow-down and red fade before the text appears.")]
    public float slowDownDuration = 1.5f;

    [Header("Behaviour")]
    [Tooltip("Player controller, camera look and weapon input scripts. They get disabled when the screen shows.")]
    public MonoBehaviour[] disableOnGameOver;

    [Header("Optional")]
    public AudioSource gameOverSound;
    [Tooltip("Leave empty to use TextMeshPro's default font.")]
    public TMP_FontAsset font;

    private bool shown;
    private UIImage dimImage;
    private CanvasGroup contentGroup;

    private void Awake()
    {
        Instance = this;
        BuildUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ------------------------------------------------------------------
    // Public API
    // ------------------------------------------------------------------

    /// <summary>Call this when the player dies.</summary>
    public void Show()
    {
        if (shown)
            return;

        shown = true;
        StartCoroutine(Sequence());
    }

    public void TryAgain()
    {
        ResetTimeAndAudio();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        ResetTimeAndAudio();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private static void ResetTimeAndAudio()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // ------------------------------------------------------------------
    // Sequence
    // ------------------------------------------------------------------

    private IEnumerator Sequence()
    {
        foreach (MonoBehaviour b in disableOnGameOver)
            if (b != null) b.enabled = false;

        if (gameOverSound != null)
        {
            gameOverSound.ignoreListenerPause = true;
            gameOverSound.Play();
        }

        // Slow to a stop while fading to dark red
        float startScale = Time.timeScale;
        Color red = new Color(0.25f, 0f, 0f, 1f);
        float t = 0f;
        while (t < slowDownDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / slowDownDuration);
            Time.timeScale = Mathf.Lerp(startScale, 0f, k);
            red.a = Mathf.Lerp(0f, 0.9f, k);
            dimImage.color = red;
            yield return null;
        }

        Time.timeScale = 0f;
        AudioListener.pause = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        contentGroup.blocksRaycasts = true;
        contentGroup.interactable = true;

        t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime;
            contentGroup.alpha = t;
            yield return null;
        }
        contentGroup.alpha = 1f;
    }

    // ------------------------------------------------------------------
    // UI construction (all code, no prefab needed)
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        EnsureEventSystem();

        GameObject canvasGO = new GameObject("GameOverCanvas");
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 950; // above pause menu (900), below T-Rex sequence (1000)

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        RectTransform root = canvasGO.GetComponent<RectTransform>();

        // Red fade layer (doesn't block clicks until the buttons show)
        dimImage = MakeImage("Dim", root, new Color(0.25f, 0f, 0f, 0f));
        Stretch(dimImage.rectTransform);
        dimImage.raycastTarget = false;

        // Content
        RectTransform content = MakeRect("Content", root);
        Stretch(content);
        contentGroup = content.gameObject.AddComponent<CanvasGroup>();
        contentGroup.alpha = 0f;
        contentGroup.blocksRaycasts = false;
        contentGroup.interactable = false;

        TextMeshProUGUI titleText = MakeText("Title", content, 140f,
            TextAlignmentOptions.Center, new Color(0.85f, 0.1f, 0.1f));
        titleText.fontStyle = FontStyles.Bold;
        titleText.text = title;
        RectTransform tr = titleText.rectTransform;
        tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(1600f, 200f);
        tr.anchoredPosition = new Vector2(0f, 220f);

        TextMeshProUGUI sub = MakeText("Subtitle", content, 44f,
            TextAlignmentOptions.Center, new Color(0.85f, 0.85f, 0.85f));
        sub.text = subtitle;
        RectTransform sr = sub.rectTransform;
        sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(0.5f, 0.5f);
        sr.sizeDelta = new Vector2(1400f, 80f);
        sr.anchoredPosition = new Vector2(0f, 90f);

        MakeButton("TryAgainButton", content, "Try Again",
            new Vector2(0f, -60f)).onClick.AddListener(TryAgain);

        MakeButton("MainMenuButton", content, "Main Menu",
            new Vector2(0f, -200f)).onClick.AddListener(ReturnToMainMenu);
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

    private UIButton MakeButton(string name, Transform parent, string labelText, Vector2 position)
    {
        UIImage img = MakeImage(name, parent, new Color(0.1f, 0.1f, 0.12f, 0.95f));
        RectTransform r = img.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(560f, 110f);
        r.anchoredPosition = position;

        UIButton button = img.gameObject.AddComponent<UIButton>();
        button.targetGraphic = img;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.55f, 0.55f);
        colors.pressedColor = new Color(0.7f, 0.3f, 0.3f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        TextMeshProUGUI label = MakeText("Label", r, 46f, TextAlignmentOptions.Center, Color.white);
        label.text = labelText;
        Stretch(label.rectTransform);
        return button;
    }
}