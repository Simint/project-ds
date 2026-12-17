using Game.Items;

namespace Game.Inventory
{
    /// <summary>ItemDatabase를 IItemSpecSource로 감싼다(보관함·캐비닛 내용물을 저장에서 되살릴 때).</summary>
    public sealed class ItemDatabaseSpecSource : IItemSpecSource
    {
        private readonly ItemDatabase database;

        public ItemDatabaseSpecSource(ItemDatabase database)
        {
            this.database = database;
        }

        public bool TryGetSpec(string itemId, out ItemSpec spec)
        {
            ItemDefinition def = database != null ? database.Find(itemId) : null;
            spec = def != null ? ItemSpecs.From(def) : default;
            return def != null;
        }
    }
}
