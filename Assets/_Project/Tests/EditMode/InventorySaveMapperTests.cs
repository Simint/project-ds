using System.Collections.Generic;
using Game.Inventory;
using Game.Save;
using NUnit.Framework;
using UnityEngine;

/// <summary>소지품 저장 왕복 (ARCHITECTURE.md 4.10, version 7). 값은 임의 값이다.</summary>
public sealed class InventorySaveMapperTests
{
    private static readonly ItemSpec Stone = new ItemSpec(5, 0.5f);
    private static readonly ItemSpec Food = new ItemSpec(5, 0.1f);
    private static readonly ItemSpec Stick = new ItemSpec(1, 1f, width: 1, height: 2);
    private static readonly ItemSpec BagSpec = new ItemSpec(1, 1f, width: 2, height: 2, bagWidth: 3, bagHeight: 2, bagWeightBonus: 7f);

    private sealed class FakeSpecs : IItemSpecSource
    {
        private readonly Dictionary<string, ItemSpec> specs = new Dictionary<string, ItemSpec>();

        public FakeSpecs Add(string id, ItemSpec spec)
        {
            specs[id] = spec;
            return this;
        }

        public bool TryGetSpec(string itemId, out ItemSpec spec) => specs.TryGetValue(itemId, out spec);
    }

    private static FakeSpecs AllSpecs() =>
        new FakeSpecs().Add("stone", Stone).Add("food", Food).Add("stick", Stick).Add("bag", BagSpec);

    private static PlayerInventorySaveData JsonRoundTrip(PlayerInventorySaveData data) =>
        JsonUtility.FromJson<PlayerInventorySaveData>(JsonUtility.ToJson(data));

    [Test]
    public void RoundTrip_KeepsPositionsRotationBagContentsAndQuickSlots()
    {
        var source = new PlayerLoadout(4, 3, 10f);
        var stick = new ItemStack(null, "stick", Stick, 1, 0, 42);
        Assert.IsTrue(source.Pockets.TryPlace(stick, 1, 2, rotated: true));
        var bag = new ItemStack(null, "bag", BagSpec, 1);
        Assert.IsTrue(source.TryEquipBag(bag));
        var food = new ItemStack(null, "food", Food, new List<SpoilBatch> { new SpoilBatch(2, 100), new SpoilBatch(1, 300) });
        Assert.IsTrue(source.BagGrid.TryPlace(food, 2, 1, rotated: false));
        Assert.IsTrue(source.AssignQuickSlot(0, food));
        Assert.IsTrue(source.AssignQuickSlot(9, stick));

        PlayerInventorySaveData data = JsonRoundTrip(InventorySaveMapper.Capture(source));
        var restored = new PlayerLoadout(4, 3, 10f);
        var overflow = new List<ItemStack>();
        InventorySaveMapper.Restore(restored, data, AllSpecs(), overflow);
        InventorySaveMapper.RestoreQuickSlots(restored, data);

        Assert.AreEqual(0, overflow.Count);
        GridItem restoredStick = restored.Pockets.Find(restored.Pockets.FindByUid(stick.Uid));
        Assert.IsNotNull(restoredStick);
        Assert.AreEqual(1, restoredStick.X);
        Assert.AreEqual(2, restoredStick.Y);
        Assert.IsTrue(restoredStick.IsRotated);
        Assert.AreEqual(42, restoredStick.Stack.Durability);

        Assert.IsNotNull(restored.EquippedBag);
        Assert.AreEqual(bag.Uid, restored.EquippedBag.Uid);
        Assert.AreEqual(17f, restored.WeightLimit, 0.001f);
        ItemStack restoredFood = restored.BagGrid.FindByUid(food.Uid);
        Assert.IsNotNull(restoredFood);
        Assert.AreEqual(2, restored.BagGrid.Find(restoredFood).X);
        Assert.AreEqual(2, restoredFood.SpoilBatches.Count);
        Assert.AreEqual(300, restoredFood.SpoilBatches[1].SpoilAtMinute);

        Assert.AreSame(restoredFood, restored.GetQuickSlot(0));
        Assert.AreSame(restoredStick.Stack, restored.GetQuickSlot(9));
        Assert.IsNull(restored.GetQuickSlot(1));
    }

    [Test]
    public void Restore_ClearsWhatWasThereBefore()
    {
        var loadout = new PlayerLoadout(4, 3, 10f);
        loadout.AutoAdd(new ItemStack(null, "stone", Stone, 3));

        InventorySaveMapper.Restore(loadout, new PlayerInventorySaveData(), AllSpecs(), null);

        Assert.AreEqual(0, loadout.CountOf("stone"));
        Assert.IsNull(loadout.EquippedBag);
    }

