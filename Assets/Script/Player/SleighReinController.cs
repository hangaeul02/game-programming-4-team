using System.Collections.Generic;
using UnityEngine;

public class SleighReinController : MonoBehaviour
{
    [Header("공통 설정")]
    [SerializeField] private Material ropeMaterial;
    [SerializeField, Min(0.001f)] private float ropeWidth = 0.02f;
    [SerializeField, Min(0f)] private float sagAmount = 0.15f;

    [Header("썰매 연결 지점")]
    [SerializeField] private Transform towLeft;
    [SerializeField] private Transform towRight;
    [SerializeField] private Transform towRightLeft;
    [SerializeField] private Transform towRightRight;
    [SerializeField] private Transform towLeftLeft;
    [SerializeField] private Transform towLeftRight;
    [SerializeField] private Transform santaHandLeft;
    [SerializeField] private Transform santaHandRight;

    [Header("맨 앞 순록 연결 지점")]
    [SerializeField] private Transform leadHarnessLeft;
    [SerializeField] private Transform leadHarnessRight;
    [SerializeField] private Transform leadNeckLeft;
    [SerializeField] private Transform leadNeckRight;

    [Header("오른쪽 앞 순록 연결 지점")]
    [SerializeField] private Transform rightFrontHarnessLeft;
    [SerializeField] private Transform rightFrontHarnessRight;

    [Header("오른쪽 뒤 순록 연결 지점")]
    [SerializeField] private Transform rightRearHarnessLeft;
    [SerializeField] private Transform rightRearHarnessRight;

    [Header("왼쪽 앞 순록 연결 지점")]
    [SerializeField] private Transform leftFrontHarnessLeft;
    [SerializeField] private Transform leftFrontHarnessRight;

    [Header("왼쪽 뒤 순록 연결 지점")]
    [SerializeField] private Transform leftRearHarnessLeft;
    [SerializeField] private Transform leftRearHarnessRight;

    private readonly List<Rein> reins = new List<Rein>();

    private class Rein
    {
        public Transform startPoint;
        public Transform endPoint;
        public LineRenderer lineRenderer;
    }

    private void Awake()
    {
        Transform reinsRoot = new GameObject("Reins").transform;
        reinsRoot.SetParent(transform);

        CreateRein(reinsRoot, "LeadTow_Left", towLeft, leadHarnessLeft);
        CreateRein(reinsRoot, "LeadTow_Right", towRight, leadHarnessRight);

        CreateRein(reinsRoot, "Control_Left", santaHandLeft, leadNeckLeft);
        CreateRein(reinsRoot, "Control_Right", santaHandRight, leadNeckRight);

        CreateRein(reinsRoot, "RightTow_Left", towRightLeft, rightRearHarnessLeft);
        CreateRein(reinsRoot, "RightTow_Right", towRightRight, rightRearHarnessRight);
        CreateRein(reinsRoot, "RightLink_Left", rightRearHarnessLeft, rightFrontHarnessLeft);
        CreateRein(reinsRoot, "RightLink_Right", rightRearHarnessRight, rightFrontHarnessRight);

        CreateRein(reinsRoot, "LeftTow_Left", towLeftLeft, leftRearHarnessLeft);
        CreateRein(reinsRoot, "LeftTow_Right", towLeftRight, leftRearHarnessRight);
        CreateRein(reinsRoot, "LeftLink_Left", leftRearHarnessLeft, leftFrontHarnessLeft);
        CreateRein(reinsRoot, "LeftLink_Right", leftRearHarnessRight, leftFrontHarnessRight);
    }

    private void LateUpdate()
    {
        foreach (Rein rein in reins)
        {
            if (rein.startPoint == null || rein.endPoint == null)
            {
                continue;
            }

            Vector3 startPosition = rein.startPoint.position;
            Vector3 endPosition = rein.endPoint.position;

            Vector3 middlePosition = (startPosition + endPosition) * 0.5f;
            middlePosition += Vector3.down * sagAmount;

            rein.lineRenderer.SetPosition(0, startPosition);
            rein.lineRenderer.SetPosition(1, middlePosition);
            rein.lineRenderer.SetPosition(2, endPosition);
        }
    }

    private void CreateRein(
        Transform reinsRoot,
        string reinName,
        Transform startPoint,
        Transform endPoint)
    {
        if (startPoint == null || endPoint == null)
        {
            Debug.LogWarning($"{reinName}의 연결 지점이 비어 있습니다.");
            return;
        }

        GameObject reinObject = new GameObject(reinName);
        reinObject.transform.SetParent(reinsRoot);

        LineRenderer lineRenderer = reinObject.AddComponent<LineRenderer>();

        lineRenderer.positionCount = 3;
        lineRenderer.useWorldSpace = true;
        lineRenderer.widthMultiplier = ropeWidth;
        lineRenderer.alignment = LineAlignment.View;
        lineRenderer.material = ropeMaterial;

        Rein rein = new Rein();
        rein.startPoint = startPoint;
        rein.endPoint = endPoint;
        rein.lineRenderer = lineRenderer;

        reins.Add(rein);
    }
}