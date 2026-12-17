using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using Game.Player;
using Game.Save;
using Game.World;
using UnityEngine;

namespace Game.Items
{
    /// <summary>
    /// 캐비닛 같은 컨테이너 (docs/design/GAME_DESIGN.md 7.1 컨테이너 루팅). E로 열면 컨테이너 그리드와 내 소지품
    /// 그리드가 함께 뜨고 끌어서 옮긴다. 내용물은 처음 열 때 한 번만 루팅 테이블에서 정하고(난이도 배율 적용),
    /// 남은 물건과 그 배치가 저장되어 다시 채워지지 않는다 (ARCHITECTURE.md 3.4: State 0 = 아직 안 열림,
    /// 1 = 내용물 정해짐, Extra = 그리드 JSON).
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(PersistentId))]
    public sealed class Container : MonoBehaviour, IInteractable, IPersistentObject
    {
        // 루팅 테이블에 그리드 크기가 없을 때(0) 쓰는 화면 배치 기본 너비. 실제 크기는 테이블의 containerGridSize로 정한다.
        private const int AutoGridWidth = 5;

        [SerializeField] private PersistentId persistentId;
        [Tooltip("처음 열 때 들어 있는 구성과 그리드 크기. 보상은 밸런스라 비공개 Data/Loot/ 에셋을 참조만 한다.")]
        [SerializeField] private LootTableDefinition lootTable;
        [SerializeField] private string displayName = "캐비닛";
        [SerializeField] private string interactPrompt = "뒤지기";
        [Tooltip("후각 탐지 대상(선택). 안이 비면 꺼서 더 이상 냄새가 나지 않게 한다.")]
        [SerializeField] private ScentSource scentSource;

        private GridContainer grid;
        private bool isRolled;

        public string Id => persistentId != null ? persistentId.Id : "";
        public string InteractPrompt => interactPrompt;
        public HandRequirement RequiredHand => HandRequirement.Any;
        public float HoldSecondsRequired => 0f;

        /// <summary>내용물 그리드. 아직 한 번도 안 열었으면 null.</summary>
        public GridContainer Grid => grid;

        private void Awake()
        {
            if (persistentId == null) Debug.LogError("[Container] persistentId 참조가 비어 있습니다.", this);
        }

        private void OnDisable()
        {
            if (grid != null) GameServices.ContainerScreen?.CloseContainer(grid);
        }

        private void OnDestroy() => SetGrid(null);

        public void Interact(GameObject interactor)
        {
            if (!isRolled) Roll();
            if (grid == null) return;

            IContainerScreen screen = GameServices.ContainerScreen;
            if (screen == null)
            {
                GameLog.Warning("Container", "GameServices.ContainerScreen이 등록되지 않았습니다.", this);
                return;
            }
            screen.OpenContainer(grid, displayName);
        }

        public ObjectStateRecord Capture() =>
            isRolled
                ? new ObjectStateRecord(1, 0, JsonUtility.ToJson(InventorySaveMapper.CaptureContainer(grid)))
                : new ObjectStateRecord(0, 0, null);

        public void Restore(ObjectStateRecord record, long nowMinute)
        {
            isRolled = record.State == 1;
            if (!isRolled)
            {
                SetGrid(null);
                UpdateScent();
                return;
            }

            PlayerInventory specs = GameServices.PlayerInventory;
            if (specs == null)
            {
                GameLog.Warning("Container", "PlayerInventory가 없어 캐비닛 내용물을 되살리지 못했습니다.", this);
                return;
            }
            ContainerGridSaveData data = string.IsNullOrEmpty(record.Extra) ? null : JsonUtility.FromJson<ContainerGridSaveData>(record.Extra);
            GridContainer restored = CreateGrid(SizeFromSave(data));
            var overflow = new List<ItemStack>();
            InventorySaveMapper.RestoreContainer(restored, data, specs, overflow);
            foreach (ItemStack stack in overflow)
                if (!restored.TryAutoPlace(stack))
                    GameLog.Warning("Container", $"캐비닛에 '{stack.ItemId}' x{stack.Count}를 되살리지 못했습니다.", this);
            SetGrid(restored);
            UpdateScent();
        }

        /// <summary>처음 열 때 한 번만 내용물을 정한다.</summary>
        private void Roll()
        {
            PlayerInventory inventory = GameServices.PlayerInventory;
            if (inventory == null) return;

            var pieces = new List<(ItemDefinition def, int count)>();
            if (lootTable != null)
            {
                foreach (ItemAmount amount in lootTable.Items)
                {
                    int count = DifficultyRules.LootCount(amount.Count, GameServices.Difficulty);
                    ItemDefinition def = inventory.FindDefinition(amount.ItemId);
                    if (count <= 0 || def == null) continue;
                    int max = Mathf.Max(1, def.EffectiveMaxStackSize);
                    for (int left = count; left > 0; left -= max)
                        pieces.Add((def, Mathf.Min(left, max)));
                }
            }

            long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;
            SetGrid(FillGrid(pieces, now));
            isRolled = true;
            UpdateScent();
        }

        /// <summary>루팅 테이블의 크기로 만들고 채운다. 크기가 0이면(또는 다 안 들어가면) 들어갈 때까지 줄을 늘린다.</summary>
        private GridContainer FillGrid(List<(ItemDefinition def, int count)> pieces, long nowMinute)
        {
            Vector2Int size = lootTable != null ? lootTable.ContainerGridSize : Vector2Int.zero;
            bool isAuto = size.x <= 0 || size.y <= 0;
            int width = isAuto ? AutoGridWidth : size.x;
            int area = 0;
            foreach ((ItemDefinition def, int _) in pieces)
            {
                area += def.GridWidth * def.GridHeight;
                if (isAuto) width = Mathf.Max(width, Mathf.Min(def.GridWidth, def.GridHeight));
            }
            int height = isAuto ? Mathf.Max(1, Mathf.CeilToInt(area / (float)width)) : size.y;

            GridContainer candidate = null;
            for (int extraRows = 0; extraRows < 8; extraRows++)
            {
                candidate = CreateGrid(new Vector2Int(width, height + extraRows));
                if (TryFill(candidate, pieces, nowMinute)) return candidate;
                if (!isAuto && extraRows == 0)
                    GameLog.Warning("Container", $"루팅 테이블 '{lootTable.Id}'의 그리드({size.x}×{size.y})에 내용물이 다 안 들어가 줄을 늘립니다.", this);
            }
            return candidate;
        }

        private static bool TryFill(GridContainer target, List<(ItemDefinition def, int count)> pieces, long nowMinute)
        {
            foreach ((ItemDefinition def, int count) in pieces)
            {
                ItemStack stack = ItemStackFactory.CreateFresh(def, count, nowMinute);
                target.MergeIntoExisting(stack);
                if (!stack.IsEmpty && !target.TryAutoPlace(stack)) return false;
            }
            return true;
        }

        private Vector2Int SizeFromSave(ContainerGridSaveData data)
        {
            Vector2Int size = lootTable != null ? lootTable.ContainerGridSize : Vector2Int.zero;
            int width = size.x > 0 ? size.x : AutoGridWidth;
            int height = size.y > 0 ? size.y : 1;
            // 저장된 배치가 들어가도록(자동 크기였거나 정의 크기가 줄었을 때) 저장된 위치까지 넓힌다.
            if (data?.items != null)
            {
                PlayerInventory inventory = GameServices.PlayerInventory;
                foreach (GridItemSaveData item in data.items)
                {
                    if (item?.stack == null || inventory == null || !inventory.TryGetSpec(item.stack.itemId, out ItemSpec spec)) continue;
                    int w = item.rotated ? spec.Height : spec.Width;
                    int h = item.rotated ? spec.Width : spec.Height;
                    width = Mathf.Max(width, item.x + w);
                    height = Mathf.Max(height, item.y + h);
                }
            }
            return new Vector2Int(width, height);
        }

        private static GridContainer CreateGrid(Vector2Int size) =>
            new GridContainer(Mathf.Max(1, size.x), Mathf.Max(1, size.y), acceptsFilledBags: true);

        private void SetGrid(GridContainer value)
        {
            if (grid != null) grid.Changed -= UpdateScent;
            grid = value;
            if (grid != null) grid.Changed += UpdateScent;
        }

        private void UpdateScent()
        {
            if (scentSource != null) scentSource.enabled = !isRolled || (grid != null && grid.Items.Count > 0);
        }
    }
}
