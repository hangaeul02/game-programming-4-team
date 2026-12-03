using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChimneyArrivalEffect : MonoBehaviour
{
    [Tooltip("Optional. If empty, the effect uses the gold material on GuideRing.")]
    [SerializeField] private Material starMaterial;
    [SerializeField, Min(1)] private int starCount = 5;
    [SerializeField, Min(0.05f)] private float lifetime = 0.45f;
    [SerializeField, Min(0.01f)] private float starSize = 0.28f;
    [Tooltip("Optional. Enable for physical gifts with a Rigidbody and a Gift tag.")]
    [SerializeField] private bool playOnGiftTrigger;

    private ParticleSystem sparks;
    private Mesh starMesh;
    private readonly HashSet<int> recentGifts = new HashSet<int>();
    private int contactFrame = -1;

    [ContextMenu("Preview Arrival Effect")]
    public void PlayEffect()
    {
        if (!Application.isPlaying || !isActiveAndEnabled) return;
        if (!sparks && !CreateParticles()) return;

        int count = Mathf.Clamp(starCount, 1, 24);
        float phase = Random.Range(0f, 2f * Mathf.PI);
        sparks.Play(false);
        for (int i = 0; i < count; i++)
        {
            float angle = phase + i * 2f * Mathf.PI / count;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var spark = new ParticleSystem.EmitParams
            {
                position = Vector3.up * 0.15f + outward * 0.18f,
                velocity = outward * 0.85f + Vector3.up * Random.Range(1.8f, 2.6f),
                startSize = starSize * Random.Range(0.85f, 1.15f),
                startLifetime = lifetime
            };
            sparks.Emit(spark, 1);
        }
    }

    private bool CreateParticles()
    {
        Material material = starMaterial;
        var guide = transform.Find("GuideRing");
        if (!material && guide && guide.TryGetComponent<LineRenderer>(out var ring))
            material = ring.sharedMaterial;
        if (!material)
        {
            Debug.LogWarning("Place ChimneyArrivalEffect on ChimneyTarget, or assign Star Material.", this);
            return false;
        }

        var child = new GameObject("Arrival Stars");
        child.SetActive(false);
        child.transform.SetParent(transform, false);
        sparks = child.AddComponent<ParticleSystem>();
        var main = sparks.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.05f;
        main.maxParticles = 96;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = sparks.emission;
        emission.enabled = false;
        var shape = sparks.shape;
        shape.enabled = false;
        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f)));

        var renderer = child.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.alignment = ParticleSystemRenderSpace.View;
        starMesh = MakeStar();
        renderer.mesh = starMesh;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        child.SetActive(true);
        return true;
    }

    private static Mesh MakeStar()
    {
        var vertices = new Vector3[10];
        var triangles = new int[48];
        vertices[8] = Vector3.forward * 0.12f;
        vertices[9] = Vector3.back * 0.12f;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            float radius = i % 2 == 0 ? 0.5f : 0.14f;
            vertices[i] = radius * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            int next = (i + 1) % 8;
            int offset = 6 * i;
            triangles[offset] = 8;
            triangles[offset + 1] = i;
            triangles[offset + 2] = next;
            triangles[offset + 3] = 9;
            triangles[offset + 4] = next;
            triangles[offset + 5] = i;
        }
        var mesh = new Mesh { name = "Chimney sparkle", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!playOnGiftTrigger || !isActiveAndEnabled) return;
        Rigidbody gift = other.attachedRigidbody;
        if (!gift || gift.gameObject.tag != "Gift") return;
        // One visual for compound colliders entering during the same frame.
        if (contactFrame != Time.frameCount)
        {
            recentGifts.Clear();
            contactFrame = Time.frameCount;
        }
        if (recentGifts.Add(gift.GetInstanceID())) PlayEffect();
    }

    private void OnDisable()
    {
        recentGifts.Clear();
        if (sparks) sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDestroy()
    {
        if (starMesh) Destroy(starMesh);
    }
}
