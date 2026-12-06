using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UIImage = UnityEngine.UI.Image;
using UIButton = UnityEngine.UI.Button;

/// <summary>
/// Plays when the T-Rex reaches 0 health:
///   slow motion -> full pause -> fade to black -> visual novel -> choice -> ending.
/// Sparing the T-Rex gets the player eaten. Killing her is the win.
///
/// Put this on its OWN GameObject in the scene (NOT on the T-Rex, in case the
/// T-Rex gets destroyed when it dies), then drag it into TRexBossAI > Final Plea.
/// All UI is built from code, so there is nothing else to set up.
/// </summary>
public class TRexFinalPlea : MonoBehaviour
{
    [Serializable]
    public class Line
    {
        public string speaker;              // leave empty for narration
        [TextArea(2, 4)] public string text;

        public Line(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }
    }

    // near the top of the class
    public static bool MotherIsDead { get; private set; }

    private void Awake()
    {
        MotherIsDead = false;
    }

    [Header("Timing")]
    public float slowDownDuration = 2f;
    public float fadeDuration = 1.5f;
    public float charsPerSecond = 40f;

    [Header("Optional References")]
    [Tooltip("Portrait shown during the visual novel. If empty, only the text box is shown.")]
    public Sprite trexPortrait;
    [Tooltip("Sad / tense music for the plea. Plays while the game is paused.")]
    public AudioSource pleaMusic;
    [Tooltip("Used for the bite sound. Plays while the game is paused.")]
    public AudioSource sfxSource;
    public AudioClip biteClip;
    public AudioClip gunshotClip;
    [Tooltip("Drag your player controller / camera look / weapon scripts here. They get disabled when the sequence starts.")]
    public MonoBehaviour[] disableOnStart;
    [Tooltip("Leave empty to use TextMeshPro's default font.")]
    public TMP_FontAsset font;

    [Header("Names")]
    public string trexName = "T-Rex";
    public string playerName = "You";

    [Header("Dialogue")]
    public Line[] pleaLines = new Line[]
    {
        new Line("", "The giant collapses. Each breath comes slower than the last."),
        new Line("T-Rex", "Wait... please. Look at me."),
        new Line("T-Rex", "Look into my eyes."),
        new Line("T-Rex", "I can smell it on you. Metal, and fear. You are not from here, are you?"),
        new Line("You", "In my time, the birds changed. They turned back into... into you. Billions of them. They almost wiped us out."),
        new Line("T-Rex", "Then your world is a cruel one. Mine is only warm sun, tall ferns, and my babies."),
        new Line("T-Rex", "Those eggs are not weapons. They are my children. I have done nothing but be a mother."),
        new Line("T-Rex", "You are asking me to die for a future I will never see, and never chose."),
        new Line("T-Rex", "Lower your weapon. Let me live. I will take what is left of my nest far away from you. I swear it."),
        new Line("", "Her eyes are wet. The weapon has never felt heavier..."),
    };

    public string spareChoiceText = "Lower your weapon. Spare her.";
    public string killChoiceText = "Pull the trigger. End it.";

    public Line[] spareLines = new Line[]
    {
        new Line("You", "...Go. Take your nest and leave. I'm sorry."),
        new Line("T-Rex", "Thank you... Come closer. Let me see the face of the one who showed me mercy."),
        new Line("", "You step forward. Her eyes are not dying anymore."),
        new Line("T-Rex", "Mercy is a lovely thing. It is also a very good way to be eaten!"),
    };

    public Line[] killLines = new Line[]
    {
        new Line("You", "I'm sorry. I have to."),
        new Line("T-Rex", "Then remember... that I begged."),
        new Line("", "You pull the trigger. The jungle goes silent."),
        new Line("", "One mother is gone. Somewhere in the ferns, her nest is still waiting..."),
    };

    [Header("Endings")]
    public string eatenTitle = "YOU WERE EATEN";
    [TextArea] public string eatenSubtitle = "Mercy has no place in this mission. The future is lost.";
    public string killedTitle = "MISSION COMPLETE";
    [TextArea] public string killedSubtitle = "The T-Rex is dead. Now find the eggs.";
    [Tooltip("ON: show the end card with a restart button. OFF: resume the game after the kill so the player can go destroy the eggs.")]
    public bool showEndCardOnKill = true;

    [Header("Events")]
    public UnityEvent onTRexKilled;
    public UnityEvent onPlayerEaten;

    // runtime
    private bool started;
    private bool advance;
    private int choice = -1;

