using Game.Core;
using Game.Crafting;
using UnityEngine;

namespace Game.Building
{
    /// <summary>
    /// 건설물 하나의 정의 (ARCHITECTURE.md 4.5, add-structure 스킬 1절). footprint의 기준은 왼쪽 아래
    /// 셀이다. station이 None이 아니면 이 구조물이 그 시설 역할을 한다(작업대·침대·화로·보관함 등).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Building/Structure Definition")]
    public sealed class StructureDefinition : ScriptableObject, IDefinition
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private GameObject prefab;
        [SerializeField] private Vector2Int footprint = Vector2Int.one;
        [SerializeField] private StructureKind kind = StructureKind.Prop;
        [SerializeField] private RecipeIngredient[] buildCost = System.Array.Empty<RecipeIngredient>();
        [SerializeField] private StationKind station = StationKind.None;
        [Tooltip("옛 슬롯 방식의 보관함 칸 수. 그리드 인벤토리 6단계에서 보관함이 그리드로 바뀌면 지운다.")]
        [SerializeField] private int storageSlotCount;
        [Tooltip("Station이 Storage일 때만 쓴다 — 보관함 그리드 크기(가로×세로 칸)")]
        [SerializeField] private Vector2Int storageGridSize = Vector2Int.zero;

        public string Id => id;
        public string DisplayName => displayName;
        public GameObject Prefab => prefab;
        public Vector2Int Footprint => footprint;
        public StructureKind Kind => kind;
        public RecipeIngredient[] BuildCost => buildCost;

        /// <summary>None이 아니면 이 구조물이 그 시설이다(RecipeDefinition.Station과 같은 값).</summary>
        public StationKind Station => station;

        /// <summary>Station이 Storage일 때만 쓴다 — 보관함 칸 수.</summary>
        public int StorageSlotCount => storageSlotCount;

        /// <summary>Station이 Storage일 때만 쓴다 — 보관함 그리드 크기 (docs/design/GAME_DESIGN.md 8장 보관함).</summary>
        public Vector2Int StorageGridSize => storageGridSize;
    }
}
