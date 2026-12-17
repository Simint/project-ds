using Game.Core;
using Game.Inventory;
using UnityEngine;

namespace Game.Items
{
    /// <summary>
    /// 가방이 꽉 차서 땅에 떨어진 아이템 (docs/design/GAME_DESIGN.md 7.1). 플레이어가 닿으면
    /// 트리거로 자동으로 흡수된다. 플레이 중 생성되는 오브젝트라 PersistentId를 쓰지 않는다
    /// (ARCHITECTURE.md 2.3) — 맵을 나가면 사라진다.
    /// 플레이어 발밑에 떨어뜨린 것(가방 화면의 '버리기', 꽉 차서 넘친 것)은 플레이어가 한 번 트리거를 벗어날
    /// 때까지 줍지 않는다 — 그러지 않으면 버리자마자 다시 주워지거나, 꽉 찬 채 서 있는 동안 계속 다시 떨어진다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Pickup : MonoBehaviour
    {
        // 가방이 꽉 찬 상태에서 주운 것(CollectStack의 leftover)이 다시 Pickup으로 떨어지면, 플레이어
        // 트리거와 여전히 겹쳐 있어 바로 또 주워져 또 떨어지는 무한 반복이 된다. 생성 직후 잠깐은
        // 줍지 못하게 미뤄서 그 자리에서 되튀는 걸 끊는다(기술적 쿨다운 값이라 코드 상수로 둔다).
        private const float PickupDelaySeconds = 0.35f;

        private readonly Collider2D[] overlapBuffer = new Collider2D[4];
        private ItemStack stack;
        private float pickupAllowedAtTime;
        private bool isWaitingForPlayerExit;

        /// <summary>떨어뜨린 묶음을 그대로 든다 — 신선도 묶음·내구도·가방 안의 물건까지 잃지 않고 주울 때 되돌린다.
        /// waitForPlayerExit이면 지금 겹친 플레이어가 트리거를 벗어날 때까지 줍지 않는다.</summary>
        public void Initialize(ItemStack droppedStack, bool waitForPlayerExit)
        {
            stack = droppedStack;
            pickupAllowedAtTime = Time.time + PickupDelaySeconds;
            isWaitingForPlayerExit = waitForPlayerExit && IsOverlappingPlayer();
        }

        // 겹친 순간(Enter)에 쿨다운에 걸리면, 그대로 안 움직이고 계속 겹쳐 있는 동안은 Enter가 다시
        // 안 불려서 영영 못 줍는다 — Stay로도 같이 받아서 쿨다운이 끝나는 대로 줍게 한다.
        private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
        private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

        private void OnTriggerExit2D(Collider2D other)
        {
            if (isWaitingForPlayerExit && other.gameObject.layer == GameLayers.Player && !IsOverlappingPlayer())
                isWaitingForPlayerExit = false;
        }

        /// <summary>생성 직후에는 물리 단계 전이라 트리거 이벤트가 없으므로 모양으로 직접 겹침을 본다.</summary>
        private bool IsOverlappingPlayer()
        {
            Collider2D own = GetComponent<Collider2D>();
            if (own == null) return false;
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = 1 << GameLayers.Player };
            return own.Overlap(filter, overlapBuffer) > 0;
        }

        private void TryCollect(Collider2D other)
        {
            if (stack == null || isWaitingForPlayerExit || Time.time < pickupAllowedAtTime) return;
            if (other.gameObject.layer != GameLayers.Player) return;
            PlayerInventory inventory = other.GetComponentInParent<PlayerInventory>();
            if (inventory == null) return;

            // 다 못 담으면 CollectStack이 남은 만큼을 새 Pickup으로 다시 떨어뜨린다.
            ItemStack collected = stack;
            stack = null;
            inventory.CollectStack(collected);
            Destroy(gameObject);
        }
    }
}
