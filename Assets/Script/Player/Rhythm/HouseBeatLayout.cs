using UnityEngine;

// House 아래 집을 일정한 BPM 패턴으로 배치한다. (컴포넌트 우클릭 메뉴에서 실행)
// 노트 시간은 집 X 위치로 계산되므로 "박자 시각 × 썰매 속도"에 놓으면 박자에 맞는다.
public class HouseBeatLayout : MonoBehaviour
{
    [Header("곡 정보")]
    [SerializeField, Min(30f)] private float bpm = 120f;
    // RhythmGame의 firstNoteTime과 같아야 한다.
    [SerializeField, Min(0f)] private float firstBeatTime = 1f;
    // 이 시각 뒤의 집은 끈다. 0이면 모두 사용
    [SerializeField, Min(0f)] private float songLength = 0f;

    [Header("배치 패턴")]
    // 다음 집까지 박자 수 (반복)
    [SerializeField] private float[] beatGaps = { 2f, 2f, 1f, 1f, 2f };
    // 좌우(Z) 위치 (반복)
    [SerializeField] private float[] lanes = { 498f, 480f, 516f, 498f, 470f, 526f };

    // 다음 집까지 좌우 이동 거리를 "이 속도 × 시간" 이내로 제한한다.
    [SerializeField, Min(1f)] private float maxLateralSpeed = 15f;

    [Header("참조")]
    // RhythmGame의 sleighSpeed와 같아야 한다.
    [SerializeField, Min(0.1f)] private float sleighSpeed = 20f;

#if UNITY_EDITOR
    [ContextMenu("Lay Out Houses On Beats")]
    public void LayOut()
    {
        if (transform.childCount == 0 || beatGaps.Length == 0 || lanes.Length == 0) return;
        UnityEditor.Undo.RegisterFullObjectHierarchyUndo(gameObject, "Lay Out Houses");

        // 기존 첫 집 X를 기준으로 삼는다.
        float firstX = float.MaxValue;
        foreach (Transform house in transform) firstX = Mathf.Min(firstX, house.position.x);

        float beat = 60f / bpm;
        float time = firstBeatTime;
        float prevTime = time;
        float prevZ = lanes[0];
        int index = 0;

        foreach (Transform house in transform)
        {
            if (index > 0) time += beatGaps[(index - 1) % beatGaps.Length] * beat;

            Vector3 p = house.position;
            p.x = firstX + sleighSpeed * (time - firstBeatTime);
            float z = lanes[index % lanes.Length];
            if (index > 0)
            {
                float reach = maxLateralSpeed * (time - prevTime);
                z = Mathf.Clamp(z, prevZ - reach, prevZ + reach);
            }
            p.z = z;
            prevZ = z;
            prevTime = time;
            house.position = p;
            SnapToTerrain(house);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(house);

            bool inSong = songLength <= 0f || time <= songLength;
            house.gameObject.SetActive(inSong);
            index++;
        }

        Debug.Log($"집 {index}채 배치 (BPM {bpm})", this);
    }

    // GroundPoint(없으면 집 기준점)를 지형 높이에 맞춘다.
    private static void SnapToTerrain(Transform house)
    {
        Transform groundPoint = house.Find("GroundPoint");
        Vector3 foot = groundPoint ? groundPoint.position : house.position;
        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            if (!terrain.terrainData) continue;
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            if (foot.x < origin.x || foot.x > origin.x + size.x ||
                foot.z < origin.z || foot.z > origin.z + size.z)
                continue;
            float groundY = origin.y + terrain.SampleHeight(foot);
            house.position += Vector3.up * (groundY - foot.y);
            return;
        }
    }
#endif
}
