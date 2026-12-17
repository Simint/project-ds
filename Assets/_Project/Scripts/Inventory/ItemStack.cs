using System;
using System.Collections.Generic;

namespace Game.Inventory
{
    /// <summary>
    /// 그리드에 놓이는 아이템 한 자리(겹친 묶음)의 상태 (docs/design/GAME_DESIGN.md 7장). 저장 대상이다.
    /// - Uid: 단축칸 등록·저장에 쓰는 고유 id. 나누면 새 묶음은 새 Uid를 받는다.
    /// - 신선도: 같은 시각에 상하는 개수끼리 SpoilBatch로 따로 기억한다(먼저 상하는 것이 앞). 상하지 않는
    ///   아이템은 SpoilAtMinute 0인 묶음 하나만 가진다. 상함 판정은 보여 주거나 쓸 때 한다(lazy).
    /// - Contents: 가방 장비만 가지는 가방 그리드. 가방을 벗거나 옮겨도 내용물이 그대로 따라간다.
    /// 상태를 바꾸는 메서드는 internal이다 — 그리드(GridContainer)를 거쳐야 Changed가 발행된다.
    /// </summary>
    public sealed class ItemStack
    {
        private readonly List<SpoilBatch> batches = new List<SpoilBatch>();

        public string Uid { get; }
        public string ItemId { get; }
        public ItemSpec Spec { get; }
        public int Count { get; private set; }

        /// <summary>내구도가 있는 도구·무기만 쓴다. -1 = 내구도 없음.</summary>
        public int Durability { get; private set; }

        /// <summary>가방 장비의 가방 그리드. 가방이 아니면 null.</summary>
        public GridContainer Contents { get; }

        public IReadOnlyList<SpoilBatch> SpoilBatches => batches;
        public bool IsBag => Contents != null;
        public bool HasContents => Contents != null && Contents.Items.Count > 0;
        public bool IsEmpty => Count <= 0;
        public int RemainingCapacity => Spec.MaxStackSize - Count;

        /// <summary>자기 개수만큼의 무게 + 가방이면 안에 든 물건의 무게.</summary>
        public float Weight => Count * Spec.UnitWeight + (Contents != null ? Contents.TotalWeight : 0f);

        public ItemStack(string uid, string itemId, ItemSpec spec, int count, long spoilAtMinute = 0, int durability = -1)
        {
            Uid = string.IsNullOrEmpty(uid) ? NewUid() : uid;
            ItemId = itemId;
            Spec = spec;
            Durability = durability;
            if (spec.IsBag) Contents = new GridContainer(spec.BagWidth, spec.BagHeight);
            if (count > 0) AddBatch(count, spoilAtMinute);
        }

        /// <summary>저장 파일에서 되살릴 때 쓴다 — 신선도 묶음을 그대로 받는다.</summary>
        public ItemStack(string uid, string itemId, ItemSpec spec, IReadOnlyList<SpoilBatch> spoilBatches, int durability = -1)
            : this(uid, itemId, spec, 0, 0, durability)
        {
            if (spoilBatches == null) return;
            for (int i = 0; i < spoilBatches.Count; i++)
                if (spoilBatches[i].Count > 0) AddBatch(spoilBatches[i].Count, spoilBatches[i].SpoilAtMinute);
        }

        public static string NewUid() => Guid.NewGuid().ToString("N");

        /// <summary>같은 종류끼리 한 자리에 겹칠 수 있는가. 가방·내구도 있는 아이템·최대 1개짜리는 겹치지 않는다.</summary>
        public bool CanStackWith(ItemStack other)
        {
            return other != null && other != this
                && other.ItemId == ItemId
                && Spec.MaxStackSize > 1
                && !IsBag && !other.IsBag
                && Durability < 0 && other.Durability < 0;
        }

        /// <summary>지금 시각 기준으로 상하지 않은 개수.</summary>
        public int FreshCount(long nowMinute)
        {
            int fresh = 0;
            for (int i = 0; i < batches.Count; i++)
                if (!batches[i].IsSpoiled(nowMinute)) fresh += batches[i].Count;
            return fresh;
        }

