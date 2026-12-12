using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PilotCat.Core;

public class BossDogg : MonoBehaviour
{
    [Tooltip("The boss model (the child). Leave empty to use the first child.")]
    public Transform model;

    enum Phase { Rising, Fighting, Dying }
    Phase phase = Phase.Rising;

    BossFight fight;
    Transform player;
    Collider[] hitboxes;
    Health health;

    Vector3 modelBasePos;
    float homeX;
    float currentXOffset;
    float hitKick;          // pushes the model back a little on each hit
    float dodgeTimer;
    float dodgeTargetY;
    bool isLunging;
    bool enrageTriggered;
    int nextDropThreshold = 3; // drops cargo at 75% (3/4), 50% (2/4), and 25% (1/4) HP

    readonly Dictionary<Bullet, bool> bulletDecisions = new Dictionary<Bullet, bool>();
    readonly List<Material> mats = new List<Material>();
    readonly List<Color> baseColors = new List<Color>();

    public bool IsDangerous => phase == Phase.Fighting;
    public float HealthFraction => health.Fraction;
    bool IsEnraged => health.Fraction <= 0.5f;

    public void Setup(BossFight owner, Transform playerTransform)
    {
        fight = owner;
        player = playerTransform;

        foreach (MeshCollider mc in GetComponentsInChildren<MeshCollider>(true))
        {
            Destroy(mc);
        }

        var validColliders = new List<Collider>();
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
        {
            if (c is MeshCollider) continue;
            c.isTrigger = true;
            validColliders.Add(c);
        }
        hitboxes = validColliders.ToArray();
        if (hitboxes.Length == 0) Debug.LogWarning("BossDogg: the prefab has no collider, so bullets can't hit him");

        health = new Health(fight.bossHealth);
        if (model == null && transform.childCount > 0) model = transform.GetChild(0);
        if (model != null) modelBasePos = model.localPosition;

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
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
        homeX = target.x;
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
        StartCoroutine(AttackLoop());
    }

    // ---------- Movement and dodging ----------

    void Update()
    {
        if (fight == null) return;

        if (phase == Phase.Fighting)
        {
            float dt = Time.deltaTime;
            if (!isLunging)
                LookForBullets();

            float wantY, speed;
            if (dodgeTimer > 0f && !isLunging)
            {
                dodgeTimer -= dt;
                wantY = dodgeTargetY;
                speed = fight.dodgeSpeed;
            }
            else
            {
                float playerY = player != null ? player.position.y : 0f;
                float weaveFreq = IsEnraged ? 1.45f : 0.9f;
                float weaveAmp = IsEnraged ? 1.55f : 1.2f;
                wantY = playerY * 0.6f + Mathf.Sin(Time.time * weaveFreq) * weaveAmp;
                speed = IsEnraged ? fight.moveSpeed * 1.25f : fight.moveSpeed;
            }

            Vector3 pos = transform.position;
            pos.x = homeX + currentXOffset;
            pos.y = Mathf.MoveTowards(pos.y, Mathf.Clamp(wantY, fight.bossMinY, fight.bossMaxY), speed * dt);
            transform.position = pos;
        }

        hitKick = Mathf.MoveTowards(hitKick, 0f, Time.deltaTime * 2f);
        if (model != null) model.localPosition = modelBasePos + Vector3.right * hitKick;
    }

