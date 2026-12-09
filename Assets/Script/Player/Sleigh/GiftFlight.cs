using System;
using UnityEngine;

// 보따리 입구에서 튀어나온 선물이 포물선으로 날아가 굴뚝에 들어가는 연출.
// 물리 대신 위치를 직접 계산해서 항상 굴뚝에 정확히 도착한다.
public class GiftFlight : MonoBehaviour
{
    private Vector3 start;
    private Vector3 end;
    private Vector3 control;
    private float arcHeight;
    private float duration;
    private float age;
    private Vector3 baseScale;
    private Action onArrive;
    private GameObject trail;

    private Transform mouth;
    private float popTime;
    private float popHeight;
    private float popAge;
    private bool flying;

    // mouth가 있으면 입구에서 popTime 동안 popHeight만큼 튀어 오른 뒤 날아간다.
    public static void Launch(GameObject giftPrefab, GameObject trailPrefab, Transform mouth, Vector3 from, Vector3 to,
        float popTime, float popHeight, float duration, float arcHeight, Action onArrive)
    {
        if (mouth != null) from = mouth.position;
        GameObject gift = Instantiate(giftPrefab, from, UnityEngine.Random.rotation);

        if (gift.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
        foreach (Collider c in gift.GetComponentsInChildren<Collider>()) c.enabled = false;

        GiftFlight flight = gift.AddComponent<GiftFlight>();
        flight.end = to;
        flight.arcHeight = arcHeight;
        flight.duration = Mathf.Max(0.05f, duration);
        flight.baseScale = gift.transform.localScale;
        flight.onArrive = onArrive;
        flight.mouth = mouth;
        flight.popTime = mouth != null ? Mathf.Max(0f, popTime) : 0f;
        flight.popHeight = popHeight;
        gift.transform.localScale = flight.baseScale * 0.2f;

        if (flight.popTime <= 0f) flight.BeginFlight();

        // 꼬리는 선물 회전을 따라가지 않게 따로 두고 위치만 맞춘다.
        if (trailPrefab != null)
            flight.trail = Instantiate(trailPrefab, from, Quaternion.identity);
    }

    private void BeginFlight()
    {
        flying = true;
        start = transform.position;
        control = (start + end) * 0.5f + Vector3.up * arcHeight;
    }

    private void Update()
    {
        transform.Rotate(Vector3.up, 540f * Time.deltaTime, Space.World);

        if (!flying)
        {
            // 입구 기준이라 썰매와 같이 움직인다.
            popAge += Time.deltaTime;
            float p = Mathf.Clamp01(popAge / popTime);
            float ease = 1f - (1f - p) * (1f - p) * (1f - p);
            Vector3 origin = mouth != null ? mouth.position : transform.position;
            transform.position = origin + Vector3.up * (popHeight * ease);
            transform.localScale = baseScale * Mathf.Lerp(0.2f, 1.15f, ease);
            if (trail != null) trail.transform.position = transform.position;
            if (p >= 1f) BeginFlight();
            return;
        }

        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / duration);

        // 2차 베지어
        Vector3 a = Vector3.Lerp(start, control, t);
        Vector3 b = Vector3.Lerp(control, end, t);
        transform.position = Vector3.Lerp(a, b, t);
        if (trail != null) trail.transform.position = transform.position;

        // 끝부분에서 작아지며 굴뚝에 들어간다.
        float grow = popTime > 0f ? 1f : Mathf.Clamp01(t / 0.2f);
        float shrink = 1f - Mathf.Clamp01((t - 0.75f) / 0.25f);
        float size = popTime > 0f ? Mathf.Lerp(1.15f, 1f, Mathf.Clamp01(t / 0.3f)) : 1f;
        transform.localScale = baseScale * size * Mathf.Max(0.05f, Mathf.Min(grow, shrink));

        if (t >= 1f)
        {
            ReleaseTrail();
            onArrive?.Invoke();
            Destroy(gameObject);
        }
    }

    private void ReleaseTrail()
    {
        if (trail == null) return;
        foreach (ParticleSystem ps in trail.GetComponentsInChildren<ParticleSystem>())
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        Destroy(trail, 1f);
        trail = null;
    }

    private void OnDestroy()
    {
        ReleaseTrail();
    }
}