    [Test]
    public void Restore_PutsItemsThatNoLongerFitIntoOverflow()
    {
        // 저장 뒤 정의의 칸 크기가 바뀌어 같은 자리에 못 놓이는 경우.
        var data = new PlayerInventorySaveData();
        data.pockets.Add(new GridItemSaveData
        {
            x = 3, y = 0,
            stack = new ItemStackSaveData { itemId = "stick", batches = new List<SpoilBatchSaveData> { new SpoilBatchSaveData { count = 1 } } }
        });
        var loadout = new PlayerLoadout(4, 1, 10f);
        var overflow = new List<ItemStack>();

        InventorySaveMapper.Restore(loadout, data, AllSpecs(), overflow);

        Assert.AreEqual(1, overflow.Count);
        Assert.AreEqual("stick", overflow[0].ItemId);
    }

    [Test]
    public void Restore_SkipsUnknownItemIds()
    {
        var data = new PlayerInventorySaveData();
        data.pockets.Add(new GridItemSaveData
        {
            stack = new ItemStackSaveData { itemId = "removed_item", batches = new List<SpoilBatchSaveData> { new SpoilBatchSaveData { count = 2 } } }
        });
        var loadout = new PlayerLoadout(4, 3, 10f);
        var overflow = new List<ItemStack>();

        InventorySaveMapper.Restore(loadout, data, AllSpecs(), overflow);

        Assert.AreEqual(0, loadout.Pockets.Items.Count);
        Assert.AreEqual(0, overflow.Count);
    }

    [Test]
    public void FromData_ReturnsNull_WhenNoBatchHasCount()
    {
        var data = new ItemStackSaveData { itemId = "stone", batches = new List<SpoilBatchSaveData> { new SpoilBatchSaveData { count = 0 } } };

        Assert.IsNull(InventorySaveMapper.FromData(data, AllSpecs()));
    }

    [Test]
    public void ToDataFromData_KeepsUidAndDurability()
    {
        var stack = new ItemStack(null, "stick", Stick, 1, 0, 5);

        ItemStack copy = InventorySaveMapper.FromData(InventorySaveMapper.ToData(stack), AllSpecs());

        Assert.AreEqual(stack.Uid, copy.Uid);
        Assert.AreEqual(5, copy.Durability);
    }

    [Test]
    public void ContainerRoundTrip_KeepsFilledBagContents()
    {
        var storage = new GridContainer(6, 4, acceptsFilledBags: true);
        var bag = new ItemStack(null, "bag", BagSpec, 1);
        bag.Contents.TryPlace(new ItemStack(null, "stone", Stone, 4), 1, 0, false);
        Assert.IsTrue(storage.TryPlace(bag, 0, 0, false));
        Assert.IsTrue(storage.TryPlace(new ItemStack(null, "stick", Stick, 1, 0, 9), 3, 1, true));

        string json = JsonUtility.ToJson(InventorySaveMapper.CaptureContainer(storage));
        var restored = new GridContainer(6, 4, acceptsFilledBags: true);
        var overflow = new List<ItemStack>();
        InventorySaveMapper.RestoreContainer(restored, JsonUtility.FromJson<ContainerGridSaveData>(json), AllSpecs(), overflow);

        Assert.AreEqual(0, overflow.Count);
        ItemStack restoredBag = restored.FindByUid(bag.Uid);
        Assert.IsNotNull(restoredBag);
        Assert.AreEqual(4, restoredBag.Contents.CountOf("stone"));
        Assert.AreEqual(1, restoredBag.Contents.Items[0].X);
        GridItem stick = restored.Find(restored.FindByUid(storage.ItemAt(3, 1).Stack.Uid));
        Assert.IsTrue(stick.IsRotated);
        Assert.AreEqual(9, stick.Stack.Durability);
        Assert.AreEqual(4, restored.CountOf("stone"), "보관함 재료 수에 가방 안 재료도 들어간다(제작·건설에 쓰임)");
    }

    [Test]
    public void RestoreContainer_ClearsPreviousContents()
    {
        var storage = new GridContainer(2, 2, acceptsFilledBags: true);
        storage.TryAutoPlace(new ItemStack(null, "stone", Stone, 2));

        InventorySaveMapper.RestoreContainer(storage, new ContainerGridSaveData(), AllSpecs(), null);

        Assert.AreEqual(0, storage.Items.Count);
    }

    [Test]
    public void RestoreBag_WhenNoLongerBag_SendsContentsToOverflow()
    {
        var bag = new ItemStack(null, "bag", BagSpec, 1);
        bag.Contents.TryPlace(new ItemStack(null, "stone", Stone, 3), 0, 0, false);
        BagSaveData data = InventorySaveMapper.CaptureBag(bag);

        // 정의가 바뀌어 "bag"이 더 이상 가방이 아니다.
        var specs = new FakeSpecs().Add("stone", Stone).Add("bag", new ItemSpec(1, 1f, width: 2, height: 2));
        var overflow = new List<ItemStack>();
        ItemStack restored = InventorySaveMapper.RestoreBag(data, specs, overflow);

        Assert.IsFalse(restored.IsBag);
        Assert.AreEqual(1, overflow.Count);
        Assert.AreEqual("stone", overflow[0].ItemId);
        Assert.AreEqual(3, overflow[0].Count);
    }
}
