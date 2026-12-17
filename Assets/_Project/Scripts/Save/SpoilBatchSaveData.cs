using System;

namespace Game.Save
{
    /// <summary>묶음 안에서 같은 시각에 상하는 개수 하나 (docs/design/GAME_DESIGN.md 7장 음식 겹치기).
    /// spoilAtMinute 0 = 상하지 않음.</summary>
    [Serializable]
    public sealed class SpoilBatchSaveData
    {
        public int count;
        public long spoilAtMinute;
    }
}
