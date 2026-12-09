// 에디터 전용 도구라서 빌드에서는 빠지도록 감싼다.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SnapHousesToTerrain
{
    [MenuItem("Tools/Map/Snap Selected Houses to Terrain")]
    private static void SnapSelectedHouses()
    {
        Terrain[] terrains = Terrain.activeTerrains;
        int moved = 0;

        foreach (Transform house in Selection.GetTransforms(
                     SelectionMode.TopLevel | SelectionMode.Editable))
        {
            if (!house.gameObject.scene.IsValid()) continue;

            // GroundPoint가 있으면 그 지점이 땅에 닿도록 맞춘다.
            Transform groundPoint = house.Find("GroundPoint");
            Vector3 foot = groundPoint ? groundPoint.position : house.position;

            foreach (Terrain terrain in terrains)
            {
                if (!terrain.terrainData) continue;

                Vector3 origin = terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (foot.x < origin.x || foot.x > origin.x + size.x ||
                    foot.z < origin.z || foot.z > origin.z + size.z)
                    continue;

                float groundY = origin.y + terrain.SampleHeight(foot);
                Undo.RecordObject(house, "Snap House to Terrain");
                house.position += Vector3.up * (groundY - foot.y);
                PrefabUtility.RecordPrefabInstancePropertyModifications(house);
                moved++;
                break;
            }
        }

        Debug.Log($"터레인에 맞춘 집: {moved}채");
    }
}
#endif
