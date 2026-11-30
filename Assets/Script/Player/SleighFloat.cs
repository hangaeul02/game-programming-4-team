using UnityEngine;

public class SleighFloat : MonoBehaviour
{
    [SerializeField, Min(0f)] private float bobHeight = 0.06f;
    [SerializeField, Min(0f)] private float bobSpeed = 1.3f;

    [SerializeField, Min(0f)] private float pitchAngle = 2f;
    [SerializeField, Min(0f)] private float rollAngle = 1f;

    private Vector3 startLocalPosition;
    private Quaternion startLocalRotation;

    private void Awake()
    {
        startLocalPosition = transform.localPosition;
        startLocalRotation = transform.localRotation;
    }

    private void LateUpdate()
    {
        float time = Time.time * bobSpeed;

        float bob = Mathf.Sin(time) * bobHeight;
        float pitch = Mathf.Sin(time) * pitchAngle;
        float roll = Mathf.Cos(time * 0.8f) * rollAngle;

        transform.localPosition = startLocalPosition + Vector3.up * bob;
        transform.localRotation =
            startLocalRotation * Quaternion.Euler(pitch, 0f, roll);
    }
}