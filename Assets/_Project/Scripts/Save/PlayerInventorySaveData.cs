using System;
using System.Collections.Generic;

namespace Game.Save
{
    /// <summary>플레이어 소지품 (ARCHITECTURE.md 4.10, version 7~): 주머니 그리드, 장착한 가방 장비(내용물
    /// 포함), 단축칸 10개가 가리키는 묶음 uid(빈 칸은 빈 문자열).</summary>
    [Serializable]
    public sealed class PlayerInventorySaveData
    {
        public List<GridItemSaveData> pockets = new List<GridItemSaveData>();

        /// <summary>JsonUtility는 클래스 필드의 null을 보장하지 않으므로 가방 유무를 따로 적는다.</summary>
        public bool hasBag;
        public BagSaveData equippedBag = new BagSaveData();
        public List<string> quickSlots = new List<string>();
    }
}
