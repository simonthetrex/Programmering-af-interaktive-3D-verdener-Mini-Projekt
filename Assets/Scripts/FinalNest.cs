using System.Collections;
using System.Collections.Generic;
using System.Text;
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
/// The final nest.
///  - Player nears the nest before the T-Rex is dead: "Kill the mother first."
///  - After the T-Rex is dead, touching an egg destroys it.
///  - When the last egg is gone: stop the timer, slow down, fade to black,
///    "THE END", the player's time, the scoreboard, and "Restart?".
///
/// Put this on an empty GameObject at the center of the nest, assign the eggs,
/// the player, and the player scripts to disable. All UI is built from code.
/// </summary>
public class FinalNest : MonoBehaviour
{
    private class Egg
    {
        public GameObject go;
        public Collider col;
    }

    [Header("References")]
    [Tooltip("The player's transform. If empty, the object tagged 'Player' is used.")]
    public Transform player;
    [Tooltip("Every egg in the nest. Each needs a collider (it doesn't need to be a trigger).")]
    public GameObject[] eggs;

    [Header("Distances")]
    [Tooltip("How close to the nest center the player gets before messages show.")]
    public float warningRadius = 12f;
    [Tooltip("How close the player must be to an egg to destroy it.")]
    public float touchDistance = 1.5f;

    [Header("Messages")]
    public string warningText = "Kill the mother first.";
    public string hintText = "Destroy the eggs.";

    [Header("Ending")]
    public string theEndTitle = "THE END";
    [Tooltip("Scene loaded by the Restart? button (the first level).")]
    public string restartLevelName = "Level1";
    [Tooltip("Scene loaded by the Main Menu button.")]
    public string mainMenuSceneName = "MainMenu";
    public float slowDownDuration = 1.2f;
    public float fadeDuration = 1.5f;

    [Header("Player scripts to disable at the end")]
    [Tooltip("Player controller, camera look and weapon input scripts.")]
    public MonoBehaviour[] disableOnEnd;

    [Header("Optional Effects")]
    public AudioClip eggBreakClip;
    public GameObject eggBreakEffectPrefab;
    public AudioSource endMusic;
    [Tooltip("Leave empty to use TextMeshPro's default font.")]
    public TMP_FontAsset font;

    // runtime
    private readonly List<Egg> remaining = new List<Egg>();
    private bool ended;
    private float messageUntil;
    private float lockedMessageUntil;

    private CanvasGroup messageGroup;
    private TextMeshProUGUI messageText;
    private UIImage fadeImage;
    private CanvasGroup endGroup;
    private CanvasGroup detailsGroup;
    private TextMeshProUGUI timeText;
    private TextMeshProUGUI newBestText;
    private TextMeshProUGUI boardText;

    private void Awake()
    {
        BuildUI();
    }

    private void Start()
    {
        // If you start straight in the level (not via the main menu), still time the run
        if (!RunTimer.HasStarted)
            RunTimer.Begin();

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        foreach (GameObject go in eggs)
        {
            if (go == null) continue;
            Egg e = new Egg();
            e.go = go;
            e.col = go.GetComponentInChildren<Collider>();
            remaining.Add(e);
        }

        if (remaining.Count == 0)
            Debug.LogWarning("FinalNest: no eggs assigned.");
        if (player == null)
            Debug.LogWarning("FinalNest: no player assigned and none tagged 'Player'.");
    }

    private void Update()
    {
        UpdateMessageFade();

        if (ended || player == null)
            return;

        // Nothing happens while paused, frozen, or in slow-motion
        if (Time.timeScale < 0.99f)
            return;

        bool near = Vector3.Distance(player.position, transform.position) <= warningRadius;

        // The mother must die first
        if (!TRexFinalPlea.MotherIsDead)
        {
            if (near)
                ShowMessage(warningText, 0.3f);
            return;
        }

        if (near && Time.unscaledTime >= lockedMessageUntil)
            ShowMessage(hintText, 0.3f);

        bool destroyedAny = false;

        for (int i = remaining.Count - 1; i >= 0; i--)
        {
            Egg egg = remaining[i];

            if (egg.go == null)
            {
                remaining.RemoveAt(i);
                continue;
            }

            if (DistanceToEgg(egg) <= touchDistance)
            {
                DestroyEgg(egg);
                remaining.RemoveAt(i);
                destroyedAny = true;
            }
        }

        if (destroyedAny)
        {
            if (remaining.Count > 0)
            {
                ShowMessage("Egg destroyed. " + remaining.Count + " left.", 2f);
                lockedMessageUntil = Time.unscaledTime + 2f;
            }
            else
            {
                ended = true;
                StartCoroutine(EndSequence());
            }
        }
    }

