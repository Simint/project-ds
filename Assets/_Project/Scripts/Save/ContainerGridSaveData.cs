using System;
using System.Collections.Generic;

namespace Game.Save
{
    /// <summary>보관함·캐비닛 그리드 하나의 내용물 (ARCHITECTURE.md 4.10, version 8~). 보관함에는 물건이 든 가방도
    /// 들어가므로(docs/design/GAME_DESIGN.md 8장) 그 가방들의 내용물을 bagContents에 따로 적는다 — JsonUtility가
    /// 재귀 구조를 다루지 못해서다. 가방 안의 가방은 빈 가방뿐이라 한 단계면 충분하다.</summary>
    [Serializable]
    public sealed class ContainerGridSaveData
    {
        public List<GridItemSaveData> items = new List<GridItemSaveData>();
        public List<BagContentsSaveData> bagContents = new List<BagContentsSaveData>();
    }
}
