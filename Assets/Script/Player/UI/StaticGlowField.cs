using UnityEngine;

// 길가 전구·장식 불빛. 저장된 위치에 파티클을 한 번에 뿌린다. (실시간 조명 없이 가볍게)
[RequireComponent(typeof(ParticleSystem))]
public class StaticGlowField : MonoBehaviour
{
    [SerializeField] private Vector3[] points = new Vector3[0];
    [SerializeField] private Color[] colors = new Color[0];
    [SerializeField] private float[] sizes = new float[0];
    // 0이면 깜빡이지 않음
    [SerializeField, Range(0f, 1f)] private float twinkle = 0.35f;
    [SerializeField, Min(0f)] private float twinkleSpeed = 2.5f;

    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;
    private float[] phases;

    private void Start()
    {
        ps = GetComponent<ParticleSystem>();
        var main = ps.main;
        main.maxParticles = Mathf.Max(main.maxParticles, points.Length);

        var emit = new ParticleSystem.EmitParams();
        for (int i = 0; i < points.Length; i++)
        {
            emit.position = points[i];
            emit.startColor = i < colors.Length ? colors[i] : Color.white;
            emit.startSize = i < sizes.Length ? sizes[i] : 1f;
            emit.startLifetime = 100000f;
            emit.velocity = Vector3.zero;
            ps.Emit(emit, 1);
        }

        particles = new ParticleSystem.Particle[points.Length];
        phases = new float[points.Length];
        for (int i = 0; i < phases.Length; i++) phases[i] = Mathf.Repeat(i * 0.618f, 1f) * Mathf.PI * 2f;
    }

    private void LateUpdate()
    {
        if (twinkle <= 0f || ps == null || particles == null) return;
        int count = ps.GetParticles(particles);
        float time = Time.time * twinkleSpeed;
        for (int i = 0; i < count && i < points.Length; i++)
        {
            Color c = i < colors.Length ? colors[i] : Color.white;
            float k = 1f - twinkle * (0.5f + 0.5f * Mathf.Sin(time + phases[i]));
            particles[i].startColor = new Color(c.r, c.g, c.b, c.a * k);
        }
        ps.SetParticles(particles, count);
    }
}
