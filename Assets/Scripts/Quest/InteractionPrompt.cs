using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class InteractionPrompt : MonoBehaviour
{
    private static InteractionPrompt instance;
    private static string requested; private static Object requestOwner, shownOwner;

    private CanvasGroup promptGroup, noteGroup;
    private TextMeshProUGUI promptText, noteText;
    private Coroutine noteRoutine;

    public static void Show(string action, Object owner)
    {
        Ensure();
        if (requested == null) { requested = action; requestOwner = owner; }
    }

    /// <summary>True if this owner's prompt is the one on screen (so only one item reacts to E).</summary>
    public static bool IsOwner(Object owner) => shownOwner == owner;

    public static void Notify(string message)
    {
        Ensure();
        if (instance.noteRoutine != null) instance.StopCoroutine(instance.noteRoutine);
        instance.noteRoutine = instance.StartCoroutine(instance.NoteRoutine(message));
    }

    private static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("InteractionPrompt");
        instance = go.AddComponent<InteractionPrompt>();
        instance.Build();
    }

    private void LateUpdate()
    {
        bool show = requested != null && Time.timeScale > 0f;
        if (show) promptText.text = requested;
        promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 10f);
        shownOwner = show ? requestOwner : null;
        requested = null; requestOwner = null;
    }

    private IEnumerator NoteRoutine(string msg)
    {
        noteText.text = msg;
        for (float t = noteGroup.alpha; t < 1f; t += Time.unscaledDeltaTime * 5f) { noteGroup.alpha = t; yield return null; }
        noteGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(2.6f);
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime * 2f) { noteGroup.alpha = t; yield return null; }
        noteGroup.alpha = 0f;
    }

    private void Build()
    {
        var canvasGo = new GameObject("PromptCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Prompt: [E] badge + action, above the hotbar
        var prompt = Panel(canvasGo.transform, "Prompt", new Vector2(0.5f, 0f), new Vector2(0, 190), new Vector2(460, 56), new Color(0.05f, 0.06f, 0.08f, 0.75f));
        promptGroup = prompt.AddComponent<CanvasGroup>(); promptGroup.alpha = 0f; promptGroup.blocksRaycasts = false;
        var badge = Panel(prompt.transform, "Key", new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(40, 40), new Color(0.92f, 0.95f, 1f, 1f));
        badge.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        var key = Label(badge.transform, "E", 26, new Color(0.08f, 0.1f, 0.14f));
        Fill(key.rectTransform, 0);
        promptText = Label(prompt.transform, "", 24, Color.white);
        promptText.alignment = TextAlignmentOptions.MidlineLeft;
        Fill(promptText.rectTransform, 0); promptText.rectTransform.offsetMin = new Vector2(66, 0);

        // Message bar near the top
        var note = Panel(canvasGo.transform, "Message", new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(560, 60), new Color(0.04f, 0.18f, 0.24f, 0.85f));
        noteGroup = note.AddComponent<CanvasGroup>(); noteGroup.alpha = 0f; noteGroup.blocksRaycasts = false;
        noteText = Label(note.transform, "", 26, Color.white);
        Fill(noteText.rectTransform, 12);
    }

    private static GameObject Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
        return go;
    }

    private static TextMeshProUGUI Label(Transform parent, string text, float size, Color c)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.color = c; t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        return t;
    }

    private static void Fill(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, 0); rt.offsetMax = new Vector2(-pad, 0);
    }
}
