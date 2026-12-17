using Game.Inventory;
using Game.Items;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 가방 화면에서 묶음 하나를 어떻게 보여 줄지(이름, 막대, 색)를 정하는 순수 함수 (docs/design/GAME_DESIGN.md
    /// 7장 가방 화면: 부패하는 것은 신선도 막대, 도구는 내구도 막대). 색은 표시용 기술 값이다.
    /// </summary>
    public static class ItemStackDisplay
    {
        public static readonly Color BarGood = new Color(0.35f, 0.8f, 0.35f);
        public static readonly Color BarLow = new Color(0.9f, 0.3f, 0.25f);
        public static readonly Color SpoiledText = new Color(1f, 0.45f, 0.4f);

        public static string Name(ItemDefinition def, ItemStack stack) =>
            def != null && !string.IsNullOrEmpty(def.DisplayName) ? def.DisplayName : stack.ItemId;

        /// <summary>신선도·내구도 막대. 막대가 없는 아이템이면 false.</summary>
        public static bool TryGetBar(ItemStack stack, ItemDefinition def, long nowMinute, out float fraction, out Color color)
        {
            fraction = 0f;
            color = BarGood;
            if (stack == null || def == null) return false;

            if (def.IsTool && def.Tool.MaxDurability > 0 && stack.Durability >= 0)
            {
                fraction = Mathf.Clamp01((float)stack.Durability / def.Tool.MaxDurability);
                color = Color.Lerp(BarLow, BarGood, fraction);
                return true;
            }

            if (def.IsConsumable && def.Consumable.SpoilMinutes > 0)
            {
                long next = stack.NextSpoilAtMinute(nowMinute);
                fraction = next > 0 ? Mathf.Clamp01((float)(next - nowMinute) / def.Consumable.SpoilMinutes) : 0f;
                color = Color.Lerp(BarLow, BarGood, fraction);
                return true;
            }
            return false;
        }

        /// <summary>모두 상했는가(이름을 빨갛게 그린다).</summary>
        public static bool IsAllSpoiled(ItemStack stack, long nowMinute) =>
            stack != null && stack.Count > 0 && stack.FreshCount(nowMinute) == 0;
    }
}
