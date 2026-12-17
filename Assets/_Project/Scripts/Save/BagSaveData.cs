using System;
using System.Collections.Generic;

namespace Game.Save
{
    /// <summary>가방 장비 하나와 그 가방 그리드의 내용물. 중첩은 한 단계뿐이라(docs/design/GAME_DESIGN.md 7장
    /// 중첩 없음) 내용물 안에는 빈 가방만 있다.</summary>
    [Serializable]
    public sealed class BagSaveData
    {
        public ItemStackSaveData bag = new ItemStackSaveData();
        public List<GridItemSaveData> contents = new List<GridItemSaveData>();
    }
}
