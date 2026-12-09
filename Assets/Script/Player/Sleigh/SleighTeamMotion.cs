using System.Collections;
using UnityEngine;

// 좌우 이동 시 앞 순록부터 차례로 방향을 틀고 썰매가 따라오게 한다.
// 판정 위치가 바뀌지 않도록 루트는 두고 모델(body)만 기울인다.
[DefaultExecutionOrder(10)]
public class SleighTeamMotion : MonoBehaviour
{
    [Header("대상")]
    [SerializeField] private Transform body;
    [SerializeField] private Transform[] reindeers;

    [Header("기울기")]
    // SleighRunner의 lateralSpeed와 맞춘다.
    [SerializeField, Min(0.1f)] private float referenceSpeed = 30f;
    [SerializeField] private float maxYaw = 12f;
    [SerializeField] private float maxRoll = 8f;
    [SerializeField, Min(0.01f)] private float bodySmoothTime = 0.22f;

    [Header("순록 무리")]
    // 뒤 줄로 갈수록 rowDelay만큼 늦게 반응한다.
    [SerializeField, Min(0.01f)] private float leadSmoothTime = 0.06f;
    [SerializeField, Min(0f)] private float rowDelay = 0.08f;
    [SerializeField] private float leadExtraYaw = 10f;
    [SerializeField] private float leadSwing = 0.5f;

    [Header("달리기 애니메이션")]
    // 순록끼리 걸음이 똑같아 보이지 않게
    [SerializeField, Range(0f, 0.2f)] private float speedJitter = 0.06f;

    private Vector3 lastPosition;
    private float steer;
    private float bodyYaw;
    private float bodyYawVelocity;
    private float bodyRoll;
    private float bodyRollVelocity;
    private Quaternion bodyBaseRotation;

    private Vector3[] basePositions;
    private Quaternion[] baseRotations;
    private float[] front;
    private float[] values;
    private float[] velocities;

    private void Awake()
    {
        lastPosition = transform.position;
        if (body != null) bodyBaseRotation = body.localRotation;

        int count = reindeers != null ? reindeers.Length : 0;
        basePositions = new Vector3[count];
        baseRotations = new Quaternion[count];
        front = new float[count];
        values = new float[count];
        velocities = new float[count];

        // 맨 앞 1, 맨 뒤 0
        float minZ = float.MaxValue, maxZ = float.MinValue;
        for (int i = 0; i < count; i++)
        {
            if (reindeers[i] == null) continue;
            basePositions[i] = reindeers[i].localPosition;
            baseRotations[i] = reindeers[i].localRotation;
            minZ = Mathf.Min(minZ, basePositions[i].z);
            maxZ = Mathf.Max(maxZ, basePositions[i].z);
        }
        for (int i = 0; i < count; i++)
            front[i] = maxZ > minZ ? Mathf.InverseLerp(minZ, maxZ, basePositions[i].z) : 1f;
    }

    private IEnumerator Start()
    {
        // Animator가 첫 상태에 들어간 뒤 재생 위치를 흩어 놓는다.
        yield return null;
        if (reindeers == null) yield break;

        for (int i = 0; i < reindeers.Length; i++)
        {
            if (reindeers[i] == null) continue;
            Animator animator = reindeers[i].GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null) continue;

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            float phase = Mathf.Repeat(i * 0.37f + 0.13f, 1f);
            animator.Play(state.fullPathHash, 0, phase);
            animator.speed = 1f + Mathf.Lerp(-speedJitter, speedJitter, Mathf.Repeat(i * 0.61f, 1f));
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        // 순간이동은 무시
        if (delta.sqrMagnitude < 25f)
        {
            float lateral = Vector3.Dot(delta / dt, transform.right);
            steer = Mathf.Clamp(lateral / referenceSpeed, -1f, 1f);
        }

        if (body != null)
        {
            bodyYaw = Mathf.SmoothDamp(bodyYaw, steer * maxYaw, ref bodyYawVelocity, bodySmoothTime);
            bodyRoll = Mathf.SmoothDamp(bodyRoll, -steer * maxRoll, ref bodyRollVelocity, bodySmoothTime);
            body.localRotation = bodyBaseRotation * Quaternion.Euler(0f, bodyYaw, bodyRoll);
        }

        if (reindeers == null) return;
        for (int i = 0; i < reindeers.Length; i++)
        {
            if (reindeers[i] == null) continue;

            float smooth = leadSmoothTime + rowDelay * (1f - front[i]);
            values[i] = Mathf.SmoothDamp(values[i], steer, ref velocities[i], smooth);

            // 몸통이 이미 돈 만큼 빼고, 앞 순록일수록 더 많이 꺾는다.
            float yaw = values[i] * (maxYaw + leadExtraYaw * front[i]) - bodyYaw;
            float swing = values[i] * leadSwing * front[i];

            reindeers[i].localPosition = basePositions[i] + Vector3.right * swing;
            reindeers[i].localRotation = Quaternion.Euler(0f, yaw, 0f) * baseRotations[i];
        }
    }

    private void OnDisable()
    {
        if (body != null) body.localRotation = bodyBaseRotation;
        if (reindeers == null || basePositions == null) return;
        for (int i = 0; i < reindeers.Length; i++)
        {
            if (reindeers[i] == null) continue;
            reindeers[i].localPosition = basePositions[i];
            reindeers[i].localRotation = baseRotations[i];
        }
    }
}
