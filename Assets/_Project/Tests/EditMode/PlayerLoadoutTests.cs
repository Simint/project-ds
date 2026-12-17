using System.Collections.Generic;
using Game.Inventory;
using NUnit.Framework;

/// <summary>자동 배치 순서·가방 장비·단축칸 (docs/design/GAME_DESIGN.md 7장). 값은 임의 값이다.</summary>
public sealed class PlayerLoadoutTests
{
    private static readonly ItemSpec Stone = new ItemSpec(5, 0.5f);
    private static readonly ItemSpec BagSpec = new ItemSpec(1, 1f, width: 2, height: 2, bagWidth: 2, bagHeight: 1, bagWeightBonus: 7f);

    private static ItemStack NewBag() => new ItemStack(null, "bag", BagSpec, 1);

    [Test]
    public void AutoAdd_FillsBagBeforePockets()
    {
        var loadout = new PlayerLoadout(2, 1, 10f);
        loadout.TryEquipBag(NewBag());

        loadout.AutoAdd(new ItemStack(null, "stone", Stone, 3));

        Assert.AreEqual(3, loadout.BagGrid.CountOf("stone"));
        Assert.AreEqual(0, loadout.Pockets.CountOf("stone"));
    }

    [Test]
    public void AutoAdd_MergesIntoPocketStackBeforeUsingEmptyBagSpot()
    {
        var loadout = new PlayerLoadout(2, 1, 10f);
        loadout.AutoAdd(new ItemStack(null, "stone", Stone, 2));
        loadout.TryEquipBag(NewBag());

        loadout.AutoAdd(new ItemStack(null, "stone", Stone, 2));

        Assert.AreEqual(4, loadout.Pockets.CountOf("stone"));
        Assert.AreEqual(0, loadout.BagGrid.Items.Count);
    }

    [Test]
    public void AutoAdd_SplitsByMaxStackAndReturnsLeftover()
    {
        var loadout = new PlayerLoadout(2, 1, 10f);
        var incoming = new ItemStack(null, "stone", Stone, 12);

        int leftover = loadout.AutoAdd(incoming);

        Assert.AreEqual(2, leftover);
        Assert.AreEqual(2, incoming.Count, "넣지 못한 만큼이 incoming에 남는다(호출한 쪽이 땅에 떨어뜨림)");
        Assert.AreEqual(10, loadout.CountOf("stone"));
        Assert.AreEqual(2, loadout.Pockets.Items.Count);
    }

    [Test]
    public void AutoAdd_RefusesFilledBag()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        ItemStack bag = NewBag();
        bag.Contents.TryAutoPlace(new ItemStack(null, "stone", Stone, 1));

