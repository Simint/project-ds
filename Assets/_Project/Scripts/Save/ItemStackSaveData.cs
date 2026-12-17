using System;
using System.Collections.Generic;

namespace Game.Save
{
    /// <summary>아이템 묶음 하나 (ARCHITECTURE.md 4.10). uid는 단축칸 등록이 가리키는 값이다. 가방의 내용물은
    /// 여기 두지 않는다 — JsonUtility가 재귀 구조를 다루지 못해서, 가방은 BagSaveData로 따로 감싼다.</summary>
    [Serializable]
    public sealed class ItemStackSaveData
    {
        public string uid = "";
        public string itemId = "";
        public int durability = -1;
        public List<SpoilBatchSaveData> batches = new List<SpoilBatchSaveData>();
    }
}
