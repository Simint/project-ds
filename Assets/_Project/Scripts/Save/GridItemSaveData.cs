using System;

namespace Game.Save
{
    /// <summary>그리드 안에 놓인 묶음 하나와 그 위치(왼쪽 위 칸)·회전.</summary>
    [Serializable]
    public sealed class GridItemSaveData
    {
        public ItemStackSaveData stack = new ItemStackSaveData();
        public int x;
        public int y;
        public bool rotated;
    }
}
