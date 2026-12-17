using UnityEngine;

namespace Game.Inventory
{
    /// <summary>플레이어 소지품의 주머니 크기·기본 무게 한도 (ARCHITECTURE.md 4.4, docs/design/GAME_DESIGN.md 7장).
    /// 밸런스 값이라 코드에 두지 않는다.</summary>
    [CreateAssetMenu(menuName = "Game/Inventory/Player Inventory Settings")]
    public sealed class PlayerInventorySettings : ScriptableObject
    {
        [Tooltip("옛 슬롯 방식의 칸 수. 그리드 인벤토리 3단계에서 PlayerInventory가 주머니로 바뀌면 지운다.")]
        [SerializeField] private int slotCount = 0;
        [Tooltip("주머니 그리드의 가로 칸 수 (장비와 상관없이 고정)")]
        [SerializeField] private int pocketWidth = 0;
        [Tooltip("주머니 그리드의 세로 칸 수")]
        [SerializeField] private int pocketHeight = 0;
        [Tooltip("가방 장비 없이의 무게 한도. 가방을 장착하면 가방의 보너스만큼 늘어난다.")]
        [SerializeField] private float weightLimit = 0f;

        public int SlotCount => slotCount;
        public int PocketWidth => pocketWidth;
        public int PocketHeight => pocketHeight;
        public float WeightLimit => weightLimit;
    }
}
