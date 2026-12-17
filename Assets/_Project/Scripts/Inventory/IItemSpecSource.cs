namespace Game.Inventory
{
    /// <summary>아이템 id로 ItemSpec을 찾는다. 저장 불러오기가 정의 데이터(ItemDatabase)를 직접 몰라도 되게
    /// 하고, 테스트에서는 가짜로 바꿔 끼운다.</summary>
    public interface IItemSpecSource
    {
        bool TryGetSpec(string itemId, out ItemSpec spec);
    }
}
