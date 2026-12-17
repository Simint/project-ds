using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Items
{
    /// <summary>
    /// 캐비닛·묻힌 상자 하나가 주는 아이템 구성 (docs/design/GAME_DESIGN.md 4.3의 7단계 범위, 7.1 컨테이너 루팅). 보상 구성은 밸런스라
    /// 공개 씬·프리팹에 직접 적지 않고, 이 정의 에셋(비공개 Data/Loot/)을 참조만 한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Items/Loot Table Definition")]
    public sealed class LootTableDefinition : ScriptableObject, IDefinition
    {
        [SerializeField] private string id = "";
        [SerializeField] private ItemAmount[] items = System.Array.Empty<ItemAmount>();
        [Tooltip("캐비닛 같은 컨테이너로 열 때 그리드 크기(가로×세로 칸). 0이면 내용물이 들어갈 만큼 자동으로 정한다.")]
        [SerializeField] private Vector2Int containerGridSize = Vector2Int.zero;

        public string Id => id;
        public IReadOnlyList<ItemAmount> Items => items;

        /// <summary>컨테이너 그리드 크기 (docs/design/GAME_DESIGN.md 7.1 컨테이너 루팅). 0 이하면 자동.</summary>
        public Vector2Int ContainerGridSize => containerGridSize;
    }
}
