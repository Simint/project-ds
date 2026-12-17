using Game.Inventory;
using NUnit.Framework;

/// <summary>그리드 배치·회전·중첩·옮기기 (docs/design/GAME_DESIGN.md 7장 그리드 인벤토리). 값은 임의 값이다.</summary>
public sealed class GridContainerTests
{
    private static readonly ItemSpec Long = new ItemSpec(1, 1f, width: 1, height: 3);
    private static readonly ItemSpec Small = new ItemSpec(10, 0.1f);
    private static readonly ItemSpec BagSpec = new ItemSpec(1, 1f, width: 2, height: 2, bagWidth: 3, bagHeight: 2);

    [Test]
    public void Place_OccupiesFootprintCells()
    {
        var grid = new GridContainer(3, 3);
        var axe = new ItemStack(null, "axe", Long, 1);

        Assert.IsTrue(grid.TryPlace(axe, 1, 0, false));

        Assert.AreSame(axe, grid.ItemAt(1, 2).Stack);
        Assert.IsNull(grid.ItemAt(0, 0));
        Assert.IsFalse(grid.CanPlace(new ItemStack(null, "stone", Small, 1), 1, 1, false));
    }

    [Test]
    public void Place_FailsOutOfBounds()
    {
        var grid = new GridContainer(3, 2);

        Assert.IsFalse(grid.TryPlace(new ItemStack(null, "axe", Long, 1), 0, 0, false), "세로 3칸은 높이 2에 안 들어간다");
        Assert.IsTrue(grid.TryPlace(new ItemStack(null, "axe", Long, 1), 0, 0, true), "돌리면 가로 3칸으로 들어간다");
    }

    [Test]
    public void FindFreeSpot_TriesUnrotatedFirstThenRotated()
    {
        var grid = new GridContainer(3, 3);
        grid.TryPlace(new ItemStack(null, "stone", Small, 1), 0, 0, false);
        grid.TryPlace(new ItemStack(null, "stone", Small, 1), 1, 1, false);
        grid.TryPlace(new ItemStack(null, "stone", Small, 1), 2, 2, false);
        var axe = new ItemStack(null, "axe", Long, 1);

        Assert.IsFalse(grid.TryFindFreeSpot(axe, out _, out _, out _), "어느 방향으로도 3칸 연속 빈 곳이 없다");

        var open = new GridContainer(3, 1);
        Assert.IsTrue(open.TryFindFreeSpot(axe, out int x, out int y, out bool rotated));
        Assert.AreEqual((0, 0, true), (x, y, rotated));
    }

    [Test]
    public void MoveWithinGrid_IgnoresOwnCells()
    {
        var grid = new GridContainer(1, 4);
        var axe = new ItemStack(null, "axe", Long, 1);
        grid.TryPlace(axe, 0, 0, false);

        Assert.IsTrue(InventoryTransfer.TryMove(grid, axe, grid, 0, 1, false), "자기 자리와 겹쳐도 한 칸 내릴 수 있다");

        Assert.IsNull(grid.ItemAt(0, 0));
        Assert.AreSame(axe, grid.ItemAt(0, 3).Stack);
    }

    [Test]
    public void FilledBag_OnlyGoesIntoGridThatAcceptsFilledBags()
    {
        var bag = new ItemStack(null, "bag", BagSpec, 1);
        bag.Contents.TryAutoPlace(new ItemStack(null, "stone", Small, 1));
        var pockets = new GridContainer(4, 4);
        var storage = new GridContainer(4, 4, acceptsFilledBags: true);

        Assert.IsFalse(pockets.CanAccept(bag));
        Assert.IsTrue(storage.TryAutoPlace(bag));
    }

    [Test]
    public void EmptyBag_GoesAnywhereButIntoItself()
    {
        var bag = new ItemStack(null, "bag", BagSpec, 1);
        var pockets = new GridContainer(4, 4);

        Assert.IsTrue(pockets.CanAccept(bag));
        Assert.IsFalse(bag.Contents.CanAccept(bag));
    }

    [Test]
    public void DropOnSameKind_MergesAndRemovesEmptiedSource()
    {
        var from = new GridContainer(2, 2);
        var to = new GridContainer(2, 2);
        var a = new ItemStack(null, "stone", Small, 4);
        var b = new ItemStack(null, "stone", Small, 3);
        from.TryPlace(a, 0, 0, false);
        to.TryPlace(b, 1, 1, false);

        Assert.IsTrue(InventoryTransfer.TryMove(from, a, to, 1, 1, false));

        Assert.AreEqual(7, b.Count);
        Assert.AreEqual(0, from.Items.Count);
    }

