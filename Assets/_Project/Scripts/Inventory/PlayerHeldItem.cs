using Game.Items;
using Game.Player;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 지금 고른 단축칸에 등록된 아이템이 뭔지 알려준다 (ARCHITECTURE.md 4.2/4.4, docs/design/GAME_DESIGN.md
    /// 7장 단축칸). 도구 조건 판정(Harvestable의 IToolGated)과 물 담기(WaterSource) 등 여러 곳에서 "지금 손에
    /// 든 게 뭔지" 물을 때 같은 창구를 쓰게 한다. 단축칸은 소지품 안의 묶음 하나를 가리키므로, 고른 칸이
    /// 비었거나 등록이 풀렸으면 아무것도 들지 않은 것이다.
    /// </summary>
    public sealed class PlayerHeldItem : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private HotbarSelector hotbar;
        [SerializeField] private ItemDatabase itemDatabase;

        private void Awake()
        {
            if (inventory == null) Debug.LogError("[PlayerHeldItem] inventory 참조가 비어 있습니다.", this);
            if (hotbar == null) Debug.LogError("[PlayerHeldItem] hotbar 참조가 비어 있습니다.", this);
            if (itemDatabase == null) Debug.LogError("[PlayerHeldItem] itemDatabase 참조가 비어 있습니다.", this);
        }

        public PlayerInventory Inventory => inventory;

        /// <summary>지금 고른 단축칸 번호(0~9). 단축칸 선택이 바뀌었는지 볼 때 쓴다.</summary>
        public int SelectedSlotIndex => hotbar != null ? hotbar.SelectedIndex : -1;

        /// <summary>고른 단축칸에 등록된 묶음. 없으면 null.</summary>
        public ItemStack SelectedSlot
        {
            get
            {
                if (inventory == null || hotbar == null) return null;
                return inventory.Loadout.GetQuickSlot(hotbar.SelectedIndex);
            }
        }

        public ItemDefinition SelectedDefinition
        {
            get
            {
                ItemStack stack = SelectedSlot;
                if (stack == null || stack.IsEmpty || itemDatabase == null) return null;
                return itemDatabase.Find(stack.ItemId);
            }
        }

        /// <summary>손에 든 묶음에서 amount개를 치운다(빈 병 쓰기 등). 실제로 치운 개수를 돌려준다.</summary>
        public int RemoveSelected(int amount)
        {
            ItemStack stack = SelectedSlot;
            return stack != null && inventory != null ? inventory.RemoveFromStack(stack, amount) : 0;
        }

        /// <summary>손에 든 도구의 내구도를 cost만큼 깎는다. 도구가 아니면 아무 일도 안 한다.</summary>
        public void DamageSelectedTool(int cost)
        {
            ItemStack stack = SelectedSlot;
            if (stack != null && inventory != null) inventory.DamageTool(stack, cost);
        }
    }
}
