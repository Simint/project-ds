using UnityEngine;

namespace Game.Items
{
    /// <summary>
    /// 먹거나 쓸 수 있는 아이템의 효과 (ARCHITECTURE.md 4.4, docs/design/GAME_DESIGN.md 5.5, 5.4).
    /// spoilMinutes가 0보다 크면 부패하는 아이템이고, spoiledItemId가 그 뒤 표시·사용에 쓰일 아이템이다
    /// (부패는 lazy — InventorySlot.SpoilAtMinute과 비교해서 그때그때 판단, 저장된 itemId는 바꾸지 않는다).
    /// curesStatusEffectId는 붕대·부목·약처럼 상태 이상을 치료하는 아이템에, appliesStatusEffectId는 틱당
    /// 회복처럼 상태 이상을 거는 아이템에 쓴다.
    /// </summary>
    [System.Serializable]
    public sealed class ConsumableData
    {
        [SerializeField] private StatRestoreAmount[] statRestores = System.Array.Empty<StatRestoreAmount>();
        [SerializeField] private int spoilMinutes = 0;
        [SerializeField] private string spoiledItemId = "";
        [SerializeField] [Range(0f, 1f)] private float sicknessChance = 0f;
        [SerializeField] private string curesStatusEffectId = "";
        [Tooltip("먹으면 거는 상태 이상 id. 그 상태 이상의 시간당 가산(AdditivePerHour)과 지속 시간으로 틱당 회복을 만든다.")]
        [SerializeField] private string appliesStatusEffectId = "";
        [SerializeField] private string leavesContainerItemId = "";

        public StatRestoreAmount[] StatRestores => statRestores;

        /// <summary>0이면 상하지 않는다.</summary>
        public int SpoilMinutes => spoilMinutes;
        public string SpoiledItemId => spoiledItemId;
        public float SicknessChance => sicknessChance;
        public string CuresStatusEffectId => curesStatusEffectId;

        /// <summary>틱당 회복처럼 시간을 두고 효과가 나는 아이템에 쓴다. 총 회복량 = 상태 이상의 시간당 가산 ×
        /// 지속 시간(시간). 다시 먹으면 효과가 겹치지 않고 남은 시간만 다시 채운다.</summary>
        public string AppliesStatusEffectId => appliesStatusEffectId;

        /// <summary>생수병처럼 다 쓰면 빈 병 등 그릇이 남는 아이템에 쓴다. 비어 있으면 아무것도 남기지
        /// 않는다 (docs/design/GAME_DESIGN.md 8 "물 담기").</summary>
        public string LeavesContainerItemId => leavesContainerItemId;
    }
}
