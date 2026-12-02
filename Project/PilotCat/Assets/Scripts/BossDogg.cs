using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PilotCat.Core;

// BossDogg himself. BossFight builds him at runtime and adds this script, so there
// is no prefab to set up: all the tuning lives on the BossFight object.
// He rises in, stays on the right, dodges the player's bullets, fires aimed
// streams of bullets, flashes when hit and blows up when beaten.
public class BossDogg : MonoBehaviour
{
    enum Phase { Rising, Fighting, Dying }
    Phase phase = Phase.Rising;

    BossFight fight;
    Transform model;
    Transform player;
    BoxCollider box;
    Health health;

    Vector3 modelBasePos;
    float hitKick;          // pushes the model back a little on each hit
    float dodgeTimer;
    float dodgeTargetY;
    readonly Dictionary<int, bool> bulletDecisions = new Dictionary<int, bool>();
    readonly List<Material> mats = new List<Material>();
    readonly List<Color> baseColors = new List<Color>();

    // Touching him only hurts while he's fighting (not while rising or exploding)
    public bool IsDangerous => phase == Phase.Fighting;
    public float HealthFraction => health.Fraction;
    bool IsEnraged => health.Fraction <= 0.5f;

    public void Setup(BossFight owner, Transform bossModel, Transform playerTransform)
    {
        fight = owner;
        model = bossModel;
        player = playerTransform;
        box = GetComponent<BoxCollider>();
        health = new Health(fight.bossHealth);
        modelBasePos = model.localPosition;

        // Remember each material's colour so hit flashes can put it back
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            foreach (Material m in r.materials)
            {
                mats.Add(m);
                baseColors.Add(GetColor(m));
            }
        }
    }

    // ---------- Entrance ----------

    public IEnumerator RiseTo(Vector3 target, float time)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / time);
            transform.position = Vector3.Lerp(start, target, k);
            yield return null;
        }
        transform.position = target;
    }

    public void StartFighting()
    {
        phase = Phase.Fighting;
        StartCoroutine(ShootLoop());
    }

    // ---------- Movement and dodging ----------

    void Update()
    {
        if (phase == Phase.Fighting)
        {
            float dt = Time.deltaTime;
            LookForBullets();

            float wantY, speed;
            if (dodgeTimer > 0f)
            {
                dodgeTimer -= dt;
                wantY = dodgeTargetY;
                speed = fight.dodgeSpeed;
            }
            else
            {
                // Drift toward the player's height with a slow weave
                float playerY = player != null ? player.position.y : 0f;
                wantY = playerY * 0.6f + Mathf.Sin(Time.time * 0.9f) * 1.2f;
                speed = fight.moveSpeed;
            }

            Vector3 pos = transform.position;
            pos.y = Mathf.MoveTowards(pos.y, Mathf.Clamp(wantY, fight.bossMinY, fight.bossMaxY), speed * dt);
            transform.position = pos;
        }

        hitKick = Mathf.MoveTowards(hitKick, 0f, Time.deltaTime * 2f);
        if (model != null)
        {
            model.localPosition = modelBasePos + Vector3.right * hitKick;
            model.localRotation = Quaternion.Euler(fight.bossModelRotation); // lets you fix his facing live
        }
    }

    void LookForBullets()
    {
        if (dodgeTimer > 0f) return;
        if (bulletDecisions.Count > 200) bulletDecisions.Clear();

        float halfH = box.size.y * 0.5f;
        float y = transform.position.y;

        foreach (Bullet b in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
        {
            Vector3 bp = b.transform.position;
            float ahead = transform.position.x - bp.x;
            if (ahead <= 0f || ahead > fight.dodgeLookAhead) continue;   // behind him or still far away
            if (Mathf.Abs(bp.y - y) > halfH + 0.3f) continue;            // going to miss anyway

            // Decide once per bullet whether he reacts, so he isn't perfect
            int id = b.GetInstanceID();
            bool willDodge;
            if (!bulletDecisions.TryGetValue(id, out willDodge))
            {
                float chance = fight.dodgeChance + (IsEnraged ? 0.15f : 0f);
                willDodge = Random.value < chance;
                bulletDecisions[id] = willDodge;
            }
            if (!willDodge) continue;

            // Move away from the bullet, toward whichever side has room
            float upTarget = bp.y + halfH + 0.6f;
            float downTarget = bp.y - halfH - 0.6f;
            bool goUp = bp.y < y;
            if (goUp && upTarget > fight.bossMaxY) goUp = false;
            else if (!goUp && downTarget < fight.bossMinY) goUp = true;

            dodgeTargetY = goUp ? upTarget : downTarget;
            dodgeTimer = 0.6f;
            return;
        }
    }

    // ---------- Shooting ----------

    IEnumerator ShootLoop()
    {
        yield return new WaitForSeconds(0.8f);

        while (phase == Phase.Fighting)
        {
            // Aim once at the start of the stream, so the player can fly out of its path
            int count = Random.Range(fight.burstMin, fight.burstMax + 1);
            Vector3 dir = player != null ? player.position - Muzzle() : Vector3.left;
            dir.z = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.left;

            for (int i = 0; i < count && phase == Phase.Fighting; i++)
            {
                fight.FireBossBullet(Muzzle(), dir);
                yield return new WaitForSeconds(fight.shotSpacing);
            }

            float wait = Random.Range(fight.burstCooldownMin, fight.burstCooldownMax);
            if (IsEnraged) wait *= fight.enragedCooldownScale;
            yield return new WaitForSeconds(wait);
        }
    }

    Vector3 Muzzle()
    {
        return transform.position + Vector3.left * (box.size.x * 0.5f);
    }

    // ---------- Getting hit ----------

    // Called by Bullet. Returns true if the hit counted (so the bullet is used up).
    public bool TakeHit(Vector3 hitPoint)
    {
        if (phase != Phase.Fighting) return false;

        health.TakeDamage(1);
        hitKick = 0.35f;
        fight.OnBossHit(hitPoint, health.Fraction);
        StartCoroutine(Flash());

        if (health.IsDead) StartCoroutine(Die());
        return true;
    }

    IEnumerator Flash()
    {
        SetTint(fight.hitFlashColor);
        yield return new WaitForSeconds(0.07f);
        RestoreTint();
    }

    IEnumerator Die()
    {
        phase = Phase.Dying;
        RestoreTint();
        fight.ClearBossBullets();

        Vector3 start = transform.position;
        Vector3 size = box.size;
        float t = 0f;
        int pops = 0;

        // A chain of explosions while he sinks and tips over
        while (t < 1.8f)
        {
            t += Time.deltaTime;
            if (pops < 12 && t >= pops * 0.13f)
            {
                pops++;
                Vector3 p = transform.position + new Vector3(
                    Random.Range(-0.5f, 0.5f) * size.x,
                    Random.Range(-0.5f, 0.5f) * size.y,
                    0f);
                fight.SpawnHitEffect(p);
            }
            transform.position = start + Vector3.down * (t * t * 2.2f);
            transform.rotation = Quaternion.Euler(0f, 0f, -t * 14f);
            yield return null;
        }

        fight.BossDefeated();
        Destroy(gameObject);
    }

    // ---------- Colour helpers ----------

    void SetTint(Color c)
    {
        foreach (Material m in mats) SetColor(m, c);
    }

    void RestoreTint()
    {
        for (int i = 0; i < mats.Count; i++) SetColor(mats[i], baseColors[i]);
    }

    static Color GetColor(Material m)
    {
        if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
        if (m.HasProperty("_Color")) return m.GetColor("_Color");
        return Color.white;
    }

    static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }
}
