using System.Collections.Generic;
using UnityEngine;

// 노트 표시. 바깥 링이 줄어들어 굴뚝 위 목표 링과 겹치는 순간이 입력 타이밍이다.
// 판정이 나면 판정 색 링이 퍼지고, Miss는 X 표시가 뜬다.
public class NoteIndicator : MonoBehaviour
{
    [SerializeField] private RhythmGame game;
    [SerializeField] private SleighRunner sleigh;
    // 조준 점, 낙하선용
    [SerializeField] private Material ringMaterial;

    [Header("링 재질")]
    [SerializeField] private Material bevelRingMaterial;
    [SerializeField] private Material discMaterial;
    [SerializeField] private Material thinRingMaterial;
    [SerializeField] private Material burstRingMaterial;
    [SerializeField] private Material missMarkMaterial;

    [Header("표시 범위")]
    [SerializeField, Min(0.3f)] private float showAhead = 1.6f;
    [SerializeField, Range(1, 12)] private int maxNotes = 6;

    [Header("링 모양")]
    // 바깥 링 시작 크기 (목표 링의 배수)
    [SerializeField, Min(1.1f)] private float approachScale = 3f;
    [SerializeField, Min(0.01f)] private float ringWidth = 0.35f;
    [SerializeField, Min(0.1f)] private float aimDotRadius = 1f;

    [Header("색")]
    [SerializeField] private Color targetColor = new Color(1f, 0.76f, 0.25f);
    [SerializeField] private Color approachColor = new Color(1f, 1f, 1f);
    [SerializeField] private Color timingColor = new Color(0.4f, 1f, 0.5f);
    [SerializeField] private Color aimColor = new Color(0.55f, 0.85f, 1f);
    // 눈 위에서도 링이 잘 보이도록 안쪽에 어두운 판을 깐다.
    [SerializeField] private Color discColor = new Color(0.07f, 0.09f, 0.26f, 0.6f);
    [SerializeField] private Color discTimingColor = new Color(1f, 0.85f, 0.35f, 0.55f);

    [Header("판정 색")]
    [SerializeField] private Color perfectColor = new Color(1f, 0.84f, 0.25f);
    [SerializeField] private Color greatColor = new Color(0.3f, 0.92f, 1f);
    [SerializeField] private Color goodColor = new Color(0.5f, 1f, 0.55f);
    [SerializeField] private Color badColor = new Color(1f, 0.5f, 0.15f);
    [SerializeField] private Color missColor = new Color(0.6f, 0.05f, 0.08f);
    [SerializeField, Min(0.1f)] private float burstTime = 0.4f;

    // 텍스처에서 링이 그려진 반지름 비율
    private const float BevelRadius = 0.865f;
    private const float DiscRadius = 0.8f;
    private const float ThinRadius = 0.925f;
    private const float BurstRadius = 0.85f;

    private const int Segments = 48;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Renderer[] targetRings;
    private Renderer[] approachRings;
    private Renderer[] discs;
    private LineRenderer aimDot;
    private LineRenderer dropLine;
    private MaterialPropertyBlock block;

    private class Burst
    {
        public Renderer ring;
        public Renderer mark;
        public Vector3 position;
        public float radius;
        public Color color;
        public float age = -1f;
        public bool miss;
        public bool perfect;
    }
    private readonly List<Burst> bursts = new List<Burst>();

    private void Awake()
    {
        block = new MaterialPropertyBlock();

        targetRings = new Renderer[maxNotes];
        approachRings = new Renderer[maxNotes];
        discs = new Renderer[maxNotes];
        for (int i = 0; i < maxNotes; i++)
        {
            discs[i] = discMaterial != null ? CreateQuad("Target Disc", discMaterial, 0) : null;
            targetRings[i] = CreateQuad("Target Ring", bevelRingMaterial, 1);
            approachRings[i] = CreateQuad("Approach Ring", thinRingMaterial, 2);
        }
        aimDot = CreateRing("Aim Dot");

        dropLine = new GameObject("Drop Line").AddComponent<LineRenderer>();
        dropLine.transform.SetParent(transform, false);
        dropLine.useWorldSpace = true;
        dropLine.positionCount = 2;
        dropLine.widthMultiplier = ringWidth * 0.4f;
        dropLine.sharedMaterial = ringMaterial;
        dropLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        dropLine.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (game != null) game.NoteJudged += OnNoteJudged;
    }

