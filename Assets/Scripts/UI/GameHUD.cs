using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    private static readonly Color HealthCol = new Color(0.84f, 0.25f, 0.24f), HungerCol = new Color(0.9f, 0.59f, 0.2f),
        StaminaCol = new Color(0.32f, 0.82f, 0.7f), Accent = new Color(0.47f, 0.88f, 0.94f), Cream = new Color(0.95f, 0.93f, 0.88f);

    private TMP_FontAsset titleFont;
    private Sprite panel, barFrame, barFill, marker;
    private RectTransform healthFill, healthChip, hungerFill, staminaFill, compassStrip;
    private CanvasGroup hungerRow, staminaRow, controlsGroup;
    private TextMeshProUGUI objTitle, objBody, objDetail;
    private RectTransform objPanel;
    private bool journalOpen;
    private float journalT;
    private Image vignette;
    private readonly List<(RectTransform rt, float yaw, float baseAlpha)> compassLabels = new List<(RectTransform, float, float)>();
    private readonly List<(Transform target, Image icon, bool always)> compassMarkers = new List<(Transform, Image, bool)>();
    private System.Action<QuestItemType, int> onCollected;

    private PlayerHealth playerHealth;
    private float health = 1f, chip = 1f, lastHealth = 1f, hurtFlash, hunger = 1f, stamina = 1f, staminaFullTime;
    private bool hungerVisible = true, staminaUsed, customObjective;
    private Transform cam;

    // ------------------------------------------------------------------ public hooks
    public static void SetHunger(float normalized) { if (Instance != null) Instance.hunger = Mathf.Clamp01(normalized); }
    public static void ShowHunger(bool show) { if (Instance != null) Instance.hungerVisible = show; }
    public static void SetStamina(float normalized)
    {
        if (Instance == null) return;
        Instance.stamina = Mathf.Clamp01(normalized);
        Instance.staminaUsed = true;
    }
    public static void SetObjective(string title, string body)
    {
        if (Instance == null) return;
        Instance.customObjective = true;
        Instance.objTitle.text = title;
        Instance.objBody.text = body;
    }
    public static void AddCompassMarker(Transform target, Color color, bool always = true) { if (Instance != null) Instance.AddMarker(target, color, always); }

    // ------------------------------------------------------------------ setup
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => TryCreate();
        TryCreate();
    }

    private static void TryCreate()
    {
        if (Instance != null || GameObject.FindGameObjectWithTag("Player") == null) return;
        new GameObject("GameHUD").AddComponent<GameHUD>();
    }

    private void Awake()
    {
        Instance = this;
        panel = Resources.Load<Sprite>("HUD/HUD_Panel");
        barFrame = Resources.Load<Sprite>("HUD/HUD_BarFrame");
        barFill = Resources.Load<Sprite>("HUD/HUD_BarFill");
        marker = Resources.Load<Sprite>("HUD/HUD_Marker");
        titleFont = Resources.Load<TMP_FontAsset>("HUD/Cinzel-Regular SDF");      // made with Font Asset Creator (best)
        if (panel == null) Debug.LogWarning("GameHUD: HUD art not found. Put the HUD files in Assets/Resources/HUD/.");
        Build();
    }

    private void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerHealth = p.GetComponent<PlayerHealth>();
        var portal = GameObject.Find("RiftPortal");
        if (portal != null) AddMarker(portal.transform, new Color(0.7f, 0.5f, 1f), true);
        foreach (var qi in FindObjectsByType<QuestItem>(FindObjectsSortMode.None))
            if (qi.floater != null) AddMarker(qi.floater, Accent, false);   // only shown when nearby
        onCollected = (t, n) => RefreshDefaultObjective();
        QuestItem.OnCollected += onCollected;
        RefreshDefaultObjective();
    }

    private void OnDestroy()
    {
        if (onCollected != null) QuestItem.OnCollected -= onCollected;
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------------ update
    private void Update()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;

        // Health (read from PlayerHealth's existing slider)
        if (playerHealth != null && playerHealth.healthBar != null && playerHealth.healthBar.maxValue > 0)
            health = playerHealth.healthBar.value / playerHealth.healthBar.maxValue;
        if (health < lastHealth - 0.001f) hurtFlash = 0.65f;
        lastHealth = health;
        chip = health < chip ? Mathf.MoveTowards(chip, health, Time.deltaTime * 0.35f) : health;
        SetBar(healthFill, health); SetBar(healthChip, chip);

        SetBar(hungerFill, hunger);
        hungerRow.alpha = Mathf.MoveTowards(hungerRow.alpha, hungerVisible ? 1f : 0f, Time.deltaTime * 4f);

        SetBar(staminaFill, stamina);

        // Damage vignette: flash when hit, slow pulse when below 30%
        hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.deltaTime * 0.9f);
        float low = health < 0.3f ? (0.3f - health) / 0.3f * (0.25f + 0.1f * Mathf.Sin(Time.time * 4f)) : 0f;
        vignette.color = new Color(1, 1, 1, Mathf.Max(hurtFlash, low));

        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            controlsGroup.alpha = controlsGroup.alpha > 0.5f ? 0f : 1f;
        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
        {
            journalOpen = !journalOpen;
            if (journalOpen) RefreshDefaultObjective();
        }
        AnimateJournal();
    }

    // After the camera has moved this frame, so the compass doesn't lag or shake.
    private void LateUpdate() => UpdateCompass();

    private void AnimateJournal()
    {
        journalT = Mathf.MoveTowards(journalT, journalOpen ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        float e = journalT * journalT * (3f - 2f * journalT);
        objPanel.sizeDelta = Vector2.Lerp(new Vector2(470, 120), new Vector2(600, 560), e);
        objDetail.alpha = Mathf.Clamp01(journalT * 2f - 1f);
        objBody.alpha = 1f - Mathf.Clamp01(journalT * 2f);
        objDetail.gameObject.SetActive(journalT > 0.01f);
    }

    private static void SetBar(RectTransform fill, float v)
    {
        if (fill == null) return;
        fill.anchorMax = new Vector2(Mathf.Max(0.02f, v), 1f);
        fill.gameObject.SetActive(v > 0.005f);
    }

    private void RefreshDefaultObjective()
    {
        if (customObjective) return;   // the quest system has taken over
        int n = QuestItem.Count(QuestItemType.EnergyCore);
        objTitle.text = "LEVEL 1  ·  WOODLAND SETTLEMENT";
        objBody.text = n < 3
            ? $"<color=#78E0F0>></color>  Collect the Energy Cores  <color=#A8A8A0>{n}/3</color>"
            : "<color=#78E0F0>></color>  Bring the cores to the Rift Portal";
        objDetail.text = Level1Journal(n);
    }

    private static string Box(bool done) => done ? "<color=#7FE08A>[x]</color>" : "<color=#78E0F0>[ ]</color>";
    private static string Done(bool done, string t) => done ? $"<color=#8A9A8A><s>{t}</s></color>" : t;

    private static string Level1Journal(int cores)
    {
        return
            "<color=#C9C2B0><i>The rift has torn through the forest and scattered three Energy Cores across the woods. " +
            "Recover them to bring the Rift Portal back to life.</i></color>\n\n" +
            "<color=#E8C98A>OBJECTIVES</color>\n" +
            $"{Box(cores >= 3)}  {Done(cores >= 3, "Collect the Energy Cores")}  <color=#A8A8A0>{cores}/3</color>\n" +
            "<size=85%><color=#A8A8A0>      Search the settlement, the forest shrine and the spider nest</color></size>\n" +
            $"{Box(false)}  Bring the cores to the Rift Portal\n" +
            "<size=85%><color=#A8A8A0>      Follow the purple marker on the compass</color></size>\n\n" +
            "<color=#E8C98A>TIPS</color>\n" +
            "<color=#78E0F0>-</color>  Chop trees for Wood and craft a Wooden Sword or Shield\n" +
            "<color=#78E0F0>-</color>  Hunt deer for Venison to keep your hunger up\n" +
            "<color=#78E0F0>-</color>  Gear up before entering the spider nest\n" +
            "<color=#78E0F0>-</color>  Carrying cores lets enemies spot you from further away\n" +
            "<color=#78E0F0>-</color>  Rest in glowing safe zones; enemies won't follow you in\n\n" +
            "<size=85%><color=#A8A8A0>Press J to close</color></size>";
    }

    // ------------------------------------------------------------------ compass
    private const float CompassFov = 160f;   // degrees shown across the strip

    private void UpdateCompass()
    {
        if (cam == null) return;
        float yaw = cam.eulerAngles.y, width = compassStrip.rect.width;
        foreach (var label in compassLabels)
        {
            RectTransform rt = label.rt; float angle = label.yaw;
            float d = Mathf.DeltaAngle(yaw, angle);
            float edge = Mathf.Abs(d) / (CompassFov * 0.5f);
            bool show = edge < 1f;
            if (rt.gameObject.activeSelf != show) rt.gameObject.SetActive(show);
            if (!show) continue;
            rt.anchoredPosition = new Vector2(Mathf.Round(d / CompassFov * width), rt.anchoredPosition.y);
            var g = rt.GetComponent<Graphic>();
            Color c = g.color; c.a = (1f - Mathf.SmoothStep(0.7f, 1f, edge)) * label.baseAlpha; g.color = c;
        }
        foreach (var m in compassMarkers)
        {
            Transform target = m.target; Image icon = m.icon; bool always = m.always;
            bool alive = target != null && target.gameObject.activeInHierarchy;
            if (!alive) { icon.gameObject.SetActive(false); continue; }
            Vector3 to = target.position - cam.position; to.y = 0;
            bool inRange = always || to.magnitude < 60f;
            float d = Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            icon.gameObject.SetActive(inRange);
            icon.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(d / CompassFov, -0.5f, 0.5f) * width, -13f);
        }
    }

    private void AddMarker(Transform target, Color color, bool always)
    {
        var img = NewImage(compassStrip, "Marker", marker, color);
        img.rectTransform.sizeDelta = new Vector2(16, 16);
        compassMarkers.Add((target, img, always));
    }

    // ------------------------------------------------------------------ layout
    private void Build()
    {
        var canvasGo = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGo.transform;

        // Damage vignette (full screen, behind everything)
        vignette = NewImage(root, "DamageVignette", Resources.Load<Sprite>("HUD/HUD_Vignette"), new Color(1, 1, 1, 0));
        Stretch(vignette.rectTransform);
        if (vignette.sprite == null) vignette.enabled = false;     // never flash a plain white screen

        // Objectives, top left
        var obj = Panel(root, "Objectives", new Vector2(0, 1), new Vector2(24, -24), new Vector2(470, 120));
        objPanel = obj;
        objTitle = Text(obj, 20, Accent, titleFont, TextAlignmentOptions.TopLeft);
        Place(objTitle.rectTransform, new Vector2(26, -20), new Vector2(420, 30));
        objBody = Text(obj, 21, Cream, null, TextAlignmentOptions.TopLeft);
        Place(objBody.rectTransform, new Vector2(26, -58), new Vector2(420, 50));
        objDetail = Text(obj, 19, Cream, null, TextAlignmentOptions.TopLeft);
        objDetail.enableWordWrapping = true;
        objDetail.enableAutoSizing = true; objDetail.fontSizeMin = 14; objDetail.fontSizeMax = 19;
        objDetail.lineSpacing = 6;
        Place(objDetail.rectTransform, new Vector2(26, -58), new Vector2(548, 480));
        objDetail.gameObject.SetActive(false);

        // Vitals, top right
        var vit = Panel(root, "Vitals", new Vector2(1, 1), new Vector2(-24, -24), new Vector2(390, 140));
        healthFill = Bar(vit, "Health", "HUD/HUD_Icon_Health", 0, 20, HealthCol, out healthChip, out _);
        hungerFill = Bar(vit, "Hunger", "HUD/HUD_Icon_Hunger", 1, 16, HungerCol, out _, out hungerRow);
        staminaFill = Bar(vit, "Stamina", "HUD/HUD_Icon_Stamina", 2, 13, StaminaCol, out _, out staminaRow);

        // Compass, top centre
        var comp = Panel(root, "Compass", new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(600, 56));
        var stripGo = new GameObject("Strip", typeof(RectTransform), typeof(RectMask2D));
        stripGo.transform.SetParent(comp, false);
        compassStrip = stripGo.GetComponent<RectTransform>();
        compassStrip.anchorMin = Vector2.zero; compassStrip.anchorMax = Vector2.one;
        compassStrip.offsetMin = new Vector2(22, 6); compassStrip.offsetMax = new Vector2(-22, -6);
        string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        for (int i = 0; i < 8; i++)
        {
            bool main = i % 2 == 0;
            var t = Text(compassStrip, main ? 24 : 17, i == 0 ? new Color(1f, 0.85f, 0.55f) : Cream, titleFont, TextAlignmentOptions.Center);
            t.text = names[i];
            Place(t.rectTransform, new Vector2(0, 3), new Vector2(60, 34), new Vector2(0.5f, 0.5f));
            compassLabels.Add((t.rectTransform, i * 45f, 1f));
        }
        for (int a = 15; a < 360; a += 15)
        {
            if (a % 45 == 0) continue;
            var tick = NewImage(compassStrip, "Tick", null, new Color(Cream.r, Cream.g, Cream.b, 0.45f));
            Place(tick.rectTransform, new Vector2(0, 4), new Vector2(2, 10), new Vector2(0.5f, 0.5f));
            compassLabels.Add((tick.rectTransform, a, 0.45f));
        }

        // Controls, bottom left
        var ctrl = Panel(root, "Controls", new Vector2(0, 0), new Vector2(24, 24), new Vector2(560, 92));
        controlsGroup = ctrl.gameObject.AddComponent<CanvasGroup>();
        var ct = Text(ctrl, 17, Cream, null, TextAlignmentOptions.TopLeft);
        Place(ct.rectTransform, new Vector2(24, -18), new Vector2(520, 60));
        ct.lineSpacing = 18;
        ct.text = Key("WASD") + " Move   " + Key("Shift") + " Sprint   " + Key("Space") + " Jump   " + Key("LMB") + " Attack\n"
                + Key("E") + " Interact   " + Key("Tab") + " Inventory   " + Key("J") + " Journal   " + Key("M") + " Map   " + Key("H") + " Hide";
    }

    private static string Key(string k) => $"<color=#78E0F0><b>{k}</b></color>";

    private RectTransform Bar(RectTransform parent, string name, string iconPath, int row, float height, Color col,
        out RectTransform chipFill, out CanvasGroup group)
    {
        var rowGo = new GameObject(name, typeof(RectTransform));
        rowGo.transform.SetParent(parent, false);
        var rt = rowGo.GetComponent<RectTransform>();
        Place(rt, new Vector2(22, -24 - row * 34), new Vector2(346, 30));
        group = rowGo.AddComponent<CanvasGroup>();

        var icon = NewImage(rt, "Icon", Resources.Load<Sprite>(iconPath), Color.white);
        Place(icon.rectTransform, new Vector2(0, 0), new Vector2(30, 30));
        var frame = NewImage(rt, "Frame", barFrame, Color.white);
        frame.type = Image.Type.Sliced;
        Place(frame.rectTransform, new Vector2(40, -(30 - height - 6) / 2f), new Vector2(306, height + 6));

        var area = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(frame.rectTransform, false);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(4, 3); area.offsetMax = new Vector2(-4, -3);

        var chipImg = NewImage(area, "Chip", barFill, new Color(1f, 0.92f, 0.85f, 0.85f));
        chipImg.type = Image.Type.Sliced;
        FillRect(chipImg.rectTransform);
        var fill = NewImage(area, "Fill", barFill, col);
        fill.type = Image.Type.Sliced;
        FillRect(fill.rectTransform);
        chipFill = name == "Health" ? chipImg.rectTransform : null;
        if (name != "Health") chipImg.gameObject.SetActive(false);
        return fill.rectTransform;
    }

    private RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var img = NewImage(parent, name, panel, Color.white);
        img.type = Image.Type.Sliced;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    private static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI Text(Transform parent, float size, Color color, TMP_FontAsset font, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false; t.richText = true;
        t.enableWordWrapping = false;
        return t;
    }

    private static void Place(RectTransform rt, Vector2 pos, Vector2 size, Vector2? anchor = null)
    {
        Vector2 a = anchor ?? new Vector2(0, 1);
        rt.anchorMin = rt.anchorMax = a; rt.pivot = a == new Vector2(0, 1) ? new Vector2(0, 1) : new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    private static void FillRect(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0, 0.5f);
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
}
