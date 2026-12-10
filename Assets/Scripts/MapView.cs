using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


public class MapView : MonoBehaviour
{
    [Header("View")]
    [SerializeField, Range(30f, 90f)] private float tilt = 72f;       // 90 = straight down
    [SerializeField] private float yaw = 0f;                            // 0 = north at the top
    [SerializeField] private float fieldOfView = 38f;
    [SerializeField] private float zoom = 0.95f;
    [SerializeField] private bool pauseWhileOpen = true;
    [SerializeField] private Color mapTint = new Color(0.97f, 0.93f, 0.84f);   // soft parchment tint

    [Header("Hide these while rendering the map (cleaner look)")]
    [SerializeField] private string[] hiddenGroups = { "WorldDressing/Plants", "WorldDressing/Rocks", "MapMarkers" };

    [Header("References (found automatically if empty)")]
    [SerializeField] private Transform player;
    [SerializeField] private Terrain terrain;

    private enum Kind { Normal, Hub, Spawn, Gate, Quest }

    private static readonly Dictionary<string, (string label, Kind kind)> Landmarks =
        new Dictionary<string, (string, Kind)>
        {
            { "Spawn", ("Spawn", Kind.Spawn) }, { "RiftSite", ("Rift Portal", Kind.Hub) },
            { "Settlement", ("Settlement", Kind.Normal) }, { "Shrine", ("Forest Shrine", Kind.Normal) },
            { "SpiderNest", ("Spider Nest", Kind.Normal) }, { "DeerMeadow", ("Deer Meadow", Kind.Normal) },
            { "Lookout", ("Lookout Hill", Kind.Normal) }, { "MineGate", ("Mine Entrance", Kind.Gate) },
            { "MineCamp", ("Mining Camp", Kind.Normal) }, { "CrystalCave", ("Crystal Cave", Kind.Quest) },
            { "Bridge", ("Old Bridge", Kind.Normal) }, { "IceCrossing", ("Frozen Crossing", Kind.Gate) },
            { "Temple", ("Ancient Temple", Kind.Normal) }, { "Tomb", ("Sealed Tomb", Kind.Quest) },
        };

    private Camera mapCamera;
    private RenderTexture renderTexture;
    private GameObject mapRoot;
    private RawImage mapImage;
    private RectTransform playerIcon, playerArrow;

    private class Label { public RectTransform root, pin; public Vector3 world; public Vector2 size; }
    private readonly List<Label> labels = new List<Label>();

    private bool isOpen;
    private bool ready;
    private float previousTimeScale = 1f;

    private void Start()
    {
        if (terrain == null) terrain = Terrain.activeTerrain;
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (terrain == null || player == null)
        {
            Debug.LogWarning("MapView: needs a Terrain and an object tagged Player.");
            enabled = false;
            return;
        }
        try
        {
            CreateCamera();
            CreateUI();
            mapRoot.SetActive(false);
            ready = true;
        }
        catch (System.Exception e)
        {
            Debug.LogError("MapView: failed to build the map - " + e);
            if (mapRoot != null) mapRoot.SetActive(false);
        }
    }