        public int SpoiledCount(long nowMinute) => Count - FreshCount(nowMinute);

        /// <summary>상하지 않은 것 중 가장 먼저 상할 묶음의 시각(신선도 막대 기준). 없으면 0.</summary>
        public long NextSpoilAtMinute(long nowMinute)
        {
            for (int i = 0; i < batches.Count; i++)
                if (!batches[i].NeverSpoils && !batches[i].IsSpoiled(nowMinute)) return batches[i].SpoilAtMinute;
            return 0;
        }

        internal void SetDurability(int value) => Durability = value;

        /// <summary>한 개를 쓴다. 상하지 않은 것 중 가장 먼저 상할 것부터, 상한 것만 남았으면 상한 것을 쓴다.
        /// 쓴 것이 상한 것이었는지 돌려준다.</summary>
        internal bool ConsumeOne(long nowMinute)
        {
            if (batches.Count == 0) return false;
            int index = 0;
            for (int i = 0; i < batches.Count; i++)
            {
                if (!batches[i].IsSpoiled(nowMinute))
                {
                    index = i;
                    break;
                }
            }

            bool wasSpoiled = batches[index].IsSpoiled(nowMinute);
            TakeFromBatch(index, 1);
            return wasSpoiled;
        }

        /// <summary>먼저 상하는 묶음부터 치운다(상한 것이 먼저 빠진다). 실제로 치운 개수를 돌려준다.</summary>
        internal int Remove(int amount)
        {
            int remaining = amount;
            while (remaining > 0 && batches.Count > 0)
            {
                int take = Math.Min(remaining, batches[0].Count);
                TakeFromBatch(0, take);
                remaining -= take;
            }
            return amount - remaining;
        }

        /// <summary>other에서 amount개(먼저 상하는 묶음부터)를 이 묶음으로 옮긴다. 최대 개수를 넘기지 않는다.
        /// 옮긴 개수를 돌려준다.</summary>
        internal int AbsorbFrom(ItemStack other, int amount)
        {
            if (!CanStackWith(other)) return 0;
            int move = Math.Min(Math.Min(amount, other.Count), RemainingCapacity);
            int moved = 0;
            while (moved < move && other.batches.Count > 0)
            {
                SpoilBatch first = other.batches[0];
                int take = Math.Min(move - moved, first.Count);
                other.TakeFromBatch(0, take);
                AddBatch(take, first.SpoilAtMinute);
                moved += take;
            }
            return moved;
        }

        /// <summary>amount개(먼저 상하는 묶음부터)를 떼어 새 Uid의 묶음으로 만든다. 0 &lt; amount &lt; Count가
        /// 아니면 null.</summary>
        internal ItemStack Split(int amount)
        {
            if (amount <= 0 || amount >= Count || IsBag) return null;
            var piece = new ItemStack(NewUid(), ItemId, Spec, 0, 0, Durability);
            int moved = 0;
            while (moved < amount && batches.Count > 0)
            {
                SpoilBatch first = batches[0];
                int take = Math.Min(amount - moved, first.Count);
                TakeFromBatch(0, take);
                piece.AddBatch(take, first.SpoilAtMinute);
                moved += take;
            }
            return piece;
        }

        private void AddBatch(int count, long spoilAtMinute)
        {
            var added = new SpoilBatch(count, spoilAtMinute);
            Count += count;
            for (int i = 0; i < batches.Count; i++)
            {
                if (batches[i].SpoilAtMinute == added.SpoilAtMinute)
                {
                    batches[i] = new SpoilBatch(batches[i].Count + count, added.SpoilAtMinute);
                    return;
                }
                if (batches[i].SortKey > added.SortKey)
                {
                    batches.Insert(i, added);
                    return;
                }
            }
            batches.Add(added);
        }

        private void TakeFromBatch(int index, int amount)
        {
            SpoilBatch batch = batches[index];
            int left = batch.Count - amount;
            if (left > 0) batches[index] = new SpoilBatch(left, batch.SpoilAtMinute);
            else batches.RemoveAt(index);
            Count -= amount;
        }
    }
}
