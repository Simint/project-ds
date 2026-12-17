using UnityEngine;

namespace Game.Items
{
    /// <summary>
    /// 가방 장비의 데이터 (docs/design/GAME_DESIGN.md 7장 그리드 인벤토리·장비 칸). 장착하면 이 크기의 가방
    /// 그리드가 생기고 무게 한도가 늘어난다. 가방은 겹치지 않는다(최대 1개). 실제 값은 Data/ 에셋에만 둔다.
    /// </summary>
    [System.Serializable]
    public sealed class BagData
    {
        [Tooltip("가방 그리드의 가로 칸 수")]
        [SerializeField] private int gridWidth;
        [Tooltip("가방 그리드의 세로 칸 수")]
        [SerializeField] private int gridHeight;
        [Tooltip("장착했을 때 늘어나는 무게 한도")]
        [SerializeField] private float weightLimitBonus;

        public int GridWidth => gridWidth;
        public int GridHeight => gridHeight;
        public float WeightLimitBonus => weightLimitBonus;
    }
}