    private void Update()
    {
        if (!ready) return;
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) SetOpen(!isOpen);
    }

    private void LateUpdate()
    {
        if (!ready || !isOpen) return;
        Rect rect = mapImage.rectTransform.rect;

        // Player marker: position follows the player, arrow turns, the marker itself stays upright.
        Vector3 vp = mapCamera.WorldToViewportPoint(player.position);
        playerIcon.anchoredPosition = new Vector2((vp.x - 0.5f) * rect.width, (vp.y - 0.5f) * rect.height);
        playerArrow.localRotation = Quaternion.Euler(0f, 0f, -(player.eulerAngles.y - yaw));
        playerIcon.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f));
    }

    private void SetOpen(bool open)
    {
        isOpen = open;
        if (open) RenderWorld();
        mapRoot.SetActive(open);
        if (pauseWhileOpen)
        {
            if (open) { previousTimeScale = Time.timeScale; Time.timeScale = 0f; }
            else Time.timeScale = previousTimeScale;
        }
    }

    // Renders the world once with fog, grass and small props turned off.
    private void RenderWorld()
    {
        bool fog = RenderSettings.fog;
        float detail = terrain.detailObjectDistance;
        var hidden = new List<GameObject>();
        foreach (string path in hiddenGroups)
        {
            var go = GameObject.Find(path);
            if (go != null && go.activeSelf) { go.SetActive(false); hidden.Add(go); }
        }
        RenderSettings.fog = false;
        terrain.detailObjectDistance = 0f;

        mapCamera.Render();

        terrain.detailObjectDistance = detail;
        RenderSettings.fog = fog;
        foreach (var go in hidden) go.SetActive(true);

        LayoutLabels();
    }

    private void CreateCamera()
    {
        Vector3 size = terrain.terrainData.size;
        Vector3 centre = terrain.transform.position + new Vector3(size.x * 0.5f, size.y * 0.15f, size.z * 0.5f);
        Quaternion rot = Quaternion.Euler(tilt, yaw, 0f);
        float radius = Mathf.Max(size.x, size.z) * 0.6f;
        float distance = radius / Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) * zoom;

        var go = new GameObject("MapCamera");
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(centre - rot * Vector3.forward * distance, rot);
        mapCamera = go.AddComponent<Camera>();
        mapCamera.enabled = false;
        mapCamera.fieldOfView = fieldOfView;
        mapCamera.nearClipPlane = 1f;
        mapCamera.farClipPlane = distance + radius * 3f;
        mapCamera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color(0.1f, 0.12f, 0.13f);

        renderTexture = new RenderTexture(1600, 1000, 24) { name = "MapRT", antiAliasing = 4 };
        mapCamera.targetTexture = renderTexture;
        mapCamera.aspect = 1.6f;
    }

    private void CreateUI()
    {
        mapRoot = new GameObject("MapUI");
        mapRoot.transform.SetParent(transform, false);
        var canvas = mapRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = mapRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var bg = NewUI<Image>("Background", mapRoot.transform);
        Stretch(bg.rectTransform);
        bg.color = new Color(0.04f, 0.05f, 0.06f, 0.9f);

        // Frame + map image.
        var frame = NewUI<Image>("Frame", mapRoot.transform);
        frame.color = new Color(0.55f, 0.42f, 0.25f);
        Centre(frame.rectTransform, new Vector2(1472f, 932f), new Vector2(0f, -25f));
        var inner = NewUI<Image>("FrameInner", frame.transform);
        inner.color = new Color(0.86f, 0.76f, 0.55f);
        Centre(inner.rectTransform, new Vector2(1456f, 916f), Vector2.zero);

        mapImage = NewUI<RawImage>("Map", frame.transform);
        mapImage.texture = renderTexture;
        mapImage.color = mapTint;
        Centre(mapImage.rectTransform, new Vector2(1440f, 900f), Vector2.zero);

        var title = NewUI<TextMeshProUGUI>("Title", mapRoot.transform);
        title.text = "<b>WORLD MAP</b>";
        title.fontSize = 46;
        title.characterSpacing = 12f;
        title.color = new Color(0.95f, 0.86f, 0.62f);
        title.alignment = TextAlignmentOptions.Center;
        Centre(title.rectTransform, new Vector2(1000f, 70f), new Vector2(0f, 500f));
        var hint = NewUI<TextMeshProUGUI>("Hint", mapRoot.transform);
        hint.text = "Press M to close";
        hint.fontSize = 22;
        hint.color = new Color(0.75f, 0.75f, 0.75f);
        hint.alignment = TextAlignmentOptions.Center;
        Centre(hint.rectTransform, new Vector2(600f, 40f), new Vector2(0f, -510f));

        // Landmark labels: a coloured pin plus a dark tag with the name.
        Vector3 o = terrain.transform.position;
        Vector3 s = terrain.terrainData.size;
        foreach (var m in WorldLayoutData.Markers)
        {
            if (m.group != "Landmarks" || !Landmarks.TryGetValue(m.name, out var info)) continue;
            Vector3 w = new Vector3(o.x + m.pos.x * s.x / WorldLayoutData.MapSize, 0f,
                o.z + m.pos.y * s.z / WorldLayoutData.MapSize);
            w.y = terrain.SampleHeight(w) + o.y + 1f;
            labels.Add(MakeLabel(info.label, info.kind, w));
        }

        // Player marker (upright), with a rotating arrow inside it.
        var iconGo = new GameObject("PlayerIcon", typeof(RectTransform));
        iconGo.transform.SetParent(mapImage.transform, false);
        playerIcon = (RectTransform)iconGo.transform;
        playerIcon.sizeDelta = new Vector2(48f, 48f);

        var ring = NewUI<Image>("Ring", playerIcon);
        ring.color = new Color(1f, 1f, 1f, 0.9f);
        Centre(ring.rectTransform, new Vector2(30f, 30f), Vector2.zero);
        ring.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
        var core = NewUI<Image>("Core", playerIcon);
        core.color = new Color(0.95f, 0.2f, 0.2f);
        Centre(core.rectTransform, new Vector2(22f, 22f), Vector2.zero);
        core.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);

        var arrowGo = new GameObject("Arrow", typeof(RectTransform));
        arrowGo.transform.SetParent(playerIcon, false);
        playerArrow = (RectTransform)arrowGo.transform;
        var tip = NewUI<Image>("Tip", playerArrow);
        tip.color = Color.white;
        Centre(tip.rectTransform, new Vector2(10f, 10f), new Vector2(0f, 26f));
        tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);

        var youTag = NewUI<Image>("YouTag", playerIcon);
        youTag.color = new Color(0.85f, 0.15f, 0.15f, 0.95f);
        Centre(youTag.rectTransform, new Vector2(64f, 26f), new Vector2(0f, -36f));
        var you = NewUI<TextMeshProUGUI>("You", youTag.transform);
        you.text = "<b>YOU</b>";
        you.fontSize = 18;
        you.characterSpacing = 6f;
        you.color = Color.white;
        you.alignment = TextAlignmentOptions.Center;
        Stretch(you.rectTransform);
    }

    private Label MakeLabel(string text, Kind kind, Vector3 world)
    {
        Color pinColor = kind switch
        {
            Kind.Hub => new Color(0.66f, 0.45f, 1f),
            Kind.Spawn => new Color(1f, 0.35f, 0.3f),
            Kind.Gate => new Color(1f, 0.62f, 0.15f),
            Kind.Quest => new Color(1f, 0.85f, 0.2f),
            _ => new Color(0.95f, 0.9f, 0.75f),
        };

        var root = new GameObject("Label_" + text, typeof(RectTransform));
        root.transform.SetParent(mapImage.transform, false);
        var rt = (RectTransform)root.transform;

        var pin = NewUI<Image>("Pin", rt);
        pin.color = pinColor;
        Centre(pin.rectTransform, new Vector2(12f, 12f), Vector2.zero);
        pin.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);

        var tagBg = NewUI<Image>("Tag", rt);
        tagBg.color = new Color(0.08f, 0.07f, 0.06f, 0.82f);
        var tmp = NewUI<TextMeshProUGUI>("Text", tagBg.transform);
        tmp.text = text.ToUpperInvariant();
        tmp.fontSize = 15;
        tmp.characterSpacing = 4f;
        tmp.color = pinColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.ForceMeshUpdate();
        Vector2 size = new Vector2(tmp.preferredWidth + 18f, 24f);
        Centre(tagBg.rectTransform, size, new Vector2(0f, 20f));
        Stretch(tmp.rectTransform);

        // Thin line from the tag down to the pin (stretched when labels are pushed apart).
        var line = NewUI<Image>("Line", rt);
        line.color = new Color(pinColor.r, pinColor.g, pinColor.b, 0.7f);
        line.rectTransform.pivot = new Vector2(0.5f, 0f);
        Centre(line.rectTransform, new Vector2(2f, 8f), new Vector2(0f, 6f));
        line.transform.SetAsFirstSibling();

        return new Label { root = rt, pin = pin.rectTransform, world = world, size = size };
    }

    // Places each label at its landmark, then nudges tags upwards so none overlap.
    private void LayoutLabels()
    {
        Rect rect = mapImage.rectTransform.rect;
        var placed = new List<Rect>();
        foreach (var l in labels.OrderBy(l => -mapCamera.WorldToViewportPoint(l.world).y))
        {
            Vector3 vp = mapCamera.WorldToViewportPoint(l.world);
            Vector2 anchor = new Vector2((vp.x - 0.5f) * rect.width, (vp.y - 0.5f) * rect.height);
            l.root.anchoredPosition = anchor;

            float lift = 20f;
            Rect tagRect;
            int guard = 0;
            do
            {
                tagRect = new Rect(anchor.x - l.size.x * 0.5f, anchor.y + lift - l.size.y * 0.5f, l.size.x, l.size.y);
                if (!placed.Any(p => p.Overlaps(tagRect))) break;
                lift += 14f;
            } while (++guard < 12);
            placed.Add(tagRect);

            var tag = (RectTransform)l.root.Find("Tag");
            tag.anchoredPosition = new Vector2(0f, lift);
            var line = (RectTransform)l.root.Find("Line");
            line.sizeDelta = new Vector2(2f, Mathf.Max(4f, lift - l.size.y * 0.5f - 6f));
        }
    }

    private static T NewUI<T>(string name, Transform parent) where T : Component
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }

    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    private static void Centre(RectTransform r, Vector2 size, Vector2 pos)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
    }

    private void OnDestroy()
    {
        if (isOpen && pauseWhileOpen) Time.timeScale = previousTimeScale;
        if (renderTexture != null) renderTexture.Release();
    }
}
