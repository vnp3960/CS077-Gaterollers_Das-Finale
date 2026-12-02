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
    float hitKick;
    float dodgeTimer;
    float dodgeTargetY;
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

        bool removedMeshCollider = false;
        var validColliders = new List<Collider>();
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            MeshCollider mc = c as MeshCollider;
            if (mc != null)
            {
                mc.enabled = false;
                if (Application.isPlaying) Destroy(mc);
                else DestroyImmediate(mc);
                removedMeshCollider = true;
                continue;
            }
            c.isTrigger = true;
            validColliders.Add(c);
        }

        if (validColliders.Count == 0 && removedMeshCollider)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds combined = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) combined.Encapsulate(renderers[i].bounds);
                box.center = transform.InverseTransformPoint(combined.center);
                Vector3 lossy = transform.lossyScale;
                box.size = new Vector3(
                    lossy.x != 0f ? combined.size.x / Mathf.Abs(lossy.x) : combined.size.x,
                    lossy.y != 0f ? combined.size.y / Mathf.Abs(lossy.y) : combined.size.y,
                    lossy.z != 0f ? combined.size.z / Mathf.Abs(lossy.z) : combined.size.z
                );
            }
            validColliders.Add(box);
        }

        hitboxes = validColliders.ToArray();
        if (hitboxes.Length == 0) Debug.LogWarning("BossDogg: the prefab has no collider, so bullets can't hit him");

        health = new Health(fight.bossHealth);
        if (model == null && transform.childCount > 0) model = transform.GetChild(0);
        if (model != null) modelBasePos = model.localPosition;

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            Material[] rendererMats = Application.isPlaying ? r.materials : r.sharedMaterials;
            foreach (Material m in rendererMats)
            {
                if (m == null) continue;
                mats.Add(m);
                baseColors.Add(GetColor(m));
            }
        }
    }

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

    void Update()
    {
        if (fight == null) return;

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
                float playerY = player != null ? player.position.y : 0f;
                wantY = playerY * 0.6f + Mathf.Sin(Time.time * 0.9f) * 1.2f;
                speed = fight.moveSpeed;
            }

            Vector3 pos = transform.position;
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

    IEnumerator ShootLoop()
    {
        yield return new WaitForSeconds(0.8f);

        while (phase == Phase.Fighting)
        {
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