        Assert.AreEqual(1, loadout.AutoAdd(bag));
    }

    [Test]
    public void EquipBag_AddsWeightLimitAndBagWeight()
    {
        var loadout = new PlayerLoadout(2, 2, 10f);
        ItemStack bag = NewBag();
        bag.Contents.TryAutoPlace(new ItemStack(null, "stone", Stone, 2));

        loadout.TryEquipBag(bag);

        Assert.AreEqual(17f, loadout.WeightLimit, 0.001f);
        Assert.AreEqual(2f, loadout.TotalWeight, 0.001f);
    }

    [Test]
    public void UnequipFilledBag_CannotGoIntoPockets_ButKeepsContentsWhenDropped()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        loadout.TryEquipBag(NewBag());
        loadout.AutoAdd(new ItemStack(null, "stone", Stone, 2));

        Assert.IsFalse(loadout.TryUnequipBagTo(loadout.Pockets, 0, 0, false));

        ItemStack dropped = loadout.UnequipBag();
        Assert.AreEqual(2, dropped.Contents.CountOf("stone"));
        Assert.IsNull(loadout.BagGrid);
        Assert.AreEqual(0, loadout.CountOf("stone"));
    }

    [Test]
    public void EquipBag_FromPockets_RemovesItFromPockets()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        ItemStack bag = NewBag();
        loadout.AutoAdd(bag);

        Assert.IsTrue(loadout.TryEquipBag(bag, loadout.Pockets));

        Assert.AreSame(bag, loadout.EquippedBag);
        Assert.IsFalse(loadout.Pockets.Contains(bag));
    }

    [Test]
    public void QuickSlot_ClearsWhenStackLeavesLoadout()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        var stone = new ItemStack(null, "stone", Stone, 1);
        loadout.AutoAdd(stone);
        loadout.AssignQuickSlot(3, stone);

        Assert.AreSame(stone, loadout.GetQuickSlot(3));

        var storage = new GridContainer(4, 4, acceptsFilledBags: true);
        InventoryTransfer.TryMove(loadout.Pockets, stone, storage, 0, 0, false);

        Assert.IsNull(loadout.GetQuickSlot(3));
        Assert.IsNull(loadout.GetQuickSlotUid(3));
    }

    [Test]
    public void QuickSlot_SurvivesMoveBetweenPocketsAndBag()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        loadout.TryEquipBag(NewBag());
        var stone = new ItemStack(null, "stone", Stone, 1);
        loadout.Pockets.TryPlace(stone, 0, 0, false);
        loadout.AssignQuickSlot(0, stone);

        Assert.IsTrue(InventoryTransfer.TryMove(loadout.Pockets, stone, loadout.BagGrid, 0, 0, false));

        Assert.AreSame(stone, loadout.GetQuickSlot(0));
    }

    [Test]
    public void QuickSlot_ClearsWhenUsedUp_AndWhenBagHoldingItIsUnequipped()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        loadout.TryEquipBag(NewBag());
        var food = new ItemStack(null, "berry", new ItemSpec(5, 0.1f), 1);
        var stone = new ItemStack(null, "stone", Stone, 1);
        loadout.AutoAdd(food);
        loadout.AutoAdd(stone);
        loadout.AssignQuickSlot(0, food);
        loadout.AssignQuickSlot(1, stone);

        loadout.TryConsumeOne(food, 0, out _);
        Assert.IsNull(loadout.GetQuickSlot(0), "다 쓰면 풀린다");

        loadout.UnequipBag();
        Assert.IsNull(loadout.GetQuickSlot(1), "가방째 소지품 밖으로 나가면 풀린다");
    }

    [Test]
    public void QuickSlot_AssigningSameStackElsewhereMovesIt()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        var stone = new ItemStack(null, "stone", Stone, 1);
        loadout.AutoAdd(stone);

        loadout.AssignQuickSlot(0, stone);
        loadout.AssignQuickSlot(5, stone);

        Assert.IsNull(loadout.GetQuickSlot(0));
        Assert.AreSame(stone, loadout.GetQuickSlot(5));
    }

    [Test]
    public void QuickSlot_RejectsStackNotInLoadout()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);

        Assert.IsFalse(loadout.AssignQuickSlot(0, new ItemStack(null, "stone", Stone, 1)));
    }

    [Test]
    public void RemoveItems_TakesFromBagBeforePockets()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        loadout.Pockets.TryPlace(new ItemStack(null, "stone", Stone, 3), 0, 0, false);
        ItemStack bag = NewBag();
        bag.Contents.TryAutoPlace(new ItemStack(null, "stone", Stone, 2));
        loadout.TryEquipBag(bag);

        Assert.AreEqual(4, loadout.RemoveItems("stone", 4));

        Assert.AreEqual(0, loadout.BagGrid.CountOf("stone"));
        Assert.AreEqual(1, loadout.Pockets.CountOf("stone"));
    }

    [Test]
    public void CollectStacks_ListsPocketsThenBag()
    {
        var loadout = new PlayerLoadout(4, 4, 10f);
        loadout.TryEquipBag(NewBag());
        var inBag = new ItemStack(null, "stone", Stone, 1);
        var inPocket = new ItemStack(null, "wood", Stone, 1);
        loadout.BagGrid.TryPlace(inBag, 0, 0, false);
        loadout.Pockets.TryPlace(inPocket, 0, 0, false);
        var list = new List<ItemStack>();

        loadout.CollectStacks(list);

        CollectionAssert.AreEqual(new[] { inPocket, inBag }, list);
    }
}
