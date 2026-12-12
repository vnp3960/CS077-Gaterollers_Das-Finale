using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 16f;
    public AudioClip explodeSound;
    public GameObject popEffect;
    [Range(0f, 1f)] public float explodeVolume = 0.4f;

    void Update()
    {
        transform.Translate(Vector3.right * speed * Time.deltaTime, Space.World);

        // Remove it once it's past the right edge of the screen
        if (transform.position.x > 11f) Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        // BossDogg: he handles the damage and effects; the bullet is used up if the hit counted
        BossDogg boss = other.GetComponentInParent<BossDogg>();
        if (boss != null)
        {
            if (boss.TakeHit(transform.position)) Destroy(gameObject);
            return;
        }

        if (other.CompareTag("Hazard"))
        {
            ScoreMultipliers.RegisterKill();

            // Play the boom at the camera so it's always full volume
            if (explodeSound != null)
            {
                AudioSource.PlayClipAtPoint(explodeSound, Camera.main.transform.position, explodeVolume);
            }

            if (popEffect != null) Instantiate(popEffect, other.transform.position, Quaternion.identity);

            Destroy(other.gameObject);
            Destroy(gameObject);
        }
    }
}