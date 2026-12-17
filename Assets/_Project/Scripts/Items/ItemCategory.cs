namespace Game.Items
{
    /// <summary>아이템 분류 (docs/design/GAME_DESIGN.md 7). 코드 분기에는 쓰지 않고 UI 정렬·표시에만 쓴다.</summary>
    public enum ItemCategory
    {
        Material,
        Tool,
        MeleeWeapon,
        Firearm,
        Ammo,
        Food,
        Water,
        Medicine,
        Clothing,
        Light,
        Fuel,
        Key,
        LoreNote,
        Placeable,
        Seed,
        // 직렬화된 값이 밀리지 않도록 새 분류는 항상 맨 뒤에 붙인다.
        Bag
    }
}
