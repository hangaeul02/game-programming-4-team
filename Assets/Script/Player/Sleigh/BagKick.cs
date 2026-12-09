using UnityEngine;

// 선물을 꺼낼 때 보따리를 한 번 크게 흔든다. 평소 흔들림(GiftBagSway) 뒤에 덧붙인다.
// 선물이 나오는 입구(Mouth)도 여기서 만든다.
[DefaultExecutionOrder(100)]
public class BagKick : MonoBehaviour
{
    [Header("보따리")]
    // 비어 있으면 이름이 partPrefix로 시작하는 자식을 찾는다.
    [SerializeField] private Transform[] parts;
    [SerializeField] private string partPrefix = "sleigh-bag";
    // 보따리 높이 대비 입구 깊이
    [SerializeField, Range(0f, 0.5f)] private float mouthDepth = 0.1f;

    [Header("흔들림")]
    [SerializeField, Min(0.05f)] private float kickTime = 0.35f;
    [SerializeField] private float shakeAngle = 9f;
    [SerializeField] private float shakeFrequency = 38f;
    [SerializeField] private float popScale = 0.12f;
    [SerializeField] private float jumpHeight = 0.12f;

    private Transform mouth;
    private Vector3 pivotLocal;
    private Vector3[] baseScales;
    private float age = -1f;

    public Transform Mouth => mouth;

    private void Awake()
    {
        if (parts == null || parts.Length == 0)
        {
            var found = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in transform)
                if (child.name.StartsWith(partPrefix)) found.Add(child);
            parts = found.ToArray();
        }

        baseScales = new Vector3[parts.Length];
        Bounds bounds = default;
        bool hasBounds = false;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null) continue;
            baseScales[i] = parts[i].localScale;
            foreach (Renderer r in parts[i].GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
        }
        if (!hasBounds) bounds = new Bounds(transform.position, Vector3.one);

        pivotLocal = transform.InverseTransformPoint(bounds.center);

        mouth = new GameObject("BagMouth").transform;
        mouth.SetParent(transform, false);
        // 모델이 100배 스케일이라 입구에 붙는 이펙트 크기를 되돌린다.
        Vector3 s = transform.lossyScale;
        mouth.localScale = new Vector3(1f / Mathf.Max(0.0001f, s.x), 1f / Mathf.Max(0.0001f, s.y), 1f / Mathf.Max(0.0001f, s.z));
        mouth.position = new Vector3(bounds.center.x, bounds.max.y - bounds.size.y * mouthDepth, bounds.center.z);
    }

    public void Kick()
    {
        age = 0f;
    }

    private void LateUpdate()
    {
        if (age < 0f) return;

        age += Time.deltaTime;
        float t = age / kickTime;
        if (t >= 1f)
        {
            age = -1f;
            for (int i = 0; i < parts.Length; i++)
                if (parts[i] != null) parts[i].localScale = baseScales[i];
            return;
        }

        float decay = (1f - t) * (1f - t);
        float roll = Mathf.Sin(age * shakeFrequency) * shakeAngle * decay;
        float pitch = Mathf.Cos(age * shakeFrequency * 0.8f) * shakeAngle * 0.6f * decay;
        // 앞 40% 구간에서 부풀었다 돌아온다.
        float bulge = Mathf.Sin(Mathf.Clamp01(t * 2.5f) * Mathf.PI);
        float scale = 1f + popScale * bulge;

        Vector3 pivot = transform.TransformPoint(pivotLocal);
        Quaternion shake = Quaternion.AngleAxis(roll, transform.forward) * Quaternion.AngleAxis(pitch, transform.right);
        Vector3 lift = transform.up * (jumpHeight * bulge);

        for (int i = 0; i < parts.Length; i++)
        {
            Transform part = parts[i];
            if (part == null) continue;
            Vector3 offset = part.position - pivot;
            part.position = pivot + lift + shake * offset * scale;
            part.rotation = shake * part.rotation;
            part.localScale = baseScales[i] * scale;
        }
    }
}
