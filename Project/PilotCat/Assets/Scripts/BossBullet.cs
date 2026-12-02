using UnityEngine;

// One of BossDogg's bullets: flies in a straight line and is removed off-screen.
// PlayerMover handles what happens when it hits the plane.
public class BossBullet : MonoBehaviour
{
    public Vector3 velocity;

    void Update()
    {
        transform.position += velocity * Time.deltaTime;

        Vector3 p = transform.position;
        if (p.x < -14f || p.x > 14f || p.y < -9f || p.y > 9f) Destroy(gameObject);
    }
}
