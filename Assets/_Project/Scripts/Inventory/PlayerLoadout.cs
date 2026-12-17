using System;
using System.Collections.Generic;

namespace Game.Inventory
{
    /// <summary>
    /// 플레이어 소지품 = 주머니 그리드 + 가방 장비 칸(가방 그리드) + 단축칸 10개
    /// (docs/design/GAME_DESIGN.md 7장 그리드 인벤토리·단축칸·장비 칸). 순수 C# 모델이다.
    /// - 자동 배치(채집·줍기): 같은 종류에 겹치기 → 가방 빈 자리(회전 포함) → 주머니 빈 자리. 남으면 그 개수를
    ///   돌려주고, 호출한 쪽이 땅에 떨어뜨린다.
    /// - 단축칸은 소지품 안의 묶음 하나(Uid)를 가리킨다. 그 묶음이 소지품 밖으로 나가거나 다 쓰이면 풀린다.
    /// - 머리·몸 장비 칸은 방호 장비가 생기는 단계에서 더한다.
    /// </summary>
    public sealed class PlayerLoadout
    {
        public const int QuickSlotCount = 10;

        private readonly string[] quickSlotUids = new string[QuickSlotCount];
        private readonly float baseWeightLimit;

        public GridContainer Pockets { get; }
        public ItemStack EquippedBag { get; private set; }

        /// <summary>장착한 가방의 그리드. 가방이 없으면 null.</summary>
        public GridContainer BagGrid => EquippedBag != null ? EquippedBag.Contents : null;

        public float WeightLimit => baseWeightLimit + (EquippedBag != null ? EquippedBag.Spec.BagWeightBonus : 0f);
        public float TotalWeight => Pockets.TotalWeight + (EquippedBag != null ? EquippedBag.Weight : 0f);

        /// <summary>그리드 내용·가방 장비·단축칸 중 무엇이든 바뀌면 발행한다.</summary>
        public event Action Changed;

        public PlayerLoadout(int pocketWidth, int pocketHeight, float baseWeightLimit)
        {
            Pockets = new GridContainer(pocketWidth, pocketHeight);
            this.baseWeightLimit = baseWeightLimit > 0f ? baseWeightLimit : 0f;
            Pockets.Changed += HandleContentsChanged;
        }

        /// <summary>
        /// 자리를 고르지 않고 소지품에 넣는다. incoming의 개수는 들어간 만큼 줄어든다(일부가 다른 묶음에 겹치거나
        /// 최대 개수 단위로 나뉘어 놓인다). 다 넣지 못한 개수를 돌려준다 — 0이면 전부 들어갔다.
        /// </summary>
        public int AutoAdd(ItemStack incoming)
        {
            if (incoming == null || incoming.IsEmpty) return 0;

            GridContainer bag = BagGrid;
            if (bag != null) bag.MergeIntoExisting(incoming);
            Pockets.MergeIntoExisting(incoming);

            while (!incoming.IsEmpty)
            {
                GridContainer target = null;
                int x = 0, y = 0;
                bool rotated = false;
                if (bag != null && bag.TryFindFreeSpot(incoming, out x, out y, out rotated)) target = bag;
                else if (Pockets.TryFindFreeSpot(incoming, out x, out y, out rotated)) target = Pockets;
                if (target == null) break;

                // 같은 종류는 크기가 같으므로, 찾은 자리에 최대 개수만큼 떼어 놓는다.
                ItemStack piece = incoming.Count <= incoming.Spec.MaxStackSize
                    ? incoming
                    : incoming.Split(incoming.Spec.MaxStackSize);
                if (piece == null || !target.TryPlace(piece, x, y, rotated)) break;
                if (piece == incoming) return 0;
            }

            return incoming.Count;
        }

        /// <summary>소지품(주머니·가방 그리드) 안에 있는가. 장착한 가방 자체는 소지품 '안'이 아니다.</summary>
        public bool Owns(ItemStack stack) => FindContainerOf(stack) != null;

        public GridContainer FindContainerOf(ItemStack stack)
        {
            if (stack == null) return null;
            if (Pockets.Contains(stack)) return Pockets;
            GridContainer bag = BagGrid;
            return bag != null && bag.Contains(stack) ? bag : null;
        }

        public ItemStack FindByUid(string uid)
        {
            ItemStack found = Pockets.FindByUid(uid);
            if (found != null) return found;
            GridContainer bag = BagGrid;
            return bag != null ? bag.FindByUid(uid) : null;
        }

        /// <summary>소지품 안의 모든 묶음을 into에 담는다(주머니 먼저, 그다음 가방).</summary>
        public void CollectStacks(List<ItemStack> into)
        {
            if (into == null) return;
            AddStacks(Pockets, into);
            if (BagGrid != null) AddStacks(BagGrid, into);
        }

        // ---------- 가방 장비 ----------

