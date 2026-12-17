using System.Collections.Generic;
using Game.Core;
using Game.Crafting;
using Game.Inventory;
using Game.Items;
using Game.Player;
using Game.Save;
using UnityEngine;

namespace Game.Building
{
    /// <summary>
    /// 은신처 보관함 (docs/design/GAME_DESIGN.md 8장, 7장 그리드 인벤토리). 그리드 하나(크기는 StructureDefinition의
    /// StorageGridSize)를 가지며 물건이 든 가방도 그대로 넣을 수 있다. IMaterialSource로 제작·건설·수리에 쓰인다
    /// (가방 안의 재료까지 센다). 내용물은 바뀔 때마다 StructureInstance.Extra에 JSON으로 적어(Flush), 씬이
    /// 언로드돼도 HubStructureRegistry를 통해 남는다.
    /// </summary>
    public sealed class StorageContainer : MonoBehaviour, IMaterialSource, IInteractable
    {
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private string interactPrompt = "보관함 열기";

        private StructureInstance structureInstance;
        private GridContainer grid;

        public GridContainer Grid => grid ??= BuildFromExtra();

        public string InteractPrompt => interactPrompt;
        public HandRequirement RequiredHand => HandRequirement.Any;
        public float HoldSecondsRequired => 0f;

        private void Awake()
        {
            structureInstance = GetComponent<StructureInstance>();
            if (structureInstance == null) Debug.LogError("[StorageContainer] StructureInstance가 없습니다.", this);
            if (itemDatabase == null) Debug.LogError("[StorageContainer] itemDatabase 참조가 비어 있습니다.", this);
        }

        private void OnEnable() => GameServices.StorageRegistry?.Register(this);

        private void OnDisable()
        {
            if (grid != null) GameServices.ContainerScreen?.CloseContainer(grid);
            Flush();
            GameServices.StorageRegistry?.Unregister(this);
        }

        public void Interact(GameObject interactor)
        {
            var screen = GameServices.ContainerScreen;
            if (screen == null)
            {
                GameLog.Warning("StorageContainer", "GameServices.ContainerScreen이 등록되지 않았습니다.", this);
                return;
            }
            screen.OpenContainer(Grid, structureInstance != null && structureInstance.Definition != null
                ? structureInstance.Definition.DisplayName
                : "보관함");
        }

        public int CountOf(string itemId) => Grid.CountOf(itemId);

        public int Remove(string itemId, int count) => Grid.RemoveItems(itemId, count); // Changed → Flush

        /// <summary>철거할 때 내용물을 통째로 꺼낸다(그리드는 비운다).</summary>
        public List<ItemStack> TakeAll()
        {
            var all = new List<ItemStack>();
            foreach (GridItem item in Grid.Items) all.Add(item.Stack);
            Grid.Clear();
            return all;
        }

        private GridContainer BuildFromExtra()
        {
            Vector2Int size = structureInstance != null && structureInstance.Definition != null
                ? structureInstance.Definition.StorageGridSize
                : Vector2Int.one;
            var built = new GridContainer(Mathf.Max(1, size.x), Mathf.Max(1, size.y), acceptsFilledBags: true);

            string json = structureInstance != null ? structureInstance.Extra : null;
            if (!string.IsNullOrEmpty(json))
            {
                ContainerGridSaveData data = JsonUtility.FromJson<ContainerGridSaveData>(json);
                var overflow = new List<ItemStack>();
                InventorySaveMapper.RestoreContainer(built, data, new ItemDatabaseSpecSource(itemDatabase), overflow);
                foreach (ItemStack stack in overflow)
                    if (!built.TryAutoPlace(stack))
                        GameLog.Warning("StorageContainer", $"보관함 크기가 줄어 '{stack.ItemId}' x{stack.Count}를 되살리지 못했습니다.", this);
            }

            built.Changed += Flush;
            grid = built;
            return built;
        }

        private void Flush()
        {
            if (structureInstance == null || grid == null) return;
            structureInstance.Extra = JsonUtility.ToJson(InventorySaveMapper.CaptureContainer(grid));
        }
    }
}
