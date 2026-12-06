using System.Collections.Generic;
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
/// Pause screen: Resume, Restart Level, Main Menu.
/// Press Escape (or P) to open and close it.
///
/// Put this on an empty GameObject in each level (e.g. Level1).
/// All UI is built from code. Add your MainMenu scene to Build Settings.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    /// <summary>Other scripts can check this to ignore input while paused.</summary>
    public static bool IsPaused { get; private set; }

    [Header("Input")]
    public KeyCode pauseKey = KeyCode.Escape;
    public KeyCode altPauseKey = KeyCode.P;

    [Header("Scenes")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Behaviour")]
    [Tooltip("Drag your player controller, camera look and weapon input scripts here. They get disabled while paused.")]
    public MonoBehaviour[] disableWhilePaused;
    [Tooltip("Re-lock and hide the cursor when resuming (normal for an FPS).")]
    public bool lockCursorOnResume = true;

    [Header("Optional")]
    [Tooltip("Leave empty to use TextMeshPro's default font.")]
    public TMP_FontAsset font;

    private GameObject panel;
    private readonly List<MonoBehaviour> disabledByPause = new List<MonoBehaviour>();

    private void Awake()
    {
        IsPaused = false;
        BuildUI();
        panel.SetActive(false);
    }

    private void OnDestroy()
    {
        IsPaused = false;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(pauseKey) && !Input.GetKeyDown(altPauseKey))
            return;

        if (IsPaused)
        {
            Resume();
        }
        // Only allow pausing during normal play. This also stops the pause menu
        // from opening during the T-Rex slow-motion / visual novel sequence.
        else if (Time.timeScale > 0.99f)
        {
            Pause();
        }
    }

    // ------------------------------------------------------------------
    // Actions
    // ------------------------------------------------------------------

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        disabledByPause.Clear();
        foreach (MonoBehaviour b in disableWhilePaused)
        {
            if (b != null && b.enabled)
            {
                b.enabled = false;
                disabledByPause.Add(b);
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        panel.SetActive(true);
    }

    public void Resume()
    {
        panel.SetActive(false);

        foreach (MonoBehaviour b in disabledByPause)
            if (b != null) b.enabled = true;
        disabledByPause.Clear();

        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;

        if (lockCursorOnResume)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void RestartLevel()
    {
        ResetTimeAndAudio();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        ResetTimeAndAudio();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void ResetTimeAndAudio()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;
    }

    // ------------------------------------------------------------------
    // UI construction (all code, no prefab needed)
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        EnsureEventSystem();

        GameObject canvasGO = new GameObject("PauseMenuCanvas");
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900; // below the T-Rex sequence (1000)

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // Dark dim layer (also blocks clicks to anything behind it)
        UIImage dim = MakeImage("Dim", canvasGO.transform, new Color(0f, 0f, 0f, 0.75f));
        Stretch(dim.rectTransform);
        panel = dim.gameObject;

        TextMeshProUGUI title = MakeText("Title", panel.transform, 120f,
            TextAlignmentOptions.Center, Color.white);
        title.fontStyle = FontStyles.Bold;
        title.text = "PAUSED";
        RectTransform tr = title.rectTransform;
        tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(1200f, 160f);
        tr.anchoredPosition = new Vector2(0f, 270f);

        MakeButton("ResumeButton", panel.transform, "Resume",
            new Vector2(0f, 110f)).onClick.AddListener(Resume);

        MakeButton("RestartButton", panel.transform, "Restart Level",
            new Vector2(0f, -30f)).onClick.AddListener(RestartLevel);

        MakeButton("MainMenuButton", panel.transform, "Main Menu",
            new Vector2(0f, -170f)).onClick.AddListener(ReturnToMainMenu);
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
        colors.highlightedColor = new Color(1f, 0.85f, 0.5f);
        colors.pressedColor = new Color(0.7f, 0.55f, 0.25f);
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