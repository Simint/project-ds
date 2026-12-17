namespace Game.Inventory
{
    /// <summary>
    /// 그리드 인벤토리가 아이템 정의(ItemDefinition)를 몰라도 배치·겹치기·무게를 계산할 수 있게, 정의에서
    /// 필요한 값만 옮겨 담은 값 묶음 (docs/design/GAME_DESIGN.md 7장 그리드 인벤토리). 같은 itemId는 항상
    /// 같은 ItemSpec을 쓴다. 실제 값은 정의 에셋(Data/)에서 오고, 여기에는 안전한 하한만 둔다.
    /// </summary>
    public readonly struct ItemSpec
    {
        /// <summary>한 자리에 겹칠 수 있는 최대 개수. 가방은 항상 1이다.</summary>
        public int MaxStackSize { get; }
        public float UnitWeight { get; }
        /// <summary>회전하지 않았을 때 차지하는 가로 칸 수.</summary>
        public int Width { get; }
        /// <summary>회전하지 않았을 때 차지하는 세로 칸 수.</summary>
        public int Height { get; }
        /// <summary>가방 장비일 때 가방 그리드의 가로 칸 수. 0이면 가방이 아니다.</summary>
        public int BagWidth { get; }
        public int BagHeight { get; }
        /// <summary>가방 장비를 장착했을 때 늘어나는 무게 한도.</summary>
        public float BagWeightBonus { get; }

        public bool IsBag => BagWidth > 0 && BagHeight > 0;

        public ItemSpec(int maxStackSize, float unitWeight, int width = 1, int height = 1,
            int bagWidth = 0, int bagHeight = 0, float bagWeightBonus = 0f)
        {
            BagWidth = bagWidth > 0 ? bagWidth : 0;
            BagHeight = bagHeight > 0 ? bagHeight : 0;
            bool isBag = BagWidth > 0 && BagHeight > 0;
            if (!isBag)
            {
                BagWidth = 0;
                BagHeight = 0;
            }

            MaxStackSize = isBag ? 1 : (maxStackSize > 1 ? maxStackSize : 1);
            UnitWeight = unitWeight > 0f ? unitWeight : 0f;
            Width = width > 1 ? width : 1;
            Height = height > 1 ? height : 1;
            BagWeightBonus = isBag && bagWeightBonus > 0f ? bagWeightBonus : 0f;
        }
    }
}
