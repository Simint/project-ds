namespace Game.Inventory
{
    /// <summary>그리드 안에 놓인 묶음 하나와 그 위치(왼쪽 위 칸)·회전. GridContainer만 바꾼다.</summary>
    public sealed class GridItem
    {
        public ItemStack Stack { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool IsRotated { get; internal set; }

        /// <summary>회전을 반영한 가로 칸 수.</summary>
        public int Width => IsRotated ? Stack.Spec.Height : Stack.Spec.Width;
        /// <summary>회전을 반영한 세로 칸 수.</summary>
        public int Height => IsRotated ? Stack.Spec.Width : Stack.Spec.Height;

        internal GridItem(ItemStack stack, int x, int y, bool isRotated)
        {
            Stack = stack;
            X = x;
            Y = y;
            IsRotated = isRotated;
        }
    }
}
