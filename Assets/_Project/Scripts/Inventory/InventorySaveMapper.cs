using System.Collections.Generic;
using Game.Save;

namespace Game.Inventory
{
    /// <summary>
    /// 그리드 인벤토리 상태(ItemStack·GridContainer·PlayerLoadout)와 저장 DTO 사이를 바꾼다 (ARCHITECTURE.md
    /// 4.10, Memento — 저장 DTO와 런타임 객체를 섞지 않는다). 순수 함수라 EditMode 테스트로 왕복을 확인한다.
    /// </summary>
    public static class InventorySaveMapper
    {
        public static ItemStackSaveData ToData(ItemStack stack)
        {
            var data = new ItemStackSaveData
            {
                uid = stack.Uid,
                itemId = stack.ItemId,
                durability = stack.Durability
            };
            foreach (SpoilBatch batch in stack.SpoilBatches)
                data.batches.Add(new SpoilBatchSaveData { count = batch.Count, spoilAtMinute = batch.SpoilAtMinute });
            return data;
        }

        /// <summary>저장된 묶음을 되살린다. 정의에 없는 아이템이거나 개수가 0이면 null.</summary>
        public static ItemStack FromData(ItemStackSaveData data, IItemSpecSource specs)
        {
            if (data == null || string.IsNullOrEmpty(data.itemId) || specs == null) return null;
            if (!specs.TryGetSpec(data.itemId, out ItemSpec spec)) return null;

            var batches = new List<SpoilBatch>();
            if (data.batches != null)
                foreach (SpoilBatchSaveData batch in data.batches)
                    if (batch != null && batch.count > 0) batches.Add(new SpoilBatch(batch.count, batch.spoilAtMinute));
            if (batches.Count == 0) return null;

            return new ItemStack(data.uid, data.itemId, spec, batches, data.durability);
        }

        public static List<GridItemSaveData> CaptureGrid(GridContainer grid)
        {
            var list = new List<GridItemSaveData>();
            if (grid == null) return list;
            foreach (GridItem item in grid.Items)
                list.Add(new GridItemSaveData { stack = ToData(item.Stack), x = item.X, y = item.Y, rotated = item.IsRotated });
            return list;
        }

        /// <summary>그리드를 비우지 않고 저장된 자리에 그대로 놓는다. 자리가 안 맞으면(정의의 크기가 바뀌는 등)
        /// overflow에 담아 호출한 쪽이 자동 배치하게 한다.</summary>
        public static void RestoreGrid(GridContainer grid, List<GridItemSaveData> items, IItemSpecSource specs, List<ItemStack> overflow)
        {
            if (grid == null || items == null) return;
            foreach (GridItemSaveData item in items)
            {
                ItemStack stack = item != null ? FromData(item.stack, specs) : null;
                if (stack == null) continue;
                if (!grid.TryPlace(stack, item.x, item.y, item.rotated)) overflow?.Add(stack);
            }
        }

        public static BagSaveData CaptureBag(ItemStack bag)
        {
            return new BagSaveData { bag = ToData(bag), contents = CaptureGrid(bag.Contents) };
        }

        /// <summary>가방과 그 내용물을 되살린다. 가방이 아니게 됐으면(정의가 바뀜) 내용물은 overflow로 보낸다.</summary>
        public static ItemStack RestoreBag(BagSaveData data, IItemSpecSource specs, List<ItemStack> overflow)
        {
            ItemStack bag = data != null ? FromData(data.bag, specs) : null;
            if (bag == null) return null;
            if (bag.IsBag) RestoreGrid(bag.Contents, data.contents, specs, overflow);
            else AddAllTo(data.contents, specs, overflow);
            return bag;
        }

        /// <summary>그리드에 놓지 않고 묶음만 되살려 overflow에 담는다(놓을 그리드가 없어진 내용물).</summary>
        private static void AddAllTo(List<GridItemSaveData> items, IItemSpecSource specs, List<ItemStack> overflow)
        {
            if (items == null || overflow == null) return;
            foreach (GridItemSaveData item in items)
            {
                ItemStack stack = item != null ? FromData(item.stack, specs) : null;
                if (stack != null) overflow.Add(stack);
            }
        }

        /// <summary>보관함·캐비닛 그리드를 저장한다. 그리드에 놓인 가방의 내용물도 함께 적는다.</summary>
        public static ContainerGridSaveData CaptureContainer(GridContainer grid)
        {
            var data = new ContainerGridSaveData { items = CaptureGrid(grid) };
            if (grid == null) return data;
            foreach (GridItem item in grid.Items)
                if (item.Stack.HasContents)
                    data.bagContents.Add(new BagContentsSaveData { bagUid = item.Stack.Uid, contents = CaptureGrid(item.Stack.Contents) });
            return data;
        }

        /// <summary>그리드를 비우고 저장된 대로 되살린다. 저장된 자리에 못 놓은 것은 overflow에 담는다.</summary>
        public static void RestoreContainer(GridContainer grid, ContainerGridSaveData data, IItemSpecSource specs, List<ItemStack> overflow)
        {
            if (grid == null) return;
            grid.Clear();
            if (data == null) return;
            RestoreGrid(grid, data.items, specs, overflow);
            if (data.bagContents == null) return;
            foreach (BagContentsSaveData bag in data.bagContents)
            {
                if (bag == null) continue;
                ItemStack stack = grid.FindByUid(bag.bagUid);
                if (stack == null && overflow != null)
                    foreach (ItemStack o in overflow) if (o.Uid == bag.bagUid) { stack = o; break; }
                if (stack != null && stack.IsBag) RestoreGrid(stack.Contents, bag.contents, specs, overflow);
                else AddAllTo(bag.contents, specs, overflow);
            }
        }

        public static PlayerInventorySaveData Capture(PlayerLoadout loadout)
        {
            var data = new PlayerInventorySaveData { pockets = CaptureGrid(loadout.Pockets) };
            if (loadout.EquippedBag != null)
            {
                data.hasBag = true;
                data.equippedBag = CaptureBag(loadout.EquippedBag);
            }
            for (int i = 0; i < PlayerLoadout.QuickSlotCount; i++)
                data.quickSlots.Add(loadout.GetQuickSlotUid(i) ?? "");
            return data;
        }

        /// <summary>
        /// 소지품을 비우고 저장된 대로 되살린다. 자리가 안 맞아 놓지 못한 묶음은 overflow에 담는다 — 호출한 쪽이
        /// 자동 배치(넘치면 땅에)한 다음 RestoreQuickSlots를 불러 단축칸을 되살린다.
        /// </summary>
        public static void Restore(PlayerLoadout loadout, PlayerInventorySaveData data, IItemSpecSource specs, List<ItemStack> overflow)
        {
            loadout.Clear();
            if (data == null) return;

            if (data.hasBag)
            {
                ItemStack bag = RestoreBag(data.equippedBag, specs, overflow);
                if (bag != null && !(bag.IsBag && loadout.TryEquipBag(bag))) overflow?.Add(bag);
            }
            RestoreGrid(loadout.Pockets, data.pockets, specs, overflow);
        }

        public static void RestoreQuickSlots(PlayerLoadout loadout, PlayerInventorySaveData data)
        {
            if (data?.quickSlots == null) return;
            for (int i = 0; i < data.quickSlots.Count && i < PlayerLoadout.QuickSlotCount; i++)
            {
                ItemStack stack = loadout.FindByUid(data.quickSlots[i]);
                if (stack != null) loadout.AssignQuickSlot(i, stack);
            }
        }
    }
}