    void LookForBullets()
    {
        if (dodgeTimer > 0f) return;
        if (bulletDecisions.Count > 200) bulletDecisions.Clear();

        Bounds hb = Hitbox();
        float halfH = hb.extents.y;
        float y = hb.center.y;

        foreach (Bullet b in FindObjectsByType<Bullet>())
        {
            Vector3 bp = b.transform.position;
            float ahead = hb.center.x - bp.x;
            if (ahead <= 0f || ahead > fight.dodgeLookAhead) continue;
            if (Mathf.Abs(bp.y - y) > halfH + 0.3f) continue;

            bool willDodge;
            if (!bulletDecisions.TryGetValue(b, out willDodge))
            {
                float chance = fight.dodgeChance + (IsEnraged ? 0.15f : 0f);
                willDodge = Random.value < chance;
                bulletDecisions[b] = willDodge;
            }
            if (!willDodge) continue;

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

    // ---------- Multi-Pattern Attack Rotation ----------

    IEnumerator AttackLoop()
    {
        yield return new WaitForSeconds(0.8f);
        int patternIndex = 0;

        while (phase == Phase.Fighting)
        {
            if (IsEnraged)
            {
                // Phase 2 cycles: 5-Way Fan -> Sine-Wave Barrage -> Charge Lunge + Spread -> Aimed Stream
                switch (patternIndex % 4)
                {
                    case 0:
                        yield return StartCoroutine(FireFanSpread(5, 36f));
                        break;
                    case 1:
                        yield return StartCoroutine(FireWaveBarrage());
                        break;
                    case 2:
                        yield return StartCoroutine(ChargeLungeAttack());
                        break;
                    case 3:
                        yield return StartCoroutine(FireAimedBurst());
                        break;
                }
            }
            else
            {
                // Phase 1 cycles: Aimed Stream -> 3-Way Fan -> Charge Lunge
                switch (patternIndex % 3)
                {
                    case 0:
                        yield return StartCoroutine(FireAimedBurst());
                        break;
                    case 1:
                        yield return StartCoroutine(FireFanSpread(3, 26f));
                        break;
                    case 2:
                        yield return StartCoroutine(ChargeLungeAttack());
                        break;
                }
            }

            patternIndex++;

            float wait = Random.Range(fight.burstCooldownMin, fight.burstCooldownMax);
            if (IsEnraged) wait *= fight.enragedCooldownScale;
            yield return new WaitForSeconds(wait);
        }
    }

    IEnumerator FireAimedBurst()
    {
        int count = Random.Range(fight.burstMin, fight.burstMax + 1);
        Vector3 dir = AimDirection();

        for (int i = 0; i < count && phase == Phase.Fighting; i++)
        {
            fight.FireBossBullet(Muzzle(), dir);
            yield return new WaitForSeconds(fight.shotSpacing);
        }
    }

    IEnumerator FireFanSpread(int wayCount, float totalAngleDeg)
    {
        // Brief telegraph flash before firing a wide fan
        SetTint(Color.yellow);
        yield return new WaitForSeconds(0.22f);
        RestoreTint();

        if (phase != Phase.Fighting) yield break;

        Vector3 baseDir = AimDirection();
        float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
        float startAngle = baseAngle - totalAngleDeg * 0.5f;
        float step = wayCount > 1 ? totalAngleDeg / (wayCount - 1) : 0f;

        Vector3 muzzle = Muzzle();
        for (int i = 0; i < wayCount; i++)
        {
            float rad = (startAngle + step * i) * Mathf.Deg2Rad;
            Vector3 shotDir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
            fight.FireBossBullet(muzzle, shotDir, speedMultiplier: 0.92f);
        }
    }

    IEnumerator FireWaveBarrage()
    {
        int count = 4;
        for (int i = 0; i < count && phase == Phase.Fighting; i++)
        {
            float sign = (i % 2 == 0) ? 1f : -1f;
            fight.FireBossBullet(Muzzle(), Vector3.left, speedMultiplier: 0.9f, waveAmp: 1.35f * sign, waveFreq: 5.5f);
            yield return new WaitForSeconds(0.24f);
        }
    }

    IEnumerator ChargeLungeAttack()
    {
        isLunging = true;

        // 1. Telegraph: pull back slightly & flash orange-gold
        SetTint(new Color(1f, 0.65f, 0.15f));
        float t = 0f;
        while (t < 0.35f && phase == Phase.Fighting)
        {
            t += Time.deltaTime;
            currentXOffset = Mathf.Lerp(0f, 0.9f, t / 0.35f);
            yield return null;
        }
        RestoreTint();

        // 2. Lunge forward toward mid-screen
        float lungeDistance = IsEnraged ? -4.2f : -3.2f;
        t = 0f;
        while (t < 0.32f && phase == Phase.Fighting)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.32f);
            currentXOffset = Mathf.Lerp(0.9f, lungeDistance, k);
            yield return null;
        }

        // 3. Fire a 3-way shotgun blast at closest range
        if (phase == Phase.Fighting)
        {
            Vector3 muzzle = Muzzle();
            for (int i = -1; i <= 1; i++)
            {
                float rad = (180f + i * 16f) * Mathf.Deg2Rad;
                fight.FireBossBullet(muzzle, new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f), speedMultiplier: 1.05f);
            }
        }

