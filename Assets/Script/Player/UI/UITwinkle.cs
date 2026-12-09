using UnityEngine;
using UnityEngine.UI;

// UI 장식 반짝임
[RequireComponent(typeof(RectTransform))]
public class UITwinkle : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float speed = 2f;
    [SerializeField, Range(0f, 0.5f)] private float scaleAmount = 0.15f;
    [SerializeField, Range(0f, 1f)] private float alphaAmount = 0.35f;
    [SerializeField] private float spinSpeed = 0f;
    // 장식끼리 박자가 겹치지 않게
    [SerializeField] private float phase = 0f;

    private RectTransform rect;
    private Graphic graphic;
    private Vector3 baseScale;
    private Color baseColor;

    private void Awake()
    {
        rect = (RectTransform)transform;
        graphic = GetComponent<Graphic>();
        baseScale = rect.localScale;
        if (graphic != null) baseColor = graphic.color;
    }

    private void Update()
    {
        float wave = Mathf.Sin(Time.unscaledTime * speed + phase);
        rect.localScale = baseScale * (1f + scaleAmount * wave);
        if (spinSpeed != 0f) rect.Rotate(0f, 0f, spinSpeed * Time.unscaledDeltaTime);

        if (graphic != null)
        {
            Color c = baseColor;
            c.a = baseColor.a * (1f - alphaAmount * (0.5f - 0.5f * wave));
            graphic.color = c;
        }
    }
}
