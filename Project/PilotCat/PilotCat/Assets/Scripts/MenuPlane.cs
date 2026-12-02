using UnityEngine;

// Makes the title-screen plane look like it's flying in place:
// a slow bob up and down and a gentle rock of the nose.
public class MenuPlane : MonoBehaviour
{
    public float bobHeight = 0.25f;           // how far it drifts up and down
    public float bobSpeed = 1.2f;
    public float rockAngle = 4f;              // degrees of rocking
    public float rockSpeed = 0.9f;
    public Vector3 rockAxis = Vector3.forward; // try Vector3.right if it rolls instead of pitching

    Vector3 startPos;
    Quaternion startRot;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
    }

    void Update()
    {
        float t = Time.time;
        transform.localPosition = startPos + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight);
        transform.localRotation = startRot * Quaternion.AngleAxis(Mathf.Sin(t * rockSpeed) * rockAngle, rockAxis);
    }
}