using System;
using System.Collections.Generic;

namespace Game.Save
{
    /// <summary>컨테이너 그리드에 놓인 가방 하나(bagUid)의 내용물.</summary>
    [Serializable]
    public sealed class BagContentsSaveData
    {
        public string bagUid = "";
        public List<GridItemSaveData> contents = new List<GridItemSaveData>();
    }
}
