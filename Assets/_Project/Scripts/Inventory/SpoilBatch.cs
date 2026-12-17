namespace Game.Inventory
{
    /// <summary>
    /// 한 자리에 겹친 아이템 중 같은 시각에 상하는 묶음 (docs/design/GAME_DESIGN.md 7장 음식 겹치기).
    /// SpoilAtMinute이 0 이하면 상하지 않는다.
    /// </summary>
    public readonly struct SpoilBatch
    {
        public int Count { get; }
        public long SpoilAtMinute { get; }

        public SpoilBatch(int count, long spoilAtMinute)
        {
            Count = count;
            SpoilAtMinute = spoilAtMinute > 0 ? spoilAtMinute : 0;
        }

        public bool NeverSpoils => SpoilAtMinute <= 0;

        public bool IsSpoiled(long nowMinute) => !NeverSpoils && nowMinute >= SpoilAtMinute;

        /// <summary>정렬 기준: 먼저 상하는 것이 앞, 상하지 않는 것은 맨 뒤.</summary>
        public long SortKey => NeverSpoils ? long.MaxValue : SpoilAtMinute;
    }
}