        /// <summary>가방을 장착한다. source가 있으면(그리드에서 끌어온 경우) 거기서 뺀다. 이미 가방이 있으면 실패.</summary>
        public bool TryEquipBag(ItemStack bag, GridContainer source = null)
        {
            if (bag == null || !bag.IsBag || EquippedBag != null) return false;
            if (source != null && !source.Contains(bag)) return false;
            source?.Remove(bag);

            EquippedBag = bag;
            EquippedBag.Contents.Changed += HandleContentsChanged;
            HandleContentsChanged();
            return true;
        }

        /// <summary>가방을 벗어 target의 (x, y)에 놓는다. 물건이 든 가방은 보관함 같은 그리드에만 놓인다.</summary>
        public bool TryUnequipBagTo(GridContainer target, int x, int y, bool rotated)
        {
            if (EquippedBag == null || target == null) return false;
            if (!target.CanPlace(EquippedBag, x, y, rotated)) return false;
            ItemStack bag = UnequipBag();
            return target.TryPlace(bag, x, y, rotated);
        }

        /// <summary>가방을 벗어 돌려준다(바닥에 떨어뜨릴 때). 안의 물건은 가방에 그대로 남는다.</summary>
        public ItemStack UnequipBag()
        {
            ItemStack bag = EquippedBag;
            if (bag == null) return null;
            bag.Contents.Changed -= HandleContentsChanged;
            EquippedBag = null;
            HandleContentsChanged();
            return bag;
        }

        // ---------- 단축칸 ----------

        public string GetQuickSlotUid(int index) => IsValidQuickSlot(index) ? quickSlotUids[index] : null;

        public ItemStack GetQuickSlot(int index)
        {
            string uid = GetQuickSlotUid(index);
            return string.IsNullOrEmpty(uid) ? null : FindByUid(uid);
        }

        /// <summary>소지품 안의 묶음을 단축칸에 등록한다. 다른 칸에 등록돼 있었으면 그 칸은 비운다.</summary>
        public bool AssignQuickSlot(int index, ItemStack stack)
        {
            if (!IsValidQuickSlot(index) || !Owns(stack)) return false;
            for (int i = 0; i < quickSlotUids.Length; i++)
                if (quickSlotUids[i] == stack.Uid) quickSlotUids[i] = null;
            quickSlotUids[index] = stack.Uid;
            Changed?.Invoke();
            return true;
        }

        public void ClearQuickSlot(int index)
        {
            if (!IsValidQuickSlot(index) || quickSlotUids[index] == null) return;
            quickSlotUids[index] = null;
            Changed?.Invoke();
        }

        // ---------- 묶음 상태 바꾸기 (어느 그리드에 있든) ----------

        public bool TryConsumeOne(ItemStack stack, long nowMinute, out bool wasSpoiled)
        {
            wasSpoiled = false;
            GridContainer container = FindContainerOf(stack);
            return container != null && container.TryConsumeOne(stack, nowMinute, out wasSpoiled);
        }

        public int RemoveFromStack(ItemStack stack, int amount)
        {
            GridContainer container = FindContainerOf(stack);
            return container != null ? container.RemoveFromStack(stack, amount) : 0;
        }

        public bool SetDurability(ItemStack stack, int value)
        {
            GridContainer container = FindContainerOf(stack);
            return container != null && container.SetDurability(stack, value);
        }

        // ---------- 재료 세기·빼기 (제작·건설) ----------

        public int CountOf(string itemId)
        {
            int total = Pockets.CountOf(itemId);
            if (BagGrid != null) total += BagGrid.CountOf(itemId);
            return total;
        }

        /// <summary>가방 먼저, 모자란 만큼 주머니에서 뺀다(주머니는 자주 쓰는 물건용). 실제로 뺀 개수를 돌려준다.</summary>
        public int RemoveItems(string itemId, int count)
        {
            int removed = BagGrid != null ? BagGrid.RemoveItems(itemId, count) : 0;
            if (removed < count) removed += Pockets.RemoveItems(itemId, count - removed);
            return removed;
        }

        /// <summary>주머니·가방 장비·단축칸을 모두 비운다(저장 불러오기 전).</summary>
        public void Clear()
        {
            if (EquippedBag != null)
            {
                EquippedBag.Contents.Changed -= HandleContentsChanged;
                EquippedBag = null;
            }
            Array.Clear(quickSlotUids, 0, quickSlotUids.Length);
            Pockets.Clear();
        }

        private void HandleContentsChanged()
        {
            for (int i = 0; i < quickSlotUids.Length; i++)
                if (quickSlotUids[i] != null && FindByUid(quickSlotUids[i]) == null) quickSlotUids[i] = null;
            Changed?.Invoke();
        }

        private static bool IsValidQuickSlot(int index) => index >= 0 && index < QuickSlotCount;

        private static void AddStacks(GridContainer grid, List<ItemStack> into)
        {
            IReadOnlyList<GridItem> gridItems = grid.Items;
            for (int i = 0; i < gridItems.Count; i++) into.Add(gridItems[i].Stack);
        }
    }
}
