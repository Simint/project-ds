using Game.Inventory;
using NUnit.Framework;

/// <summary>묶음별 신선도와 겹치기 규칙 (docs/design/GAME_DESIGN.md 7장 음식 겹치기). 값은 임의 값이다.</summary>
public sealed class ItemStackTests
{
    private static readonly ItemSpec Berry = new ItemSpec(maxStackSize: 9, unitWeight: 0.3f);

    [Test]
    public void Merge_KeepsBatchesSeparate_SoOnlyEarlierBatchSpoils()
    {
        var grid = new GridContainer(4, 4);
        var held = new ItemStack(null, "berry", Berry, 3, spoilAtMinute: 100);
        grid.TryPlace(held, 0, 0, false);

        grid.MergeIntoExisting(new ItemStack(null, "berry", Berry, 2, spoilAtMinute: 200));

        Assert.AreEqual(5, held.Count);
        Assert.AreEqual(5, held.FreshCount(50));
        Assert.AreEqual(2, held.FreshCount(150));
        Assert.AreEqual(3, held.SpoiledCount(150));
        Assert.AreEqual(200, held.NextSpoilAtMinute(150));
    }

    [Test]
    public void ConsumeOne_UsesEarliestFreshBeforeSpoiled()
    {
        var grid = new GridContainer(4, 4);
        var stack = new ItemStack(null, "berry", Berry, 1, spoilAtMinute: 100);
        grid.TryPlace(stack, 0, 0, false);
        grid.MergeIntoExisting(new ItemStack(null, "berry", Berry, 1, spoilAtMinute: 300));
        grid.MergeIntoExisting(new ItemStack(null, "berry", Berry, 1, spoilAtMinute: 200));

        grid.TryConsumeOne(stack, 150, out bool firstSpoiled);

        Assert.IsFalse(firstSpoiled, "상하지 않은 것이 남아 있으면 그것부터 쓴다");
        Assert.AreEqual(1, stack.FreshCount(150), "먼저 상할 200분 묶음을 썼어야 한다");
        Assert.AreEqual(300, stack.NextSpoilAtMinute(150));

        grid.TryConsumeOne(stack, 400, out bool secondSpoiled);

        Assert.IsTrue(secondSpoiled, "상한 것만 남으면 상한 것을 쓴다");
        Assert.AreEqual(1, stack.Count);
    }

    [Test]
    public void Merge_StopsAtMaxStackSize()
    {
        var grid = new GridContainer(4, 4);
        var held = new ItemStack(null, "berry", Berry, 7);
        grid.TryPlace(held, 0, 0, false);
        var incoming = new ItemStack(null, "berry", Berry, 5);

        int moved = grid.MergeIntoExisting(incoming);

        Assert.AreEqual(2, moved);
        Assert.AreEqual(9, held.Count);
        Assert.AreEqual(3, incoming.Count);
    }

    [Test]
    public void ToolsAndBags_DoNotStack()
    {
        var toolSpec = new ItemSpec(maxStackSize: 5, unitWeight: 1f);
        var a = new ItemStack(null, "axe", toolSpec, 1, durability: 10);
        var b = new ItemStack(null, "axe", toolSpec, 1, durability: 10);
        var bagSpec = new ItemSpec(maxStackSize: 5, unitWeight: 1f, bagWidth: 2, bagHeight: 2);
        var bagA = new ItemStack(null, "bag", bagSpec, 1);
        var bagB = new ItemStack(null, "bag", bagSpec, 1);

        Assert.IsFalse(a.CanStackWith(b));
        Assert.IsFalse(bagA.CanStackWith(bagB));
        Assert.AreEqual(1, bagSpec.MaxStackSize);
    }

    [Test]
    public void SplitTo_MovesEarliestBatchesWithNewUid()
    {
        var grid = new GridContainer(4, 4);
        var stack = new ItemStack(null, "berry", Berry, 2, spoilAtMinute: 100);
        grid.TryPlace(stack, 0, 0, false);
        grid.MergeIntoExisting(new ItemStack(null, "berry", Berry, 3, spoilAtMinute: 500));

        ItemStack piece = grid.SplitTo(stack, 3, 1, 0, false);

        Assert.IsNotNull(piece);
        Assert.AreNotEqual(stack.Uid, piece.Uid);
        Assert.AreEqual(3, piece.Count);
        Assert.AreEqual(2, stack.Count);
        Assert.AreEqual(2, piece.SpoiledCount(200), "먼저 상하는 묶음 2개가 같이 따라왔어야 한다");
        Assert.AreEqual(0, stack.SpoiledCount(200));
    }

    [Test]
    public void BagWeight_IncludesContents()
    {
        var bagSpec = new ItemSpec(1, unitWeight: 2f, bagWidth: 3, bagHeight: 3);
        var bag = new ItemStack(null, "bag", bagSpec, 1);
        bag.Contents.TryAutoPlace(new ItemStack(null, "stone", new ItemSpec(10, 0.5f), 4));

        Assert.AreEqual(4f, bag.Weight, 0.001f);
    }
}
