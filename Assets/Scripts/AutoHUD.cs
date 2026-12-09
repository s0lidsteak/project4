using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Builds the ENTIRE HUD in code when the game starts - no UI setup in the editor.
// Put this on the GameManager object. It creates and hooks up:
//   center messages, player health bar, boss health bar, crosshair, and the start menu.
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
    [TextArea(2, 6)] public string story =
        "A giant enemy ship has destroyed three worlds.\nYour fleet is gone. Only you remain.\n\nDefeat the enemy fleet, then destroy the mothership's core at its center.";
    [TextArea(2, 6)] public string controls =
        "WASD  Move     MOUSE  Aim     LEFT CLICK  Fire     SHIFT / SPACE  Dodge";
    public string startPrompt = "Press SPACE to launch";

    [Header("Look")]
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
            // (no score on screen)
            if (!gm.messageText)
                gm.messageText = MakeText("MessageText", root, "", 54, TextAlignmentOptions.Center,
                                          new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1400, 320));
        }

        // Player health bar (top-left) - tracks the object tagged "Player"
        if (playerHealthBar) {
            GameObject playerObj = GameObject.FindWithTag("Player");
            Health ph = playerObj ? playerObj.GetComponent<Health>() : null;
            if (!ph && pc) ph = pc.GetComponent<Health>();
            if (ph) Debug.Log("AutoHUD: player health bar is tracking '" + ph.gameObject.name + "' (Max HP " + ph.maxHP + ")");
            else Debug.LogWarning("AutoHUD: no Health found on the object tagged Player - no player health bar.");
            if (ph) {
                HealthBar bar = MakeBar("PlayerHealthBar", new Vector2(0, 1), new Vector2(30, -30),
                                        new Vector2(320, 22), Color.green, "");
                bar.target = ph;
                bar.trackPlayer = true;
                bar.useColorGradient = true;
            }
        }

        // Boss health bar (top-center, hidden until the shield drops)
        if (bossHealthBar && boss && boss.core && !boss.bossHealthBar) {
            HealthBar bar = MakeBar("BossHealthBar", new Vector2(0.5f, 1), new Vector2(0, -30),
                                    new Vector2(800, 28), bossColor, "");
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

        TextMeshProUGUI title = MakeText("Title", p, gameTitle, 120, TextAlignmentOptions.Center, mid, new Vector2(0, 280), new Vector2(1600, 160));
        title.color = accent;
        title.fontStyle = FontStyles.Bold;

        MakeText("Story", p, story, 30, TextAlignmentOptions.Center, mid, new Vector2(0, 30), new Vector2(1500, 200));

        TextMeshProUGUI controlsText = MakeText("Controls", p, controls, 24, TextAlignmentOptions.Center, mid, new Vector2(0, -130), new Vector2(1700, 100));
        controlsText.color = new Color(0.8f, 0.8f, 0.8f);

        promptText = MakeText("Prompt", p, startPrompt, 42, TextAlignmentOptions.Center, mid, new Vector2(0, -290), new Vector2(1400, 70));
        promptText.color = Color.yellow;

        titlePanelObj = panel.gameObject;
        gm.titlePanel = titlePanelObj;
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