using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using Game.Player;
using Game.Save;
using UnityEngine;

namespace Game.Items
{
    /// <summary>
    /// 사망 주머니 (docs/design/GAME_DESIGN.md 5.8, ARCHITECTURE.md 4.8). MapLoader가 사망한 맵에
    /// 도착했을 때 DeathBagRegistry 내용을 기준으로 이 자리에 만든다. 열면(E) 전부 가방으로 돌아가고
    /// 기록이 지워진다 — Container와 달리 PersistentId를 쓰지 않는다(맵마다 하나뿐이고 레지스트리가
    /// 이미 "있는지"를 들고 있어서, 떠나면 사라지는 일반 Pickup과 같은 생성 방식이면 충분하다).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class DeathBagPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string interactPrompt = "소지품 주머니 줍기";

        public string InteractPrompt => interactPrompt;
        public HandRequirement RequiredHand => HandRequirement.Any;
        public float HoldSecondsRequired => 0f;

        public void Interact(GameObject interactor)
        {
            PlayerInventory inventory = interactor != null ? interactor.GetComponentInParent<PlayerInventory>() : null;
            if (inventory == null)
            {
                GameLog.Warning("DeathBagPickup", "interactor에 PlayerInventory가 없습니다.", this);
                return;
            }

            DeathBagRegistry registry = GameServices.DeathBagRegistry;
            if (registry == null) return;

            // 어려움 난이도에서는 장착했던 가방도 기록에 있다. 가방 칸이 비어 있으면 가방부터 장착해야 나머지
            // 물건이 그 가방 그리드로 들어간다(기록 순서는 물건 → 가방이다).
            var stacks = new List<ItemStack>();
            foreach (ItemStackSaveData saved in registry.Current.items)
            {
                ItemStack stack = InventorySaveMapper.FromData(saved, inventory);
                if (stack == null) continue;
                if (stack.IsBag && inventory.Loadout.EquippedBag == null && inventory.Loadout.TryEquipBag(stack)) continue;
                stacks.Add(stack);
            }
            foreach (ItemStack stack in stacks) inventory.CollectStack(stack);

            registry.Clear();
            Destroy(gameObject);
        }
    }
}
