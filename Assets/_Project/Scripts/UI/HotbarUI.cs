using TMPro;
using Game.Core;
using Game.Inventory;
using Game.Items;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 화면 아래 단축칸 1~0 표시 (docs/design/GAME_DESIGN.md 9.5 HUD 배치, 7장 단축칸). 칸마다 등록된
    /// 소지품 묶음을 보여주고, 상한 것이 섞여 있으면 그 개수를, 모두 상했으면 빨갛게, 현재 선택된 칸은
    /// 이름 앞에 표시를 붙인다.
    /// </summary>
    public sealed class HotbarUI : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private HotbarSelector hotbar;
        [SerializeField] private TMP_Text[] slotContentLabels = System.Array.Empty<TMP_Text>();

        private void Awake()
        {
            if (inventory == null) Debug.LogError("[HotbarUI] inventory 참조가 비어 있습니다.", this);
            if (itemDatabase == null) Debug.LogError("[HotbarUI] itemDatabase 참조가 비어 있습니다.", this);
            if (hotbar == null) Debug.LogError("[HotbarUI] hotbar 참조가 비어 있습니다.", this);
        }

        private void OnEnable()
        {
            if (inventory != null) inventory.Loadout.Changed += Refresh;
            if (hotbar != null) hotbar.SelectedIndexChanged += HandleSelectedIndexChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.Loadout.Changed -= Refresh;
            if (hotbar != null) hotbar.SelectedIndexChanged -= HandleSelectedIndexChanged;
        }

        private void HandleSelectedIndexChanged(int _) => Refresh();

        private void Refresh()
        {
            if (inventory == null) return;
            long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;

            for (int i = 0; i < slotContentLabels.Length; i++)
            {
                if (slotContentLabels[i] == null) continue;
                ItemStack stack = inventory.Loadout.GetQuickSlot(i);
                if (stack == null || stack.IsEmpty)
                {
                    slotContentLabels[i].text = hotbar != null && hotbar.SelectedIndex == i ? "▶" : "";
                    continue;
                }

                ItemDefinition def = itemDatabase != null ? itemDatabase.Find(stack.ItemId) : null;
                string name = def != null ? def.DisplayName : stack.ItemId;
                int spoiledCount = stack.SpoiledCount(now);
                bool allSpoiled = spoiledCount >= stack.Count;
                if (allSpoiled) name += " (상함)";
                else if (spoiledCount > 0) name += $" (상함 {spoiledCount})";
                if (hotbar != null && hotbar.SelectedIndex == i) name = "▶ " + name;

                slotContentLabels[i].text = $"{name}\nx{stack.Count}";
                slotContentLabels[i].color = allSpoiled ? Color.red : Color.white;
            }
        }
    }
}
