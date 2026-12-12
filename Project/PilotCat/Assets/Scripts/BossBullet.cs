using UnityEngine;

// One of BossDogg's bullets: flies in a straight line (or optional sine wave) and is removed off-screen.
// PlayerMover handles what happens when it hits the plane.
public class BossBullet : MonoBehaviour
{
    public Vector3 velocity;
    public float waveAmplitude = 0f;
    public float waveFrequency = 6f;

    float age;
    Vector3 perp;

    void Start()
    {
        Vector3 dir = velocity.sqrMagnitude > 0.001f ? velocity.normalized : Vector3.left;
        perp = new Vector3(-dir.y, dir.x, 0f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;

        transform.position += velocity * dt;

        if (waveAmplitude > 0f)
        {
            float waveOffset = Mathf.Cos(age * waveFrequency) * waveAmplitude * waveFrequency * dt;
            transform.position += perp * waveOffset;
        }

        Vector3 p = transform.position;
        if (p.x < -14f || p.x > 14f || p.y < -9f || p.y > 9f) Destroy(gameObject);
    }
}