    private void OnDisable()
    {
        if (game != null) game.NoteJudged -= OnNoteJudged;
    }

    // 바닥에 눕힌 Quad
    private Renderer CreateQuad(string quadName, Material material, int order)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = quadName;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingOrder = order;
        go.SetActive(false);
        return renderer;
    }

    private LineRenderer CreateRing(string ringName)
    {
        var ring = new GameObject(ringName).AddComponent<LineRenderer>();
        ring.transform.SetParent(transform, false);
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = Segments;
        ring.widthMultiplier = ringWidth;
        ring.sharedMaterial = ringMaterial;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ring.receiveShadows = false;

        // 반지름 1 원을 만들고 크기는 scale로 조절
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
        }
        ring.gameObject.SetActive(false);
        return ring;
    }

    private void LateUpdate()
    {
        UpdateBursts();

        if (game == null || !game.IsPlaying)
        {
            HideAll();
            return;
        }

        double now = game.SongTime;
        float tolerance = game.AimTolerance;
        int shown = 0;
        Vector3 nextTarget = Vector3.zero;
        bool hasNext = false;

        for (int i = game.NextIndex; i < game.NoteCount && shown < maxNotes; i++)
        {
            if (game.IsNoteJudged(i)) continue;

            float remain = (float)(game.GetNoteTime(i) - now);
            if (remain > showAhead) break;

            Vector3 target = game.GetNoteTarget(i);
            bool first = !hasNext;
            if (first)
            {
                nextTarget = target;
                hasNext = true;
            }

            float progress = Mathf.Clamp01(remain / showAhead);
            float radius = tolerance * Mathf.Lerp(1f, approachScale, progress);
            bool inTiming = Mathf.Abs(remain) <= game.PerfectWindow * 1.5f;

            ShowNote(shown, target, tolerance, radius, progress, inTiming, first);
            shown++;
        }

        for (int i = shown; i < maxNotes; i++)
        {
            targetRings[i].gameObject.SetActive(false);
            approachRings[i].gameObject.SetActive(false);
            if (discs[i] != null) discs[i].gameObject.SetActive(false);
        }

        // 썰매 좌우 위치를 다음 굴뚝 높이에 찍는다.
        if (hasNext && sleigh != null)
        {
            Vector3 aim = new Vector3(sleigh.AimPoint.x, nextTarget.y, sleigh.CurrentZ);
            Place(aimDot, aim, aimDotRadius, aimColor);

            dropLine.gameObject.SetActive(true);
            dropLine.SetPosition(0, new Vector3(aim.x, sleigh.transform.position.y, aim.z));
            dropLine.SetPosition(1, aim);
            dropLine.SetPropertyBlock(block);
        }
        else
        {
            aimDot.gameObject.SetActive(false);
            dropLine.gameObject.SetActive(false);
        }
    }

    private void ShowNote(int slot, Vector3 target, float tolerance, float radius,
        float progress, bool inTiming, bool first)
    {
        // 바로 다음 집만 진하게
        float alpha = first ? 1f : 0.45f;
        float pulse = 1f + 0.03f * Mathf.Sin(Time.time * 8f);
        float pop = inTiming ? 1.08f : 1f;

        if (discs[slot] != null)
        {
            Color disc = inTiming ? discTimingColor : discColor;
            disc.a *= alpha;
            PlaceQuad(discs[slot], target + Vector3.up * 0.02f, tolerance / DiscRadius * pop, disc);
        }

        Color ring = inTiming ? Color.Lerp(targetColor, Color.white, 0.35f) : targetColor;
        ring.a = alpha;
        PlaceQuad(targetRings[slot], target + Vector3.up * 0.04f, tolerance / BevelRadius * pulse * pop, ring);

        // 가까워질수록 흰색 → 금색
        Color approach = inTiming ? timingColor : Color.Lerp(targetColor, approachColor, progress);
        approach.a = alpha * Mathf.Lerp(1f, 0.55f, progress);
        PlaceQuad(approachRings[slot], target + Vector3.up * 0.06f, radius / ThinRadius, approach);
    }

    private void PlaceQuad(Renderer quad, Vector3 position, float radius, Color color)
    {
        quad.gameObject.SetActive(true);
        quad.transform.position = position;
        quad.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
        block.Clear();
        block.SetColor(ColorId, color);
        block.SetColor(BaseColorId, color);
        quad.SetPropertyBlock(block);
    }

    private void Place(Renderer ring, Vector3 position, float radius, Color color)
    {
        ring.gameObject.SetActive(true);
        ring.transform.position = position;
        ring.transform.localScale = new Vector3(radius, 1f, radius);

        block.Clear();
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);
        ring.SetPropertyBlock(block);
    }

    private void OnNoteJudged(Vector3 target, RhythmGame.Judgement result)
    {
        if (burstRingMaterial == null || game == null) return;

        Burst burst = null;
        foreach (Burst b in bursts)
            if (b.age < 0f) { burst = b; break; }
        if (burst == null)
        {
            burst = new Burst
            {
                ring = CreateQuad("Judge Ring", burstRingMaterial, 3),
                mark = missMarkMaterial != null ? CreateQuad("Miss Mark", missMarkMaterial, 4) : null
            };
            bursts.Add(burst);
        }

        burst.position = target + Vector3.up * 0.08f;
        burst.radius = game.AimTolerance;
        burst.age = 0f;
        burst.miss = result == RhythmGame.Judgement.Miss;
        burst.perfect = result == RhythmGame.Judgement.Perfect;
        burst.color = result switch
        {
            RhythmGame.Judgement.Perfect => perfectColor,
            RhythmGame.Judgement.Great => greatColor,
            RhythmGame.Judgement.Good => goodColor,
            RhythmGame.Judgement.Bad => badColor,
            _ => missColor
        };
    }

    private void UpdateBursts()
    {
        foreach (Burst b in bursts)
        {
            if (b.age < 0f) continue;
            b.age += Time.deltaTime;
            float t = b.age / burstTime;
            if (t >= 1f)
            {
                b.age = -1f;
                b.ring.gameObject.SetActive(false);
                if (b.mark != null) b.mark.gameObject.SetActive(false);
                continue;
            }

            // 맞히면 밖으로 퍼지고 Miss는 안으로 줄어든다.
            float ease = 1f - (1f - t) * (1f - t);
            float grow = b.miss ? Mathf.Lerp(1.1f, 0.7f, ease) : Mathf.Lerp(1f, b.perfect ? 2f : 1.6f, ease);
            Color c = b.perfect ? Color.Lerp(Color.white, b.color, Mathf.Clamp01(t * 3f)) : b.color;
            c.a = 1f - t;
            PlaceQuad(b.ring, b.position, b.radius * grow / BurstRadius, c);

            if (b.mark != null)
            {
                if (b.miss)
                {
                    Color x = b.color;
                    x.a = 1f - t * t;
                    PlaceQuad(b.mark, b.position + Vector3.up * 0.02f, b.radius * Mathf.Lerp(0.9f, 1f, ease), x);
                }
                else b.mark.gameObject.SetActive(false);
            }
        }
    }

    private void HideAll()
    {
        if (targetRings == null) return;
        for (int i = 0; i < maxNotes; i++)
        {
            targetRings[i].gameObject.SetActive(false);
            approachRings[i].gameObject.SetActive(false);
            if (discs[i] != null) discs[i].gameObject.SetActive(false);
        }
        aimDot.gameObject.SetActive(false);
        dropLine.gameObject.SetActive(false);
    }
}