    private GameObject canvasGO;
    private CanvasGroup contentGroup;
    private CanvasGroup endGroup;
    private UIImage fadeImage;
    private UIImage flashImage;
    private UIImage portraitImage;
    private TextMeshProUGUI nameText;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI indicatorText;
    private TextMeshProUGUI endTitleText;
    private TextMeshProUGUI endSubtitleText;
    private TextMeshProUGUI endButtonLabel;
    private GameObject choiceGroup;
    private TextMeshProUGUI choiceAText;
    private TextMeshProUGUI choiceBText;

    // ------------------------------------------------------------------
    // Public API
    // ------------------------------------------------------------------

    /// <summary>Called by TRexBossAI when the T-Rex's health hits 0.</summary>
    public void Begin()
    {
        if (started)
            return;

        started = true;
        StartCoroutine(Sequence());
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        foreach (MonoBehaviour b in disableOnStart)
            if (b != null) b.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (canvasGO != null)
            Destroy(canvasGO);
    }

    // ------------------------------------------------------------------
    // Main flow
    // ------------------------------------------------------------------

    private IEnumerator Sequence()
    {
        BuildUI();

        foreach (MonoBehaviour b in disableOnStart)
            if (b != null) b.enabled = false;

        // 1. Slow down to a full stop
        float startScale = Time.timeScale;
        float t = 0f;
        while (t < slowDownDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / slowDownDuration);
            Time.timeScale = Mathf.Lerp(startScale, 0f, k);
            yield return null;
        }
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // 2. Fade to black
        yield return FadeGraphic(fadeImage, 0f, 1f, fadeDuration);

