using TMPro;
using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using Game.Items;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가방 창 (Tab / 패드 Select, docs/design/GAME_DESIGN.md 7). 열려 있는 동안 플레이어 이동을 잠근다.
    /// [임시 — 그리드 인벤토리 5단계에서 그리드 화면으로 바꾼다] 지금은 소지품(주머니·가방) 묶음을 목록으로
    /// 보여주고, 항목을 누르면 지금 고른 단축칸에 그 묶음을 등록한다(가방 장비면 장착한다). [장착] 줄을 누르면
    /// 가방을 벗어 주머니에 넣는다(물건이 들었거나 자리가 없으면 발밑에 떨어뜨린다). 가방을 연 채로 단축칸
    /// 사용 키를 누르면 등록한 아이템을 쓴다.
    /// </summary>
    public sealed class InventoryUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RectTransform listParent;
        [SerializeField] private TMP_Text entryTemplate;
        [SerializeField] private TMP_Text weightText;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private ItemUseController itemUseController;

        private readonly List<TMP_Text> spawnedEntries = new List<TMP_Text>();
        private HotbarSelector hotbar;

        private void Awake()
        {
            if (panelRoot == null) Debug.LogError("[InventoryUI] panelRoot 참조가 비어 있습니다.", this);
            if (listParent == null) Debug.LogError("[InventoryUI] listParent 참조가 비어 있습니다.", this);
            if (entryTemplate == null) Debug.LogError("[InventoryUI] entryTemplate 참조가 비어 있습니다.", this);
            else entryTemplate.gameObject.SetActive(false);
            if (weightText == null) Debug.LogError("[InventoryUI] weightText 참조가 비어 있습니다.", this);
            if (inventory == null) Debug.LogError("[InventoryUI] inventory 참조가 비어 있습니다.", this);
            if (itemDatabase == null) Debug.LogError("[InventoryUI] itemDatabase 참조가 비어 있습니다.", this);
            if (inputReader == null) Debug.LogError("[InventoryUI] inputReader 참조가 비어 있습니다.", this);

            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.ToggleInventoryPressed += HandleTogglePressed;
                inputReader.UICancelPressed += HandleCancelPressed;
            }
            if (inventory != null) inventory.Loadout.Changed += HandleModelChanged;
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.ToggleInventoryPressed -= HandleTogglePressed;
                inputReader.UICancelPressed -= HandleCancelPressed;
                inputReader.SetLocked(this, false); // 열려 있는 채로 비활성화돼도 잠금이 영원히 남지 않게 한다
            }
            if (inventory != null) inventory.Loadout.Changed -= HandleModelChanged;
        }

        private void HandleModelChanged()
        {
            if (panelRoot != null && panelRoot.activeSelf) Refresh();
        }

        private void HandleTogglePressed()
        {
            if (panelRoot != null && panelRoot.activeSelf) { Hide(); return; }
            // 다른 UI(상점·제작대·건설 모드 등)가 이미 잠궈 둔 동안엔 Tab으로 가방까지 겹쳐 열지 않는다.
            if (inputReader != null && inputReader.IsLockedByOthers(this)) return;
            Show();
        }

        private void HandleCancelPressed()
        {
            if (panelRoot != null && panelRoot.activeSelf) Hide();
        }

        private void Show()
        {
            if (panelRoot == null || inventory == null) return;
            if (hotbar == null) hotbar = inventory.GetComponent<HotbarSelector>(); // 처음 열 때 한 번만 찾는다
            Refresh();
            panelRoot.SetActive(true);
            inputReader?.SetLocked(this, true, allowItemUse: true); // 가방을 연 채로 단축칸 아이템을 쓸 수 있다 (7장)
        }

        private void Hide()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            inputReader?.SetLocked(this, false);
        }

        private void Refresh()
        {
            foreach (TMP_Text entry in spawnedEntries)
                if (entry != null) Destroy(entry.gameObject);
            spawnedEntries.Clear();

            long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;
            PlayerLoadout loadout = inventory.Loadout;

            if (loadout.EquippedBag != null)
                AddEntry($"[장착] {DisplayName(loadout.EquippedBag.ItemId)} (누르면 벗기)", Color.white, loadout.EquippedBag);

            IReadOnlyList<ItemStack> stacks = inventory.CollectStacks();
            for (int i = 0; i < stacks.Count; i++)
            {
                ItemStack stack = stacks[i];
                string where = loadout.Pockets.Contains(stack) ? "주머니" : "가방";
                string name = DisplayName(stack.ItemId);
                int spoiledCount = stack.SpoiledCount(now);
                bool allSpoiled = spoiledCount >= stack.Count;
                if (allSpoiled) name += " (상함)";
                else if (spoiledCount > 0) name += $" (상함 {spoiledCount})";
                int quickSlot = QuickSlotOf(loadout, stack);
                string quickLabel = quickSlot >= 0 ? $" [단축 {(quickSlot + 1) % 10}]" : "";

                AddEntry($"[{where}] {name} x{stack.Count}{quickLabel}", allSpoiled ? Color.red : Color.white, stack);
            }

            if (weightText != null)
                weightText.text = $"무게: {inventory.TotalWeight:F1} / {inventory.WeightLimit:F0}";
        }

        private void AddEntry(string text, Color color, ItemStack stack)
        {
            TMP_Text entry = Instantiate(entryTemplate, listParent);
            entry.gameObject.SetActive(true);
            entry.text = text;
            entry.color = color;

            Button button = entry.GetComponent<Button>();
            if (button != null && stack != null)
            {
                ItemStack captured = stack;
                button.onClick.AddListener(() => HandleEntryClicked(captured));
            }
            spawnedEntries.Add(entry);
        }

        private void HandleEntryClicked(ItemStack stack)
        {
            if (inventory == null) return;
            PlayerLoadout loadout = inventory.Loadout;

            if (stack == loadout.EquippedBag)
            {
                if (loadout.Pockets.TryFindFreeSpot(stack, out int x, out int y, out bool rotated)
                    && loadout.TryUnequipBagTo(loadout.Pockets, x, y, rotated)) return;
                inventory.DropToGround(loadout.UnequipBag());
                return;
            }

            if (stack.IsBag && loadout.EquippedBag == null)
            {
                loadout.TryEquipBag(stack, loadout.FindContainerOf(stack));
                return;
            }

            if (hotbar != null) loadout.AssignQuickSlot(hotbar.SelectedIndex, stack);
        }

        private string DisplayName(string itemId)
        {
            ItemDefinition def = itemDatabase != null ? itemDatabase.Find(itemId) : null;
            return def != null ? def.DisplayName : itemId;
        }

        private static int QuickSlotOf(PlayerLoadout loadout, ItemStack stack)
        {
            for (int i = 0; i < PlayerLoadout.QuickSlotCount; i++)
                if (loadout.GetQuickSlotUid(i) == stack.Uid) return i;
            return -1;
        }
    }
}
