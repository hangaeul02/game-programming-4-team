using UnityEngine;
using UnityEngine.UI;

// 판정 이미지가 켜질 때 등장 애니메이션
[RequireComponent(typeof(RectTransform))]
public class JudgementPop : MonoBehaviour
{
    public enum Style { Perfect, Great, Good, Bad, Miss }

    [SerializeField] private Style style = Style.Good;
    [SerializeField, Min(0.05f)] private float popTime = 0.18f;
    [SerializeField, Min(0.05f)] private float showTime = 0.4f;
    // 글자 뒤 판정 색 빛 (비어 있으면 생략)
    [SerializeField] private Sprite glowSprite;
    [SerializeField, Min(0f)] private float glowSize = 1.6f;

    private Image glow;
    private RectTransform glowRect;

    private RectTransform rect;
    private Graphic graphic;
    private Vector2 basePosition;
    private Vector3 baseScale;
    private Color baseColor;
    private float age;

    private void Awake()
    {
        rect = (RectTransform)transform;
        graphic = GetComponent<Graphic>();
        basePosition = rect.anchoredPosition;
        baseScale = rect.localScale;
        if (graphic != null) baseColor = graphic.color;
        CreateGlow();
    }

    private Color StyleColor()
    {
        switch (style)
        {
            case Style.Perfect: return new Color(1f, 0.82f, 0.25f);
            case Style.Great: return new Color(0.25f, 0.9f, 1f);
            case Style.Good: return new Color(0.45f, 1f, 0.5f);
            case Style.Bad: return new Color(1f, 0.48f, 0.12f);
            default: return new Color(0.55f, 0.04f, 0.06f);
        }
    }

    // 같은 부모에서 글자 바로 앞 순서에 둬서 뒤에 그려지게 한다.
    private void CreateGlow()
    {
        if (glowSprite == null || rect.parent == null) return;
        var go = new GameObject(name + "_Glow", typeof(RectTransform), typeof(Image));
        glowRect = (RectTransform)go.transform;
        glowRect.SetParent(rect.parent, false);
        glowRect.SetSiblingIndex(rect.GetSiblingIndex());
        glowRect.anchorMin = rect.anchorMin;
        glowRect.anchorMax = rect.anchorMax;
        glowRect.pivot = rect.pivot;
        glowRect.sizeDelta = rect.sizeDelta * glowSize;
        glow = go.GetComponent<Image>();
        glow.sprite = glowSprite;
        glow.raycastTarget = false;
        glow.preserveAspect = false;
        go.SetActive(false);
    }

    private void OnEnable()
    {
        age = 0f;
        if (glow != null) glow.gameObject.SetActive(true);
        Apply(0f);
    }

    private void OnDisable()
    {
        if (glow != null) glow.gameObject.SetActive(false);
        if (rect == null) return;
        rect.anchoredPosition = basePosition;
        rect.localScale = baseScale;
        rect.localRotation = Quaternion.identity;
        if (graphic != null) graphic.color = baseColor;
    }

    private void Update()
    {
        age += Time.unscaledDeltaTime;
        Apply(age);
    }

    private void Apply(float t)
    {
        float pop = Mathf.Clamp01(t / popTime);
        float fade = 1f - Mathf.Clamp01((t - showTime * 0.6f) / (showTime * 0.4f));
        float scale = 1f;
        Vector2 offset = Vector2.zero;
        float angle = 0f;

        switch (style)
        {
            case Style.Perfect:
                scale = Mathf.Lerp(1.9f, 1f, EaseOutBack(pop)) + 0.05f * Mathf.Sin(t * 30f) * (1f - pop);
                angle = Mathf.Sin(t * 22f) * 8f * (1f - pop);
                offset.y = t * 60f;
                break;
            case Style.Great:
                scale = Mathf.Lerp(1.6f, 1f, EaseOutBack(pop));
                offset.y = t * 45f;
                break;
            case Style.Good:
                scale = Mathf.Lerp(1.3f, 1f, EaseOutBack(pop));
                offset.y = t * 30f;
                break;
            case Style.Bad:
                scale = Mathf.Lerp(0.7f, 1f, pop);
                offset.y = -t * 40f;
                angle = -6f * pop;
                break;
            case Style.Miss:
                scale = 1f;
                offset.x = Mathf.Sin(t * 50f) * 12f * (1f - pop);
                offset.y = -t * t * 220f;
                angle = Mathf.Sin(t * 25f) * 10f;
                break;
        }

        rect.localScale = baseScale * scale;
        rect.anchoredPosition = basePosition + offset;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        if (graphic != null)
        {
            Color c = baseColor;
            c.a = baseColor.a * fade;
            graphic.color = c;
        }

        if (glow != null)
        {
            float spread = style == Style.Perfect ? 1.5f : style == Style.Miss ? 0.9f : 1.2f;
            glowRect.anchoredPosition = rect.anchoredPosition;
            glowRect.localScale = baseScale * Mathf.Lerp(0.6f, spread, EaseOutBack(pop));
            Color g = StyleColor();
            g.a = (style == Style.Perfect ? 0.95f : 0.75f) * fade * (1f - 0.5f * Mathf.Clamp01(t / showTime));
            glow.color = g;
        }
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
