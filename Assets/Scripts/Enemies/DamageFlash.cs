using UnityEngine;
using UnityEngine.UI;


public class DamageFlash : MonoBehaviour
{
    private static DamageFlash instance;
    private Image overlay;
    private float alpha;

    public static void Flash(float strength = 0.35f)
    {
        if (instance == null)
        {
            var go = new GameObject("DamageFlash");
            instance = go.AddComponent<DamageFlash>();
            instance.Build();
        }
        instance.alpha = Mathf.Max(instance.alpha, strength);
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        var img = new GameObject("Overlay", typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(transform, false);
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        img.raycastTarget = false;
        overlay = img;
        overlay.color = new Color(0.8f, 0f, 0f, 0f);
    }

    private void Update()
    {
        alpha = Mathf.MoveTowards(alpha, 0f, Time.unscaledDeltaTime * 1.5f);
        overlay.color = new Color(0.8f, 0f, 0f, alpha);
    }
}
