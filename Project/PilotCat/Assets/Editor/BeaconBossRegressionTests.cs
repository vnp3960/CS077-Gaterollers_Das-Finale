using NUnit.Framework;
using UnityEngine;
using PilotCat.Core;

public class BeaconBossRegressionTests
{
    [TearDown]
    public void TearDown()
    {
        ScoreKeeper.instance = null;
        BossFight.instance = null;
        Time.timeScale = 1f;
    }

    [Test]
    public void BossDoggSetup_WithMeshCollider_ReplacesWithTriggerBoxColliderWithoutHanging()
    {
        GameObject fightObj = new GameObject("TestBossFight");
        BossFight fight = fightObj.AddComponent<BossFight>();

        GameObject bossObj = new GameObject("TestBossDogg");
        BossDogg boss = bossObj.AddComponent<BossDogg>();

        GameObject meshChild = GameObject.CreatePrimitive(PrimitiveType.Cube);
        meshChild.transform.SetParent(bossObj.transform);
        Object.DestroyImmediate(meshChild.GetComponent<BoxCollider>());
        meshChild.AddComponent<MeshCollider>();

        Assert.DoesNotThrow(() => boss.Setup(fight, null));

        BoxCollider box = bossObj.GetComponent<BoxCollider>();
        Assert.IsNotNull(box, "BossDogg should generate a trigger BoxCollider when replacing a MeshCollider.");
        Assert.IsTrue(box.isTrigger, "Generated BossDogg BoxCollider must be a trigger.");

        Object.DestroyImmediate(bossObj);
        Object.DestroyImmediate(fightObj);
    }

    [Test]
    public void BeaconDelivery_WithFullCatNipAndZeroFish_SpawnsBossWithoutHanging()
    {
        GameObject skObj = new GameObject("TestScoreKeeper");
        ScoreKeeper sk = skObj.AddComponent<ScoreKeeper>();
        sk.goal = 50;
        sk.marketFishNeeded = 3;

        ScoreKeeper.instance = sk;
        ScoreKeeper.cargo = new CargoHold(50);
        ScoreKeeper.mission = new MissionMachine(3);
        ScoreKeeper.mission.TryChange(MissionState.Flying);

        GameObject prefabObj = new GameObject("BossPrefab");
        BossDogg prefabDogg = prefabObj.AddComponent<BossDogg>();
        GameObject meshChild = GameObject.CreatePrimitive(PrimitiveType.Cube);
        meshChild.transform.SetParent(prefabObj.transform);
        Object.DestroyImmediate(meshChild.GetComponent<BoxCollider>());
        meshChild.AddComponent<MeshCollider>();

        GameObject fightObj = new GameObject("TestBossFight");
        BossFight fight = fightObj.AddComponent<BossFight>();
        fight.bossPrefab = prefabDogg;
        BossFight.instance = fight;

        ScoreKeeper.cargo.TryAdd(ItemType.CatNip, 50);
        ScoreKeeper.mission.CheckHold(ScoreKeeper.catNip, sk.goal);
        Assert.AreEqual(MissionState.ExtractionReady, ScoreKeeper.mission.State);

        Assert.DoesNotThrow(() => sk.Deliver(MissionState.OrphanageDrop));

        GameObject spawned = GameObject.Find(fight.bossName);
        Assert.IsNotNull(spawned, "BossDogg should spawn after green beacon delivery.");
        Assert.AreEqual(0, spawned.GetComponentsInChildren<MeshCollider>().Length, "Runtime MeshColliders must be removed.");
        Assert.IsNotNull(spawned.GetComponent<BoxCollider>(), "Trigger BoxCollider should replace MeshCollider.");

        if (spawned != null) Object.DestroyImmediate(spawned);
        Object.DestroyImmediate(fightObj);
        Object.DestroyImmediate(prefabObj);
        Object.DestroyImmediate(skObj);
    }
}