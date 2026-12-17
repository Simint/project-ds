using Game.Items;

namespace Game.Inventory
{
    /// <summary>아이템 정의(ItemDefinition)에서 그리드 모델이 쓰는 ItemSpec을 만든다.</summary>
    public static class ItemSpecs
    {
        public static ItemSpec From(ItemDefinition definition)
        {
            if (definition == null) return new ItemSpec(1, 0f);
            bool isBag = definition.IsBag && definition.Bag != null;
            return new ItemSpec(
                definition.EffectiveMaxStackSize,
                definition.Weight,
                definition.GridWidth,
                definition.GridHeight,
                isBag ? definition.Bag.GridWidth : 0,
                isBag ? definition.Bag.GridHeight : 0,
                isBag ? definition.Bag.WeightLimitBonus : 0f);
        }
    }
}
