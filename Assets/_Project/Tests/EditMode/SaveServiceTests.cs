using System.Collections.Generic;
using System.IO;
using Game.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class SaveServiceTests
{
    private string tempDir;

    [SetUp]
    public void SetUp()
    {
        tempDir = Path.Combine(Path.GetTempPath(), "game-ds-save-tests-" + System.Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
    }

    [Test]
    public void Load_ReturnsNull_WhenNoSaveFileExists()
    {
        var service = new SaveService(tempDir);

        WorldSaveData loaded = service.Load();

        Assert.IsNull(loaded);
    }

    [Test]
    public void SaveThenLoad_RoundTripsAllFields()
    {
        var service = new SaveService(tempDir);
        var data = new WorldSaveData
        {
            clockTotalMinutes = 1234,
            currentMapId = "map_residential",
            playerX = 5.5f,
            playerY = -1f,
            inventory = new PlayerInventorySaveData
            {
                pockets = new List<GridItemSaveData>
                {
                    new GridItemSaveData
                    {
                        x = 2, y = 1, rotated = true,
                        stack = new ItemStackSaveData
                        {
                            uid = "u1", itemId = "wood_log",
                            batches = new List<SpoilBatchSaveData> { new SpoilBatchSaveData { count = 3, spoilAtMinute = 0 } }
                        }
                    }
                },
                hasBag = true,
                equippedBag = new BagSaveData
                {
                    bag = new ItemStackSaveData { uid = "b1", itemId = "bag_test", batches = new List<SpoilBatchSaveData> { new SpoilBatchSaveData { count = 1 } } },
                    contents = new List<GridItemSaveData>
                    {
                        new GridItemSaveData
                        {
                            stack = new ItemStackSaveData
                            {
                                uid = "f1", itemId = "fruit",
                                batches = new List<SpoilBatchSaveData>
                                {
                                    new SpoilBatchSaveData { count = 2, spoilAtMinute = 100 },
                                    new SpoilBatchSaveData { count = 1, spoilAtMinute = 200 }
                                }
                            }
                        }
                    }
                },
                quickSlots = new List<string> { "f1", "", "u1" }
            },
            maps = new List<MapSaveData>
            {
                new MapSaveData
                {
                    mapId = "map_hub",
                    lastVisitedMinute = 500,
                    objects = new List<ObjectSaveData>
                    {
                        new ObjectSaveData { persistentId = "abc", state = 1, untilMinute = 999, extra = null }
                    }
                }
            },
            stats = new List<StatSaveData> { new StatSaveData { id = "hp", value = 42.5f } },
            statusEffects = new List<StatusEffectSaveData> { new StatusEffectSaveData { id = "fracture", untilMinute = 0 } }
        };

        service.Save(data);
        WorldSaveData loaded = service.Load();

        Assert.IsNotNull(loaded);
        Assert.AreEqual(1234, loaded.clockTotalMinutes);
        Assert.AreEqual("map_residential", loaded.currentMapId);
        Assert.AreEqual(5.5f, loaded.playerX, 0.001f);
        Assert.AreEqual(1, loaded.inventory.pockets.Count);
        GridItemSaveData pocketItem = loaded.inventory.pockets[0];
        Assert.AreEqual("wood_log", pocketItem.stack.itemId);
        Assert.AreEqual(3, pocketItem.stack.batches[0].count);
        Assert.AreEqual(2, pocketItem.x);
        Assert.IsTrue(pocketItem.rotated);
        Assert.IsTrue(loaded.inventory.hasBag);
        Assert.AreEqual("bag_test", loaded.inventory.equippedBag.bag.itemId);
        Assert.AreEqual(2, loaded.inventory.equippedBag.contents[0].stack.batches.Count);
        Assert.AreEqual(200, loaded.inventory.equippedBag.contents[0].stack.batches[1].spoilAtMinute);
        CollectionAssert.AreEqual(new[] { "f1", "", "u1" }, loaded.inventory.quickSlots);
        Assert.AreEqual(1, loaded.maps.Count);
        Assert.AreEqual("map_hub", loaded.maps[0].mapId);
        Assert.AreEqual(1, loaded.maps[0].objects.Count);
        Assert.AreEqual("abc", loaded.maps[0].objects[0].persistentId);
        Assert.AreEqual(1, loaded.stats.Count);
        Assert.AreEqual("hp", loaded.stats[0].id);
        Assert.AreEqual(42.5f, loaded.stats[0].value, 0.001f);
        Assert.AreEqual(1, loaded.statusEffects.Count);
        Assert.AreEqual("fracture", loaded.statusEffects[0].id);
    }

    [Test]
    public void Save_LeavesNoTempFileBehind()
    {
        var service = new SaveService(tempDir);
        service.Save(new WorldSaveData { clockTotalMinutes = 1 });

        Assert.IsTrue(File.Exists(Path.Combine(tempDir, "slot0.json")));
        Assert.IsFalse(File.Exists(Path.Combine(tempDir, "slot0.json.tmp")));
    }

    [Test]
    public void Save_Twice_ReplacesThePreviousFileCleanly()
    {
        var service = new SaveService(tempDir);
        service.Save(new WorldSaveData { clockTotalMinutes = 1 });

        service.Save(new WorldSaveData { clockTotalMinutes = 2 });

        Assert.AreEqual(2, service.Load().clockTotalMinutes);
    }

    [Test]
    public void Load_ReturnsNull_WhenFileIsCorruptedInsteadOfThrowing()
    {
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "slot0.json"), "{ 이건 JSON이 아니다 ::: ");
        var service = new SaveService(tempDir);

        WorldSaveData loaded = service.Load();

        Assert.IsNull(loaded);
    }

    [Test]
    public void Load_ReturnsNull_ForFilesOlderThanMinSupportedVersion()
    {
        // 그리드 인벤토리 이전(버전 6) 저장 파일 — 소지품 구조가 달라 버린다(최소 지원 버전 미만이면 모두 같다).
        Directory.CreateDirectory(tempDir);
        string legacyJson = "{\"version\":6,\"inventorySlots\":[{\"itemId\":\"wood_log\",\"count\":3,\"spoilAtMinute\":0,\"durability\":-1}]}";
        File.WriteAllText(Path.Combine(tempDir, "slot0.json"), legacyJson);
        var service = new SaveService(tempDir);

        WorldSaveData loaded = service.Load();

        Assert.IsNull(loaded);
    }

    [Test]
    public void Load_CurrentVersionFile_IsLoaded()
    {
        var service = new SaveService(tempDir);
        service.Save(new WorldSaveData { clockTotalMinutes = 7 });

        WorldSaveData loaded = service.Load();

        Assert.IsNotNull(loaded);
        Assert.AreEqual(WorldSaveData.CurrentVersion, loaded.version);
    }

    [Test]
    public void Save_ReturnsFalseAndKeepsOldFile_WhenDiskWriteFails()
    {
        var service = new SaveService(tempDir);
        Assert.IsTrue(service.Save(new WorldSaveData { clockTotalMinutes = 1 }));

        // 임시 파일 자리에 폴더를 만들어 두면 WriteAllText가 IOException/UnauthorizedAccessException을 낸다.
        Directory.CreateDirectory(Path.Combine(tempDir, "slot0.json.tmp"));
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"\[Save\] 저장하지 못했습니다"));

        bool saved = service.Save(new WorldSaveData { clockTotalMinutes = 2 });

        Assert.IsFalse(saved);
        Assert.AreEqual(1, service.Load().clockTotalMinutes);
    }
}