        yield return new WaitForSeconds(0.25f);

        // 4. Retreat smoothly back to homeX
        t = 0f;
        while (t < 0.55f && phase == Phase.Fighting)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.55f);
            currentXOffset = Mathf.Lerp(lungeDistance, 0f, k);
            yield return null;
        }

        currentXOffset = 0f;
        isLunging = false;
    }

    Vector3 AimDirection()
    {
        Vector3 dir = player != null ? player.position - Muzzle() : Vector3.left;
        dir.z = 0f;
        return dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.left;
    }

    Vector3 Muzzle()
    {
        Bounds b = Hitbox();
        return new Vector3(b.min.x, b.center.y, transform.position.z);
    }

    Bounds Hitbox()
    {
        if (hitboxes == null || hitboxes.Length == 0) return new Bounds(transform.position, Vector3.one);
        Bounds b = hitboxes[0].bounds;
        for (int i = 1; i < hitboxes.Length; i++) b.Encapsulate(hitboxes[i].bounds);
        return b;
    }

    // ---------- Getting hit ----------

    public bool TakeHit(Vector3 hitPoint)
    {
        if (phase != Phase.Fighting) return false;

        health.TakeDamage(1);
        hitKick = 0.35f;
        fight.OnBossHit(hitPoint, health.Fraction);
        StartCoroutine(Flash());

        // Drop a bonus Fish Snack / Cat Nip crate at 75%, 50%, and 25% HP
        float quarterThreshold = nextDropThreshold * 0.25f;
        if (nextDropThreshold > 0 && health.Fraction <= quarterThreshold)
        {
            nextDropThreshold--;
            fight.SpawnBonusCargo(Muzzle());
        }

        // Trigger Phase 2 Enrage at 50% HP
        if (!enrageTriggered && IsEnraged)
        {
            enrageTriggered = true;
            fight.OnBossEnraged(Hitbox().center);
        }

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
        isLunging = false;
        RestoreTint();
        fight.ClearBossBullets();

        Vector3 start = transform.position;
        Quaternion startRot = transform.rotation;
        Vector3 size = Hitbox().size;
        float t = 0f;
        int pops = 0;

        while (t < 1.8f)
        {
            t += Time.deltaTime;
            if (pops < 12 && t >= pops * 0.13f)
            {
                pops++;
                Vector3 p = Hitbox().center + new Vector3(
                    Random.Range(-0.5f, 0.5f) * size.x,
                    Random.Range(-0.5f, 0.5f) * size.y,
                    0f);
                fight.SpawnHitEffect(p);
            }
            transform.position = start + Vector3.down * (t * t * 2.2f);
            transform.rotation = Quaternion.Euler(0f, 0f, -t * 14f) * startRot;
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
        for (int i = 0; i < mats.Count; i++)
        {
            Color target = IsEnraged ? Color.Lerp(baseColors[i], new Color(1f, 0.35f, 0.3f), 0.38f) : baseColors[i];
            SetColor(mats[i], target);
        }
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