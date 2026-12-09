using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Builds the ENTIRE HUD in code when the game starts - no UI setup in the editor.
// Put this on the GameManager object. It creates and hooks up:
//   score + wave messages, player health bar, boss health bar, crosshair, and the title screen.
// Anything you already hooked up by hand is left alone (it only fills empty slots).
// Needs TextMeshPro essentials: Window > TextMeshPro > Import TMP Essential Resources (once).
[DefaultExecutionOrder(-100)]   // runs before GameManager so the title screen works
public class AutoHUD : MonoBehaviour {
    [Header("What to build")]
    public bool scoreAndMessages = true;
    public bool playerHealthBar = true;
    public bool bossHealthBar = true;
    public bool crosshair = true;
    public bool titleScreen = true;

    [Header("Start Menu")]
    public string gameTitle = "STAR STRIKER";
    public string tagline = "One small ship. One BIG problem.";
    [TextArea(2, 6)] public string story =
        "A big enemy ship the size of a city is heading for your homeworld,\nand you're the last fighter left to stop it.";
    [TextArea(2, 6)] public string objective =
        "Survive the escort fleet, wave after wave.\n" +
        "Then chase down the big enemy ship and destroy it before it reaches home.";
    [TextArea(4, 10)] public string controls =
        "WASD / ARROWS   -   Move\n" +
        "MOUSE   -   Aim\n" +
        "LEFT CLICK (hold)   -   Fire\n" +
        "SHIFT / SPACE   -   Dodge slide\n" +
        "R   -   Restart        ESC   -   Quit";
    [TextArea(1, 3)] public string tip =
        "TIP: Enemies only fire once they're on screen. Keep moving - standing still gets you hit.";
    public string startPrompt = "PRESS SPACE TO LAUNCH";

    [Header("Look")]
    public string playerLabel = "HULL";
    public string bossName = "ENEMY MOTHERSHIP";
    public Color accent = new Color(0.3f, 0.85f, 1f);
    public Color menuBackground = new Color(0f, 0f, 0f, 0.85f);   // start menu overlay (alpha = see-through amount)
    public Color bossColor = new Color(1f, 0.25f, 0.2f);

    Sprite whiteSprite, crosshairSprite;
    Transform root;
    TextMeshProUGUI promptText;
    GameObject titlePanelObj;

    void Awake() {
        whiteSprite = MakeSquareSprite();
        crosshairSprite = MakeRingSprite(64, 5, true);
        root = CreateCanvas().transform;

        GameManager gm = FindAnyObjectByType<GameManager>();
        PlayerController pc = FindAnyObjectByType<PlayerController>();
        Boss boss = FindAnyObjectByType<Boss>(FindObjectsInactive.Include);   // the boss starts hidden

        // Score (top-left) + big center message
        if (scoreAndMessages && gm) {
            if (!gm.scoreText)
                gm.scoreText = MakeText("ScoreText", root, "Score: 0", 30, TextAlignmentOptions.TopLeft,
                                        new Vector2(0, 1), new Vector2(30, -20), new Vector2(500, 45));
            if (!gm.messageText)
                gm.messageText = MakeText("MessageText", root, "", 54, TextAlignmentOptions.Center,
                                          new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1400, 320));
        }

        // Player health bar (top-left, under the score) - tracks the object tagged "Player"
        if (playerHealthBar) {
            GameObject playerObj = GameObject.FindWithTag("Player");
            Health ph = playerObj ? playerObj.GetComponent<Health>() : null;
            if (!ph && pc) ph = pc.GetComponent<Health>();
            if (ph) Debug.Log("AutoHUD: player health bar is tracking '" + ph.gameObject.name + "' (Max HP " + ph.maxHP + ")");
            else Debug.LogWarning("AutoHUD: no Health found on the object tagged Player - no player health bar.");
            if (ph) {
                HealthBar bar = MakeBar("PlayerHealthBar", new Vector2(0, 1), new Vector2(30, -85),
                                        new Vector2(320, 22), Color.green, playerLabel);
                bar.target = ph;
                bar.trackPlayer = true;
                bar.useColorGradient = true;
            }
        }

        // Boss health bar (top-center, hidden until the shield drops)
        if (bossHealthBar && boss && boss.core && !boss.bossHealthBar) {
            HealthBar bar = MakeBar("BossHealthBar", new Vector2(0.5f, 1), new Vector2(0, -55),
                                    new Vector2(800, 28), bossColor, bossName);
            bar.target = boss.core;
            bar.useColorGradient = false;
            bar.pulseWhenLow = false;
            boss.bossHealthBar = bar.gameObject;           // Boss hides it, then shows it in phase 2
        }