    // ------------------------------------------------------------------
    // Eggs
    // ------------------------------------------------------------------

    private float DistanceToEgg(Egg egg)
    {
        if (egg.col != null)
            return Mathf.Sqrt(egg.col.bounds.SqrDistance(player.position));

        return Vector3.Distance(player.position, egg.go.transform.position);
    }

    private void DestroyEgg(Egg egg)
    {
        Vector3 pos = egg.go.transform.position;

        if (eggBreakClip != null)
            AudioSource.PlayClipAtPoint(eggBreakClip, pos);

        if (eggBreakEffectPrefab != null)
            Instantiate(eggBreakEffectPrefab, pos, Quaternion.identity);

        Destroy(egg.go);
    }

    // ------------------------------------------------------------------
    // The End
    // ------------------------------------------------------------------

    private IEnumerator EndSequence()
    {
        // Stop the clock the moment the last egg breaks
        RunTimer.Stop();
        float finalTime = RunTimer.Elapsed;

        foreach (MonoBehaviour b in disableOnEnd)
            if (b != null) b.enabled = false;

        messageUntil = 0f;

        // Slow to a stop
        float startScale = Time.timeScale;
        float t = 0f;
        while (t < slowDownDuration)
        {
            t += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(startScale, 0f,
                Mathf.SmoothStep(0f, 1f, t / slowDownDuration));
            yield return null;
        }
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Fade to black
        yield return FadeGraphic(fadeImage, 0f, 1f, fadeDuration);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (endMusic != null)
        {
            endMusic.ignoreListenerPause = true;
            endMusic.Play();
        }

        // Save the score and fill in the screen
        int rank = ScoreBoard.Submit(finalTime);
        List<float> board = ScoreBoard.Load();

        timeText.text = "Your time: " + RunTimer.Format(finalTime);
        newBestText.text = rank == 0 ? "NEW BEST TIME!" : "";
        boardText.text = BuildBoardText(board, rank);

        // "THE END" first, then the details
        endGroup.blocksRaycasts = true;
        endGroup.interactable = true;
        yield return FadeGroup(endGroup, 0f, 1f, 1.5f);
        yield return WaitUnscaled(0.8f);

        detailsGroup.blocksRaycasts = true;
        detailsGroup.interactable = true;
        yield return FadeGroup(detailsGroup, 0f, 1f, 1f);
    }

    private static string BuildBoardText(List<float> times, int highlight)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append("<mspace=0.55em>");

        for (int i = 0; i < times.Count; i++)
        {
            string line = (i + 1) + ".  " + RunTimer.Format(times[i]);

            if (i == highlight)
                line = "<color=#FFD94D>" + line + "</color>";

            sb.Append(line);
            if (i < times.Count - 1)
                sb.Append('\n');
        }

