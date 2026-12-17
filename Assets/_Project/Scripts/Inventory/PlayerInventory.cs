using System.Collections.Generic;
using Game.Core;
using Game.Crafting;
using Game.Items;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 플레이어 소지품(PlayerLoadout: 주머니 + 가방 장비 + 단축칸)과 아이템 정의(ItemDatabase)를 잇는다
    /// (docs/design/GAME_DESIGN.md 7장 그리드 인벤토리, 7.1). 얻은 아이템은 자동 배치 순서(겹치기 → 가방 →
    /// 주머니)로 들어가고, 못 담으면 그만큼만 Pickup으로 땅에 떨어진다. IMaterialSource를 구현해
    /// 제작·건설·수리가 소지품을 보관함과 같은 방식으로 쓸 수 있게 한다.
    /// </summary>
    public sealed class PlayerInventory : MonoBehaviour, IMaterialSource
    {
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private Pickup pickupPrefab;
        [SerializeField] private PlayerInventorySettings settings;

        private PlayerLoadout loadout;
        private readonly List<ItemStack> stackBuffer = new List<ItemStack>();

        // GameBootstrap이 Awake에서 저장 파일을 곧바로 복원하므로, 다른 컴포넌트의 Awake 순서에
        // 기대지 않도록 처음 접근하는 시점에 만든다 (직렬화 필드는 Awake 전에 이미 채워져 있다).
        public PlayerLoadout Loadout => loadout ??= new PlayerLoadout(
            settings != null ? settings.PocketWidth : 0,
            settings != null ? settings.PocketHeight : 0,
            settings != null ? settings.WeightLimit : 0f);

        public float WeightLimit => Loadout.WeightLimit;
        public float TotalWeight => Loadout.TotalWeight;

        private void Awake()
        {
            if (itemDatabase == null) Debug.LogError("[PlayerInventory] itemDatabase 참조가 비어 있습니다.", this);
            if (settings == null) Debug.LogError("[PlayerInventory] settings 참조가 비어 있습니다.", this);
        }

        /// <summary>갓 얻은 아이템을 넣는다(부패 시각·내구도를 새로 계산한다). 다 못 담으면 남은 만큼
        /// Pickup을 떨어뜨린다.</summary>
        public void Collect(string itemId, int count)
        {
            if (count <= 0) return;
            ItemDefinition def = FindDefinitionOrWarn(itemId);
            if (def == null) return;

            long spoilAt = 0;
            if (def.IsConsumable && def.Consumable.SpoilMinutes > 0)
            {
                long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;
                spoilAt = now + def.Consumable.SpoilMinutes;
            }
            int durability = def.IsTool ? def.Tool.MaxDurability : -1;

            CollectStack(new ItemStack(null, itemId, ItemSpecs.From(def), count, spoilAt, durability));
        }

        /// <summary>이미 부패 시각·내구도가 정해진 아이템을 그대로 받는다(옛 슬롯 방식의 보관함 꺼내기,
        /// 사망 주머니 회수처럼 "이미 있던" 아이템을 옮길 때 — 상태를 잃지 않는다).</summary>
        public void CollectWithState(string itemId, int count, long spoilAtMinute, int durability)
        {
            if (count <= 0) return;
            ItemDefinition def = FindDefinitionOrWarn(itemId);
            if (def == null) return;
            CollectStack(new ItemStack(null, itemId, ItemSpecs.From(def), count, spoilAtMinute, durability));
        }

        /// <summary>묶음 하나를 자동 배치로 넣는다. 다 못 담으면 남은 만큼 땅에 떨어뜨린다. 물건이 든 가방은 주머니·
        /// 가방에 못 들어가므로(중첩 없음), 가방 장비 칸이 비어 있으면 바로 장착하고 아니면 그대로 떨어뜨린다.</summary>
        public void CollectStack(ItemStack stack)
        {
            if (stack == null || stack.IsEmpty) return;
            if (stack.HasContents && Loadout.EquippedBag == null && Loadout.TryEquipBag(stack)) return;
            int leftover = Loadout.AutoAdd(stack);
            if (leftover > 0) DropToGround(stack);
        }

        /// <summary>묶음을 발밑에 떨어뜨린다(소지품 밖으로 나간 묶음만 넘긴다).</summary>
        public void DropToGround(ItemStack stack)
        {
            if (stack == null || stack.IsEmpty) return;
            if (pickupPrefab == null)
            {
                GameLog.Warning("PlayerInventory", "pickupPrefab이 비어 있어 바닥에 떨어뜨리지 못했습니다.", this);
                return;
            }
            Pickup pickup = Instantiate(pickupPrefab, transform.position, Quaternion.identity);
            pickup.Initialize(stack);
        }

        public int CountOf(string itemId) => Loadout.CountOf(itemId);

        public int Remove(string itemId, int count) => Loadout.RemoveItems(itemId, count);

        /// <summary>아이템 id로 정의를 찾는다(없으면 null).</summary>
        public ItemDefinition FindDefinition(string itemId) => itemDatabase != null ? itemDatabase.Find(itemId) : null;

        /// <summary>소지품 안의 묶음 하나에서 amount개를 치운다. 실제로 치운 개수를 돌려준다.</summary>
        public int RemoveFromStack(ItemStack stack, int amount) => Loadout.RemoveFromStack(stack, amount);

        /// <summary>도구 내구도를 cost만큼 깎는다(0 밑으로 내려가지 않음). 내구도가 없는 묶음이면 아무 일도 안 한다.</summary>
        public void DamageTool(ItemStack stack, int cost)
        {
            if (stack == null || stack.Durability < 0 || cost <= 0) return;
            Loadout.SetDurability(stack, stack.Durability - cost);
        }

        /// <summary>작업대 수리: 내구도를 최대치로 채운다.</summary>
        public void RepairTool(ItemStack stack, int maxDurability) => Loadout.SetDurability(stack, maxDurability);

        /// <summary>소지품 안의 모든 묶음(주머니 먼저, 그다음 가방). 돌려주는 목록은 다음 호출 때 다시 채워진다.</summary>
        public IReadOnlyList<ItemStack> CollectStacks()
        {
            stackBuffer.Clear();
            Loadout.CollectStacks(stackBuffer);
            return stackBuffer;
        }

        /// <summary>
        /// 저장용 평평한 목록 — 묶음의 신선도 묶음마다 한 줄. 장착한 가방도 내용물을 비운 채 한 줄로 남는다.
        /// 그리드 위치·단축칸은 아직 저장하지 않는다(그리드 인벤토리 4단계에서 저장 형식을 바꾼다).
        /// </summary>
        public IEnumerable<(string itemId, int count, long spoilAtMinute, int durability, int slotIndex)> EnumerateSlots()
        {
            var stacks = new List<ItemStack>();
            Loadout.CollectStacks(stacks);
            if (Loadout.EquippedBag != null) stacks.Add(Loadout.EquippedBag);
            foreach (ItemStack stack in stacks)
                foreach (SpoilBatch batch in stack.SpoilBatches)
                    yield return (stack.ItemId, batch.Count, batch.SpoilAtMinute, stack.Durability, -1);
        }

        /// <summary>저장 파일에서 불러올 때 소지품을 비우고 자동 배치로 다시 채운다. 가방이 있으면 먼저
        /// 장착한다(위치·단축칸은 4단계에서 저장한다). 넘치는 것은 발밑에 떨어진다.</summary>
        public void RestoreSlots(IEnumerable<(string itemId, int count, long spoilAtMinute, int durability, int slotIndex)> entries)
        {
            Loadout.Clear();
            if (entries == null) return;
            var rest = new List<ItemStack>();
            foreach ((string itemId, int count, long spoilAtMinute, int durability, int _) in entries)
            {
                ItemDefinition def = FindDefinition(itemId);
                if (def == null || count <= 0) continue;
                var stack = new ItemStack(null, itemId, ItemSpecs.From(def), count, spoilAtMinute, durability);
                if (stack.IsBag && Loadout.EquippedBag == null) Loadout.TryEquipBag(stack);
                else rest.Add(stack);
            }
            foreach (ItemStack stack in rest) CollectStack(stack);
        }

        private ItemDefinition FindDefinitionOrWarn(string itemId)
        {
            ItemDefinition def = FindDefinition(itemId);
            if (def == null) GameLog.Warning("PlayerInventory", $"아이템 id '{itemId}'를 찾지 못했습니다.", this);
            return def;
        }
    }
}