    [Test]
    public void SplitMove_ToOtherGrid_LeavesRestBehind()
    {
        var from = new GridContainer(2, 2);
        var to = new GridContainer(2, 2);
        var stack = new ItemStack(null, "stone", Small, 6);
        from.TryPlace(stack, 0, 0, false);
        int fromChanges = 0;
        from.Changed += () => fromChanges++;

        Assert.IsTrue(InventoryTransfer.TrySplitMove(from, stack, 2, to, 0, 0, false));

        Assert.AreEqual(4, stack.Count);
        Assert.AreEqual(2, to.CountOf("stone"));
        Assert.AreEqual(1, fromChanges, "남은 쪽 그리드에도 바뀌었다고 알려야 한다");
    }

    [Test]
    public void SplitMove_FailsAndRestoresWhenTargetBlocked()
    {
        var from = new GridContainer(2, 2);
        var to = new GridContainer(1, 1);
        to.TryPlace(new ItemStack(null, "wood", Small, 1), 0, 0, false);
        var stack = new ItemStack(null, "stone", Small, 6);
        from.TryPlace(stack, 0, 0, false);

        Assert.IsFalse(InventoryTransfer.TrySplitMove(from, stack, 2, to, 0, 0, false));
        Assert.AreEqual(6, stack.Count);
    }

    [Test]
    public void SplitMove_BlockedTarget_KeepsCountEvenAboveMaxStack()
    {
        // 정의의 최대 개수가 줄어든 뒤 불러온 묶음처럼 최대보다 많이 든 묶음 — 되돌리기가 겹치기 한도에 막히면 안 된다.
        var lowMax = new ItemSpec(3, 0.1f);
        var from = new GridContainer(2, 2);
        var to = new GridContainer(1, 1);
        to.TryPlace(new ItemStack(null, "wood", Small, 1), 0, 0, false);
        var stack = new ItemStack(null, "stone", lowMax, 6);
        from.TryPlace(stack, 0, 0, false);

        Assert.IsFalse(InventoryTransfer.TrySplitMove(from, stack, 2, to, 0, 0, false));
        Assert.AreEqual(6, stack.Count);
    }

    [Test]
    public void CountAndRemove_IncludeItemsInsideStoredBag()
    {
        var storage = new GridContainer(4, 4, acceptsFilledBags: true);
        var bag = new ItemStack(null, "bag", BagSpec, 1);
        bag.Contents.TryAutoPlace(new ItemStack(null, "stone", Small, 5));
        storage.TryAutoPlace(bag);
        storage.TryAutoPlace(new ItemStack(null, "stone", Small, 2));

        Assert.AreEqual(7, storage.CountOf("stone"));
        Assert.AreEqual(4, storage.RemoveItems("stone", 4));
        Assert.AreEqual(3, storage.CountOf("stone"));
        Assert.AreEqual(3, bag.Contents.CountOf("stone"), "바깥 묶음 2개를 먼저 다 쓰고 가방 안에서 2개를 뺐다");
    }

    [Test]
    public void Durability_ClampsAtZero()
    {
        var grid = new GridContainer(2, 3);
        var axe = new ItemStack(null, "axe", Long, 1, durability: 5);
        grid.TryPlace(axe, 0, 0, false);

        grid.SetDurability(axe, -3);

        Assert.AreEqual(0, axe.Durability);
    }

    [Test]
    public void SplitToFreeSpot_PutsPieceOutsideTheOriginalCells()
    {
        var grid = new GridContainer(2, 1);
        var stack = new ItemStack(null, "stone", new ItemSpec(10, 0.5f), 6);
        grid.TryPlace(stack, 0, 0, false);

        ItemStack piece = grid.SplitToFreeSpot(stack, 3);

        Assert.IsNotNull(piece);
        Assert.AreEqual(3, stack.Count);
        Assert.AreEqual(3, piece.Count);
        Assert.AreEqual(1, grid.Find(piece).X);
        Assert.AreEqual(0, grid.Find(stack).X);
    }

    [Test]
    public void SplitToFreeSpot_ReturnsNullWhenNoRoom()
    {
        var grid = new GridContainer(1, 1);
        var stack = new ItemStack(null, "stone", new ItemSpec(10, 0.5f), 6);
        grid.TryPlace(stack, 0, 0, false);

        Assert.IsNull(grid.SplitToFreeSpot(stack, 3));
        Assert.AreEqual(6, stack.Count);
    }
}
