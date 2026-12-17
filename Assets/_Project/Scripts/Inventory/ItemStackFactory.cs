using Game.Items;

namespace Game.Inventory
{
    /// <summary>갓 얻은 아이템 묶음을 만든다 — 부패 시각(지금 + 정의의 부패 시간)과 내구도(최대치)를 새로 정한다.
    /// 채집·줍기(PlayerInventory.Collect)와 캐비닛 루팅이 같은 규칙을 쓴다.</summary>
    public static class ItemStackFactory
    {
        public static ItemStack CreateFresh(ItemDefinition def, int count, long nowMinute)
        {
            if (def == null || count <= 0) return null;
            long spoilAt = def.IsConsumable && def.Consumable.SpoilMinutes > 0 ? nowMinute + def.Consumable.SpoilMinutes : 0;
            int durability = def.IsTool ? def.Tool.MaxDurability : -1;
            return new ItemStack(null, def.Id, ItemSpecs.From(def), count, spoilAt, durability);
        }
    }
}