        return sb.ToString();
    }

    public void Restart()
    {
        // Fresh run: the clock restarts when the level loads
        RunTimer.Reset();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(restartLevelName);
    }

    public void ReturnToMainMenu()
    {
        RunTimer.Reset();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // ------------------------------------------------------------------
    // On-screen message
    // ------------------------------------------------------------------

    private void ShowMessage(string text, float duration)
    {
        messageText.text = text;
        messageUntil = Time.unscaledTime + duration;
    }

    private void UpdateMessageFade()
    {
        float target = Time.unscaledTime < messageUntil ? 1f : 0f;
        messageGroup.alpha = Mathf.MoveTowards(
            messageGroup.alpha, target, 6f * Time.unscaledDeltaTime);
    }

    // ------------------------------------------------------------------
    // Utilities
    // ------------------------------------------------------------------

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

    // ------------------------------------------------------------------
    // UI construction (all code, no prefab needed)
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        EnsureEventSystem();

        GameObject canvasGO = new GameObject("FinalNestCanvas");
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 960;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        RectTransform root = canvasGO.GetComponent<RectTransform>();

        // ---- Message near the bottom of the screen ----
        messageText = MakeText("Message", root, 58f, TextAlignmentOptions.Center,
            new Color(1f, 0.85f, 0.85f));
        messageText.fontStyle = FontStyles.Bold;
        messageText.outlineColor = new Color32(0, 0, 0, 255);
        messageText.outlineWidth = 0.25f;
        RectTransform mr = messageText.rectTransform;
        mr.anchorMin = mr.anchorMax = mr.pivot = new Vector2(0.5f, 0f);
        mr.sizeDelta = new Vector2(1500f, 100f);
        mr.anchoredPosition = new Vector2(0f, 220f);
        messageGroup = messageText.gameObject.AddComponent<CanvasGroup>();
        messageGroup.alpha = 0f;
        messageGroup.blocksRaycasts = false;
        messageGroup.interactable = false;

        // ---- Fade to black ----
        fadeImage = MakeImage("Fade", root, new Color(0f, 0f, 0f, 0f));
        Stretch(fadeImage.rectTransform);
        fadeImage.raycastTarget = false;

        // ---- End screen ----
        RectTransform end = MakeRect("EndScreen", root);
        Stretch(end);
        endGroup = end.gameObject.AddComponent<CanvasGroup>();
        endGroup.alpha = 0f;
        endGroup.blocksRaycasts = false;
        endGroup.interactable = false;

        TextMeshProUGUI title = MakeText("Title", end, 150f, TextAlignmentOptions.Center, Color.white);
        title.fontStyle = FontStyles.Bold;
        title.text = theEndTitle;
        RectTransform tr = title.rectTransform;
        tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(1600f, 200f);
        tr.anchoredPosition = new Vector2(0f, 380f);

        RectTransform details = MakeRect("Details", end);
        Stretch(details);
        detailsGroup = details.gameObject.AddComponent<CanvasGroup>();
        detailsGroup.alpha = 0f;
        detailsGroup.blocksRaycasts = false;
        detailsGroup.interactable = false;

        timeText = MakeText("Time", details, 58f, TextAlignmentOptions.Center, Color.white);
        RectTransform ti = timeText.rectTransform;
        ti.anchorMin = ti.anchorMax = ti.pivot = new Vector2(0.5f, 0.5f);
        ti.sizeDelta = new Vector2(1400f, 80f);
        ti.anchoredPosition = new Vector2(0f, 240f);

        newBestText = MakeText("NewBest", details, 40f, TextAlignmentOptions.Center,
            new Color(1f, 0.85f, 0.3f));
        newBestText.fontStyle = FontStyles.Bold;
        RectTransform nb = newBestText.rectTransform;
        nb.anchorMin = nb.anchorMax = nb.pivot = new Vector2(0.5f, 0.5f);
        nb.sizeDelta = new Vector2(1000f, 50f);
        nb.anchoredPosition = new Vector2(0f, 170f);

        TextMeshProUGUI header = MakeText("BoardHeader", details, 44f,
            TextAlignmentOptions.Center, new Color(0.7f, 0.7f, 0.7f));
        header.text = "BEST TIMES";
        RectTransform hr = header.rectTransform;
        hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(0.5f, 0.5f);
        hr.sizeDelta = new Vector2(1000f, 60f);
        hr.anchoredPosition = new Vector2(0f, 105f);

        boardText = MakeText("Board", details, 42f, TextAlignmentOptions.Top, Color.white);
        RectTransform br = boardText.rectTransform;
        br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(900f, 300f);
        br.anchoredPosition = new Vector2(0f, -70f);

        UIButton restart = MakeButton("RestartButton", details, "Restart?",
            new Vector2(-300f, -340f));
        restart.onClick.AddListener(Restart);

        UIButton menu = MakeButton("MainMenuButton", details, "Main Menu",
            new Vector2(300f, -340f));
        menu.onClick.AddListener(ReturnToMainMenu);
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
        r.sizeDelta = new Vector2(520f, 110f);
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