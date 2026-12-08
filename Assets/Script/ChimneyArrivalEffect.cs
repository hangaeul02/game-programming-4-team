using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class ChimneyArrivalEffect : MonoBehaviour
{
    [SerializeField] private Material starMaterial;
    [SerializeField, Range(1, 24)] private int starCount = 5;
    [SerializeField, Min(0.05f)] private float lifetime = 0.85f;
    [SerializeField, Min(0.01f)] private float starSize = 0.36f;
    [SerializeField, Min(0.1f)] private float spreadRadius = 2.5f;
    [SerializeField, Min(0f)] private float riseHeight = 1.8f;
    [SerializeField] private float launchHeight = 0.45f;

    private Mesh mesh;
    private GameObject burst;
    private bool playing;

    [ContextMenu("Preview Arrival Effect")]
    public void PlayEffect()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || playing) return;

        Material material = starMaterial;
        Transform ring = transform.Find("GuideRing");
        if (!material && ring && ring.TryGetComponent(out LineRenderer line))
            material = line.sharedMaterial;
        if (!material)
        {
            Debug.LogWarning("Assign Star Material on ChimneyArrivalEffect.", this);
            return;
        }

        if (!mesh) mesh = MakeStar();
        playing = true;
        StartCoroutine(Animate(material));
    }

    private IEnumerator Animate(Material material)
    {
        // A world-space root keeps imported house scales from shrinking the burst.
        burst = new GameObject("Chimney Arrival Stars");
        SceneManager.MoveGameObjectToScene(burst, gameObject.scene);
        burst.transform.position = transform.position + Vector3.up * launchHeight;
        int count = Mathf.Clamp(starCount, 1, 24);
        var stars = new Transform[count];
        var outward = new Vector3[count];
        float phase = Random.Range(0f, 2f * Mathf.PI);
        for (int i = 0; i < count; i++)
        {
            var star = new GameObject("Arrival Star");
            star.layer = gameObject.layer;
            star.transform.SetParent(burst.transform, false);
            star.AddComponent<MeshFilter>().sharedMesh = mesh;
            star.AddComponent<MeshRenderer>().sharedMaterial = material;
            stars[i] = star.transform;
            float angle = phase + i * 2f * Mathf.PI / count;
            outward[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        Camera view = Camera.main;
        float duration = Mathf.Max(0.05f, lifetime);
        for (float age = 0f; age < duration; age += Time.unscaledDeltaTime)
        {
            float t = age / duration;
            float spread = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < count; i++)
            {
                stars[i].localPosition = outward[i] * Mathf.Lerp(0.12f, spreadRadius, spread)
                    + Vector3.up * (riseHeight * spread);
                stars[i].localScale = Vector3.one * starSize * (1f - t * t);
                if (view) stars[i].rotation = view.transform.rotation;
            }
            yield return null;
        }
        ClearBurst();
    }

    private static Mesh MakeStar()
    {
        var vertices = new Vector3[10];
        var triangles = new int[48];
        var colors = new Color32[10];
        var uv = new Vector2[10];
        vertices[8] = Vector3.forward * 0.09f;
        vertices[9] = Vector3.back * 0.09f;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            float radius = i % 2 == 0 ? 0.5f : 0.14f;
            vertices[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            int next = (i + 1) % 8;
            int index = i * 6;
            triangles[index] = 8;
            triangles[index + 1] = i;
            triangles[index + 2] = next;
            triangles[index + 3] = 9;
            triangles[index + 4] = next;
            triangles[index + 5] = i;
        }
        for (int i = 0; i < vertices.Length; i++)
        {
            colors[i] = new Color32(255, 225, 150, 255);
            uv[i] = new Vector2(vertices[i].x + 0.5f, vertices[i].y + 0.5f);
        }
        var star = new Mesh
        {
            name = "Arrival Star",
            vertices = vertices,
            triangles = triangles,
            colors32 = colors,
            uv = uv
        };
        star.RecalculateNormals();
        star.RecalculateBounds();
        return star;
    }

    private void ClearBurst()
    {
        if (burst) Destroy(burst);
        burst = null;
        playing = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ClearBurst();
    }

    private void OnDestroy()
    {
        if (mesh) Destroy(mesh);
    }
}