        // 3. Switch to "visual novel mode"
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pleaMusic != null)
        {
            pleaMusic.ignoreListenerPause = true;
            pleaMusic.Play();
        }

        contentGroup.blocksRaycasts = true;
        yield return FadeGroup(contentGroup, 0f, 1f, 0.75f);

        // 4. The plea
        yield return PlayLines(pleaLines);

        // 5. The choice
        yield return WaitForChoice(spareChoiceText, killChoiceText);

        if (choice == 0)
            yield return SpareEnding();
        else
            yield return KillEnding();
    }

    private IEnumerator SpareEnding()
    {
        yield return PlayLines(spareLines);
        yield return FadeGroup(contentGroup, 1f, 0f, 0.2f);
        contentGroup.blocksRaycasts = false;

        if (pleaMusic != null) pleaMusic.Stop();
        PlaySfx(biteClip);

        // Red flash, then back to black
        Color red = new Color(0.7f, 0f, 0f, 1f);
        flashImage.color = red;
        yield return WaitUnscaled(0.15f);
        yield return FadeGraphic(flashImage, 1f, 0f, 0.8f);
        yield return WaitUnscaled(0.5f);

        onPlayerEaten.Invoke();

        yield return ShowEndCard(eatenTitle, eatenSubtitle, "Try Again",
            new Color(0.8f, 0.1f, 0.1f), Restart);
    }

    private IEnumerator KillEnding()
    {
        yield return PlayLines(killLines);
        yield return FadeGroup(contentGroup, 1f, 0f, 0.2f);
        contentGroup.blocksRaycasts = false;

        if (pleaMusic != null) pleaMusic.Stop();
        PlaySfx(gunshotClip);
        yield return WaitUnscaled(0.8f);

        MotherIsDead = true;
        onTRexKilled.Invoke();

        if (showEndCardOnKill)
        {
            yield return ShowEndCard(killedTitle, killedSubtitle, "Play Again",
                new Color(0.95f, 0.85f, 0.35f), Restart);
        }
        else
        {
            // Fade back to the game so the player can go smash the eggs
            yield return FadeGraphic(fadeImage, 1f, 0f, fadeDuration);
            ResumeGame();
        }
    }

    // ------------------------------------------------------------------
    // Dialogue helpers
    // ------------------------------------------------------------------

    private IEnumerator PlayLines(Line[] lines)
    {
        foreach (Line line in lines)
            yield return TypeLine(line);
    }

    private IEnumerator TypeLine(Line line)
    {
        bool narration = string.IsNullOrEmpty(line.speaker);

        nameText.text = narration ? "" : line.speaker;
        nameText.color = line.speaker == trexName
            ? new Color(0.95f, 0.35f, 0.3f)
            : new Color(0.55f, 0.8f, 1f);

        bodyText.fontStyle = narration ? FontStyles.Italic : FontStyles.Normal;
        bodyText.color = narration ? new Color(0.75f, 0.75f, 0.75f) : Color.white;
        bodyText.text = line.text;
        bodyText.maxVisibleCharacters = 0;
        indicatorText.gameObject.SetActive(false);

        int total = bodyText.GetParsedText().Length;
        float shown = 0f;
        advance = false;

        // Typewriter (click to skip to the end of the line)
        while (shown < total)
        {
            shown += charsPerSecond * Time.unscaledDeltaTime;
            bodyText.maxVisibleCharacters = Mathf.FloorToInt(shown);

            if (advance)
                break;

            yield return null;
        }

        bodyText.maxVisibleCharacters = 99999;
        advance = false;

        // Wait for click to continue
        indicatorText.gameObject.SetActive(true);
        while (!advance)
            yield return null;

        advance = false;
        indicatorText.gameObject.SetActive(false);
    }

    private IEnumerator WaitForChoice(string a, string b)
    {
        choice = -1;
        choiceAText.text = a;
        choiceBText.text = b;
        choiceGroup.SetActive(true);

        while (choice < 0)
            yield return null;

        choiceGroup.SetActive(false);
        advance = false;
    }

    // ------------------------------------------------------------------
    // End card
    // ------------------------------------------------------------------

    private IEnumerator ShowEndCard(string title, string subtitle, string buttonLabel,
        Color titleColor, UnityAction onButton)
    {
        endTitleText.text = title;
        endTitleText.color = titleColor;
        endSubtitleText.text = subtitle;
        endButtonLabel.text = buttonLabel;

        // Rebuild the button's click so it does what this ending needs
        UIButton button = endButtonLabel.GetComponentInParent<UIButton>();
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(onButton);

        endGroup.blocksRaycasts = true;
        endGroup.interactable = true;
        yield return FadeGroup(endGroup, 0f, 1f, 1f);
    }

    // ------------------------------------------------------------------
    // Small utilities
    // ------------------------------------------------------------------

    private void PlaySfx(AudioClip clip)
    {
        if (sfxSource == null || clip == null)
            return;

        sfxSource.ignoreListenerPause = true;
        sfxSource.PlayOneShot(clip);
    }

    private static IEnumerator WaitUnscaled(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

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

    private void Update()
    {
        if (!started)
            return;

        float t = Time.unscaledTime;

        // Gentle "breathing" on the portrait
        if (portraitImage != null && portraitImage.gameObject.activeSelf)
            portraitImage.rectTransform.localScale = Vector3.one * (1f + 0.012f * Mathf.Sin(t * 1.6f));

        // Pulsing continue arrow
        if (indicatorText != null && indicatorText.gameObject.activeSelf)
            indicatorText.alpha = 0.5f + 0.5f * Mathf.Sin(t * 5f);
    }

    // ------------------------------------------------------------------
    // UI construction (all code, no prefab needed)
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        EnsureEventSystem();

        canvasGO = new GameObject("TRexFinalPleaCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        RectTransform root = canvasGO.GetComponent<RectTransform>();

        // Black fade overlay (covers the game)
        fadeImage = MakeImage("Fade", root, new Color(0f, 0f, 0f, 0f));
        Stretch(fadeImage.rectTransform);
        fadeImage.raycastTarget = false;

        // ---- Visual novel content ----
        RectTransform content = MakeRect("Content", root);
        Stretch(content);
        contentGroup = content.gameObject.AddComponent<CanvasGroup>();
        contentGroup.alpha = 0f;
        contentGroup.blocksRaycasts = false;

        // Portrait
        portraitImage = MakeImage("TRexPortrait", content, Color.white);
        RectTransform pr = portraitImage.rectTransform;
        pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = new Vector2(900f, 700f);
        pr.anchoredPosition = new Vector2(0f, 170f);
        portraitImage.sprite = trexPortrait;
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;
        portraitImage.gameObject.SetActive(trexPortrait != null);

        // Full-screen click catcher (click anywhere to advance)
        UIImage catchImage = MakeImage("ClickCatcher", content, new Color(0f, 0f, 0f, 0f));
        Stretch(catchImage.rectTransform);
        UIButton catcher = catchImage.gameObject.AddComponent<UIButton>();
        catcher.transition = Selectable.Transition.None;
        catcher.onClick.AddListener(() => advance = true);

        // Dialogue panel
        UIImage panel = MakeImage("DialoguePanel", content, new Color(0.04f, 0.04f, 0.06f, 0.92f));
        panel.raycastTarget = false;
        RectTransform pan = panel.rectTransform;
        pan.anchorMin = new Vector2(0f, 0f);
        pan.anchorMax = new Vector2(1f, 0f);
        pan.pivot = new Vector2(0.5f, 0f);
        pan.offsetMin = new Vector2(80f, 50f);
        pan.offsetMax = new Vector2(-80f, 390f);

        nameText = MakeText("SpeakerName", pan, 46f, TextAlignmentOptions.TopLeft, Color.white);
        nameText.fontStyle = FontStyles.Bold;
        RectTransform nr = nameText.rectTransform;
        nr.anchorMin = new Vector2(0f, 1f);
        nr.anchorMax = new Vector2(1f, 1f);
        nr.pivot = new Vector2(0.5f, 1f);
        nr.offsetMin = new Vector2(50f, -95f);
        nr.offsetMax = new Vector2(-50f, -25f);

        bodyText = MakeText("DialogueText", pan, 40f, TextAlignmentOptions.TopLeft, Color.white);
        Stretch(bodyText.rectTransform);
        bodyText.rectTransform.offsetMin = new Vector2(50f, 40f);
        bodyText.rectTransform.offsetMax = new Vector2(-50f, -100f);

        indicatorText = MakeText("ContinueArrow", pan, 40f, TextAlignmentOptions.Center, Color.white);
        RectTransform ir = indicatorText.rectTransform;
        ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(1f, 0f);
        ir.sizeDelta = new Vector2(60f, 60f);
        ir.anchoredPosition = new Vector2(-40f, 20f);
        indicatorText.text = "\u25BC";
        indicatorText.gameObject.SetActive(false);

        // Choice buttons
        RectTransform choices = MakeRect("Choices", content);
        choices.anchorMin = choices.anchorMax = choices.pivot = new Vector2(0.5f, 0.5f);
        choices.sizeDelta = new Vector2(1100f, 300f);
        choices.anchoredPosition = new Vector2(0f, 160f);
        choiceGroup = choices.gameObject;

        UIButton a = MakeButton("SpareButton", choices, new Vector2(1100f, 110f),
            new Vector2(0f, 70f), out choiceAText);
        a.onClick.AddListener(() => choice = 0);

        UIButton b = MakeButton("KillButton", choices, new Vector2(1100f, 110f),
            new Vector2(0f, -70f), out choiceBText);
        b.onClick.AddListener(() => choice = 1);

        choiceGroup.SetActive(false);

        // Red flash (for the bite)
        flashImage = MakeImage("Flash", root, new Color(0.7f, 0f, 0f, 0f));
        Stretch(flashImage.rectTransform);
        flashImage.raycastTarget = false;

        // ---- End card ----
        RectTransform end = MakeRect("EndCard", root);
        Stretch(end);
        endGroup = end.gameObject.AddComponent<CanvasGroup>();
        endGroup.alpha = 0f;
        endGroup.blocksRaycasts = false;
        endGroup.interactable = false;

        endTitleText = MakeText("EndTitle", end, 130f, TextAlignmentOptions.Center, Color.white);
        endTitleText.fontStyle = FontStyles.Bold;
        RectTransform et = endTitleText.rectTransform;
        et.anchorMin = et.anchorMax = et.pivot = new Vector2(0.5f, 0.5f);
        et.sizeDelta = new Vector2(1600f, 180f);
        et.anchoredPosition = new Vector2(0f, 130f);

        endSubtitleText = MakeText("EndSubtitle", end, 42f, TextAlignmentOptions.Center,
            new Color(0.85f, 0.85f, 0.85f));
        RectTransform es = endSubtitleText.rectTransform;
        es.anchorMin = es.anchorMax = es.pivot = new Vector2(0.5f, 0.5f);
        es.sizeDelta = new Vector2(1400f, 140f);
        es.anchoredPosition = new Vector2(0f, -20f);

        MakeButton("EndButton", end, new Vector2(520f, 110f),
            new Vector2(0f, -210f), out endButtonLabel);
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

    private UIButton MakeButton(string name, Transform parent, Vector2 size,
        Vector2 position, out TextMeshProUGUI label)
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
        colors.highlightedColor = new Color(1f, 0.55f, 0.55f);
        colors.pressedColor = new Color(0.7f, 0.3f, 0.3f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        label = MakeText("Label", r, 38f, TextAlignmentOptions.Center, Color.white);
        Stretch(label.rectTransform);
        return button;
    }
}