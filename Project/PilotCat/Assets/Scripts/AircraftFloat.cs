using UnityEngine;

public class AircraftFloat : MonoBehaviour
{
    [Header("Floating Motion")]
    public float bobSpeed = 1.8f;
    public float bobAmount = 0.14f;
    public float tiltAmount = 3.5f;

    [Header("Propeller (Optional)")]
    public Transform propeller;
    public Vector3 spinAxis = Vector3.forward;
    public float spinSpeed = 1400f;

    private Vector3 startPos;
    private Quaternion startRot;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
    }

    void Update()
    {
        float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        transform.localPosition = startPos + Vector3.up * yOffset;

        float pitch = Mathf.Sin(Time.time * bobSpeed * 0.8f) * tiltAmount;
        float roll = Mathf.Cos(Time.time * bobSpeed) * tiltAmount;
        transform.localRotation = startRot * Quaternion.Euler(pitch, 0f, roll);

        if (propeller != null)
            propeller.Rotate(spinAxis, spinSpeed * Time.deltaTime, Space.Self);
    }
}