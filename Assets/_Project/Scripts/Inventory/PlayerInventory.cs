using System.Collections.Generic;
using Game.Core;
using Game.Save;
using Game.Crafting;
using Game.Items;
using Game.Maps;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 플레이어 소지품(PlayerLoadout: 주머니 + 가방 장비 + 단축칸)과 아이템 정의(ItemDatabase)를 잇는다
    /// (docs/design/GAME_DESIGN.md 7장 그리드 인벤토리, 7.1). 얻은 아이템은 자동 배치 순서(겹치기 → 가방 →
    /// 주머니)로 들어가고, 못 담으면 그만큼만 Pickup으로 땅에 떨어진다. IMaterialSource를 구현해
    /// 제작·건설·수리가 소지품을 보관함과 같은 방식으로 쓸 수 있게 한다.
    /// </summary>
    public sealed class PlayerInventory : MonoBehaviour, IMaterialSource, IItemSpecSource
    {
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private Pickup pickupPrefab;
        [SerializeField] private PlayerInventorySettings settings;

        private PlayerLoadout loadout;
        private readonly List<ItemStack> stackBuffer = new List<ItemStack>();
        private readonly List<ItemStack> pendingDrops = new List<ItemStack>();
        private MapLoader mapLoader;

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
            if (pickupPrefab == null) Debug.LogError("[PlayerInventory] pickupPrefab 참조가 비어 있습니다.", this);
        }

        private void Start()
        {
            mapLoader = GameServices.MapLoader;
            if (mapLoader != null) mapLoader.MapChanged += HandleMapChanged;
        }

        private void OnEnable()
        {
            if (mapLoader != null) mapLoader.MapChanged += HandleMapChanged;
        }

        private void OnDisable()
        {
            if (mapLoader != null) mapLoader.MapChanged -= HandleMapChanged;
        }

        /// <summary>불러오기 때 못 담은 것은 맵이 열린 뒤에 떨어뜨린다 — 그전에 만들면 상주 씬(Boot)에 생겨 모든
        /// 맵에 따라다닌다.</summary>
        private void HandleMapChanged(MapDefinition map)
        {
            if (pendingDrops.Count == 0) return;
            foreach (ItemStack stack in pendingDrops) CollectStack(stack);
            pendingDrops.Clear();
        }

        /// <summary>갓 얻은 아이템을 넣는다(부패 시각·내구도를 새로 계산한다). 다 못 담으면 남은 만큼
        /// Pickup을 떨어뜨린다.</summary>
        public void Collect(string itemId, int count)
        {
            if (count <= 0) return;
            ItemDefinition def = FindDefinitionOrWarn(itemId);
            if (def == null) return;

            long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;
            // 가방은 나눌 수 없는 묶음이라(ItemStack.Split) 여러 개를 한 묶음으로 만들면 놓을 수 없다 — 하나씩 만든다.
            // 나머지는 자동 배치가 최대 개수 단위로 나눠 놓고, 넘친 것은 한 묶음으로 떨어진다.
            if (def.IsBag)
            {
                for (int i = 0; i < count; i++) CollectStack(ItemStackFactory.CreateFresh(def, 1, now));
                return;
            }
            CollectStack(ItemStackFactory.CreateFresh(def, count, now));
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
            pickup.Initialize(stack, waitForPlayerExit: true);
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

        public bool TryGetSpec(string itemId, out ItemSpec spec)
        {
            ItemDefinition def = FindDefinition(itemId);
            spec = def != null ? ItemSpecs.From(def) : default;
            return def != null;
        }

        /// <summary>저장용 스냅숏 — 주머니·가방 그리드 위치와 회전, 장착한 가방과 내용물, 단축칸.</summary>
        public PlayerInventorySaveData CaptureSave() => InventorySaveMapper.Capture(Loadout);

        /// <summary>저장 파일에서 불러올 때 소지품을 비우고 저장된 자리에 그대로 되살린다. 자리가 안 맞는 것(정의의
        /// 칸 크기가 바뀌는 등)은 자동 배치로 다시 넣고 넘치면 발밑에 떨어뜨린 뒤, 단축칸 등록을 되살린다.</summary>
        public void RestoreSave(PlayerInventorySaveData data)
        {
            var overflow = new List<ItemStack>();
            InventorySaveMapper.Restore(Loadout, data, this, overflow);
            pendingDrops.Clear();
            foreach (ItemStack stack in overflow)
            {
                if (stack.HasContents && Loadout.EquippedBag == null && Loadout.TryEquipBag(stack)) continue;
                if (Loadout.AutoAdd(stack) > 0) pendingDrops.Add(stack);
            }
            InventorySaveMapper.RestoreQuickSlots(Loadout, data);
        }

        private ItemDefinition FindDefinitionOrWarn(string itemId)
        {
            ItemDefinition def = FindDefinition(itemId);
            if (def == null) GameLog.Warning("PlayerInventory", $"아이템 id '{itemId}'를 찾지 못했습니다.", this);
            return def;
        }
    }
}
