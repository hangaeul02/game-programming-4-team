using UnityEngine;
using UnityEngine.InputSystem;

// 썰매 이동과 선물 투하. 앞뒤(X)는 음악 시간, 좌우(Z)는 입력으로 정한다.
// 썰매는 X+ 방향을 보도록 Y 회전 90으로 둔다.
[RequireComponent(typeof(PlayerInput))]
public class SleighRunner : MonoBehaviour
{
    [SerializeField] private RhythmGame game;

    [Header("좌우 이동")]
    [SerializeField, Min(0f)] private float lateralSpeed = 30f;
    [SerializeField, Min(0.01f)] private float lateralSmoothTime = 0.08f;
    [SerializeField] private float minZ = 455f;
    [SerializeField] private float maxZ = 541f;

    [Header("높이")]
    // 다음 굴뚝 기준 비행 높이
    [SerializeField, Min(0f)] private float flyHeight = 8f;
    [SerializeField, Min(0.01f)] private float heightSmoothTime = 0.5f;

    [Header("선물")]
    [SerializeField] private GameObject giftPrefab;
    [SerializeField] private Transform dropPoint;
    // 비어 있으면 dropPoint를 쓴다.
    [SerializeField] private Transform bagPoint;
    [SerializeField] private GameObject giftTrailPrefab;
    [SerializeField, Min(0.1f)] private float giftLifetime = 3f;
    [SerializeField, Min(0.05f)] private float flightTime = 0.35f;
    [SerializeField, Min(0f)] private float flightArc = 4f;

    [Header("보따리 연출")]
    // 비어 있으면 bagPoint에서 바로 날아간다.
    [SerializeField] private BagKick bagKick;
    [SerializeField] private GameObject bagBurstPrefab;
    [SerializeField, Min(0f)] private float popTime = 0.12f;
    [SerializeField, Min(0f)] private float popHeight = 1.5f;

    [Header("선물 도착 박자")]
    // 켜면 선물이 "맞힌 박 + arrivalDelay"에 굴뚝에 닿도록 비행 시간을 매번 계산한다.
    [SerializeField] private bool syncArrivalToBeat;
    [SerializeField, Min(0.1f)] private float arrivalDelay = 0.3f;

    private float horizontalInput;
    private float currentZ;
    private float lateralVelocity;
    private float currentY;
    private float heightVelocity;
    // 루트는 순록 쪽이라 판정은 보따리 위치로 한다.
    private Vector3 aimOffset;

    public Vector3 AimPoint => transform.position + aimOffset;
    public float CurrentZ => currentZ;

    private void Awake()
    {
        Transform reference = bagPoint != null ? bagPoint : transform;
        aimOffset = reference.position - transform.position;
        aimOffset.y = 0f;
        currentZ = AimPoint.z;
        currentY = transform.position.y;

        // 위치를 직접 정하므로 물리 보간은 끈다.
        if (TryGetComponent(out Rigidbody body))
        {
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
        }
    }

    public void OnMove(InputValue value)
    {
        horizontalInput = value.Get<Vector2>().x;
    }

    public void OnDrop()
    {
        if (game == null || !game.IsPlaying) return;

        bool judged = game.TryHit(AimPoint,
            out RhythmGame.Judgement result, out Transform house, out Vector3 target);

        if (bagKick != null) bagKick.Kick();

        if (judged && result != RhythmGame.Judgement.Miss)
        {
            Transform mouth = bagKick != null ? bagKick.Mouth : null;
            Transform from = mouth != null ? mouth : (bagPoint != null ? bagPoint : dropPoint);

            // 썰매를 따라가도록 입구에 붙인다.
            if (bagBurstPrefab != null && from != null)
                Instantiate(bagBurstPrefab, from.position, Quaternion.identity, from);

            float pop = popTime;
            float flight = flightTime;
            if (syncArrivalToBeat)
            {
                float total = (float)(game.LastHitNoteTime + arrivalDelay - game.SongTime);
                total = Mathf.Max(0.12f, total);
                pop = Mathf.Min(popTime, total * 0.3f);
                flight = total - pop;
            }

            if (giftPrefab != null && from != null)
            {
                GiftFlight.Launch(giftPrefab, giftTrailPrefab, mouth, from.position, target,
                    pop, popHeight, flight, flightArc,
                    () => game.PlayArrival(house, target, result));
            }
            else
            {
                game.PlayArrival(house, target, result);
            }
            return;
        }

        // 빗나가면 그냥 떨어뜨린다.
        if (giftPrefab != null && dropPoint != null)
        {
            GameObject gift = Instantiate(giftPrefab, dropPoint.position, dropPoint.rotation);
            Destroy(gift, giftLifetime);
        }
    }

    private void Update()
    {
        if (game == null || !game.IsPlaying) return;

        // X+를 볼 때 오른쪽이 -Z
        float targetZ = currentZ - horizontalInput * lateralSpeed * lateralSmoothTime * 4f;
        currentZ = Mathf.SmoothDamp(currentZ, targetZ, ref lateralVelocity,
            lateralSmoothTime, lateralSpeed);
        currentZ = Mathf.Clamp(currentZ, minZ, maxZ);

        if (game.TryGetUpcomingTarget(out Vector3 next))
            currentY = Mathf.SmoothDamp(currentY, next.y + flyHeight, ref heightVelocity, heightSmoothTime);

        Vector3 position = transform.position;
        position.y = currentY;
        position.x = game.SleighX - aimOffset.x;
        position.z = currentZ - aimOffset.z;
        transform.position = position;
    }
}