        // Crosshair (follows the mouse)
        if (crosshair && !FindAnyObjectByType<Crosshair>()) {
            Image c = MakeImage("Crosshair", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36, 36), Color.white);
            c.sprite = crosshairSprite;
            c.gameObject.AddComponent<Crosshair>();
        }

        // Start menu (GameManager shows it and waits for SPACE)
        if (titleScreen && gm && !gm.titlePanel) {
            BuildStartMenu(gm);
        }
    }

    void Update() {
        // Blink the "press space" prompt (uses real time, because the game is paused on the title screen)
        if (promptText && titlePanelObj && titlePanelObj.activeInHierarchy) {
            Color c = promptText.color;
            c.a = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
            promptText.color = c;
        }
    }

    void BuildStartMenu(GameManager gm) {
        Image panel = MakeImage("StartMenu", root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, menuBackground);
        Stretch(panel.rectTransform);
        Transform p = panel.transform;
        Vector2 mid = new Vector2(0.5f, 0.5f);

        // Title + tagline
        TextMeshProUGUI title = MakeText("Title", p, gameTitle, 140, TextAlignmentOptions.Center, mid, new Vector2(0, 390), new Vector2(1600, 170));
        title.color = accent;
        title.fontStyle = FontStyles.Bold;
        TextMeshProUGUI tag = MakeText("Tagline", p, tagline, 36, TextAlignmentOptions.Center, mid, new Vector2(0, 295), new Vector2(1600, 60));
        tag.fontStyle = FontStyles.Italic;

        // Story
        TextMeshProUGUI st = MakeText("Story", p, story, 26, TextAlignmentOptions.Center, mid, new Vector2(0, 205), new Vector2(1500, 100));
        st.color = new Color(0.85f, 0.85f, 0.9f);

        // Divider
        MakeImage("Divider", p, mid, new Vector2(0, 140), new Vector2(900, 3), new Color(accent.r, accent.g, accent.b, 0.6f));

        // Objective (left) and Controls (right)
        Section(p, "OBJECTIVE", objective, new Vector2(-420, 40), new Vector2(700, 230), 28);
        Section(p, "CONTROLS", controls, new Vector2(400, 40), new Vector2(820, 300), 26);

        // Tip
        TextMeshProUGUI tipText = MakeText("Tip", p, tip, 24, TextAlignmentOptions.Center, mid, new Vector2(0, -250), new Vector2(1600, 50));
        tipText.color = new Color(1f, 0.85f, 0.3f);

        // Blinking start prompt
        promptText = MakeText("Prompt", p, startPrompt, 48, TextAlignmentOptions.Center, mid, new Vector2(0, -360), new Vector2(1400, 80));
        promptText.fontStyle = FontStyles.Bold;

        titlePanelObj = panel.gameObject;
        gm.titlePanel = titlePanelObj;
    }

    // A heading + body block, top-aligned so the two columns line up
    void Section(Transform parent, string heading, string body, Vector2 pos, Vector2 size, float bodySize) {
        RectTransform box = MakeRect(heading + "Section", parent, new Vector2(0.5f, 0.5f), pos, size);
        box.pivot = new Vector2(0.5f, 1f);
        box.anchoredPosition = pos + new Vector2(0, size.y / 2f);

        TextMeshProUGUI h = MakeText("Heading", box, heading, 34, TextAlignmentOptions.Top,
                                     new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(size.x, 50));
        h.color = accent;
        h.fontStyle = FontStyles.Bold;

        TextMeshProUGUI b = MakeText("Body", box, body, bodySize, TextAlignmentOptions.Top,
                                     new Vector2(0.5f, 1f), new Vector2(0, -55), new Vector2(size.x, size.y - 55));
        b.lineSpacing = 18f;
    }

    // ---------------- Builders ----------------
    Canvas CreateCanvas() {
        GameObject go = new GameObject("HUD (auto)", typeof(RectTransform));
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 50;
        CanvasScaler s = go.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;   // the whole 1920x1080 layout always fits on screen
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    HealthBar MakeBar(string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor, string label) {
        Image bg = MakeImage(name, root, anchor, pos, size, new Color(0, 0, 0, 0.75f));
        Image trail = MakeFilled("DamageTrail", bg.rectTransform, new Color(1f, 1f, 1f, 0.6f));
        Image fill = MakeFilled("Fill", bg.rectTransform, fillColor);

        if (!string.IsNullOrEmpty(label)) {
            MakeText("Label", bg.rectTransform, label, 18, anchor.x > 0.4f ? TextAlignmentOptions.Bottom : TextAlignmentOptions.BottomLeft,
                     new Vector2(anchor.x > 0.4f ? 0.5f : 0f, 1f), new Vector2(0, 24), new Vector2(size.x, 26));
        }

        HealthBar bar = bg.gameObject.AddComponent<HealthBar>();
        bar.fill = fill;
        bar.damageTrail = trail;
        bar.hideWhenDead = true;
        return bar;
    }

    Image MakeFilled(string name, RectTransform parent, Color color) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        Image img = go.AddComponent<Image>();
        img.sprite = whiteSprite;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = (int)Image.OriginHorizontal.Left;
        img.fillAmount = 1f;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    Image MakeImage(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color) {
        RectTransform rt = MakeRect(name, parent, anchor, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = whiteSprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, TextAlignmentOptions align,
                             Vector2 anchor, Vector2 pos, Vector2 box) {
        RectTransform rt = MakeRect(name, parent, anchor, pos, box);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    void Stretch(RectTransform rt) {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // ---------------- Generated sprites (no image files needed) ----------------
    Sprite MakeSquareSprite() {
        Texture2D t = new Texture2D(4, 4);
        Color[] px = new Color[16];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        t.SetPixels(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
    }

    Sprite MakeRingSprite(int size, int thickness, bool centerDot) {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        Vector2 c = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);
        float outer = size / 2f - 1f;
        float inner = outer - thickness;
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float d = Vector2.Distance(new Vector2(x, y), c);
                bool on = (d <= outer && d >= inner) || (centerDot && d <= 2.5f);
                t.SetPixel(x, y, on ? Color.white : Color.clear);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}