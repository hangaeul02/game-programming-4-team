using UnityEngine;

public class GiftBagSway : MonoBehaviour
{
    [Header("큰 보따리")]
    [SerializeField] private Transform bagPivot;

    [Header("보따리 위 선물들")]
    [SerializeField] private Transform[] giftParts;

    [Header("흔들림 설정")]
    [SerializeField, Min(0f)] private float swayAngle = 4f;
    [SerializeField, Min(0f)] private float swaySpeed = 1.6f;
    [SerializeField, Min(0f)] private float verticalBounce = 0.02f;

    [SerializeField] private Vector3 swayAxis = Vector3.forward;

    private Vector3 pivotStartPosition;
    private Quaternion pivotStartRotation;

    private Vector3[] giftStartPositions;
    private Quaternion[] giftStartRotations;

    private bool isReady;

    private void Awake()
    {
        if (bagPivot == null)
        {
            return;
        }

        pivotStartPosition = bagPivot.localPosition;
        pivotStartRotation = bagPivot.localRotation;

        giftStartPositions = new Vector3[giftParts.Length];
        giftStartRotations = new Quaternion[giftParts.Length];

        for (int i = 0; i < giftParts.Length; i++)
        {
            if (giftParts[i] == null)
            {
                continue;
            }

            giftStartPositions[i] = giftParts[i].localPosition;
            giftStartRotations[i] = giftParts[i].localRotation;
        }

        isReady = true;
    }

    private void LateUpdate()
    {
        if (!isReady)
        {
            return;
        }

        float time = Time.time * swaySpeed;
        float angle = Mathf.Sin(time) * swayAngle;
        float bounce = Mathf.Sin(time * 1.4f) * verticalBounce;

        Quaternion swayRotation =
            Quaternion.AngleAxis(angle, swayAxis.normalized);

        Vector3 currentPivotPosition =
            pivotStartPosition + Vector3.up * bounce;

        // 큰 선물 보따리 자체를 흔듦
        bagPivot.localPosition = currentPivotPosition;
        bagPivot.localRotation = swayRotation * pivotStartRotation;

        // 보따리 위의 선물들을 큰 보따리 움직임에 맞춰 함께 이동
        for (int i = 0; i < giftParts.Length; i++)
        {
            if (giftParts[i] == null || giftParts[i] == bagPivot)
            {
                continue;
            }

            Vector3 offset = giftStartPositions[i] - pivotStartPosition;

            giftParts[i].localPosition =
                currentPivotPosition + swayRotation * offset;

            giftParts[i].localRotation =
                swayRotation * giftStartRotations[i];
        }
    }
}