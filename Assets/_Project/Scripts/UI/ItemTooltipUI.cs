using System.Text;
using Game.Core;
using Game.Inventory;
using Game.Items;
using Game.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가방 화면에서 아이템 위에 마우스를 올리면 뜨는 정보 창 (docs/design/GAME_DESIGN.md 7장: 이름·설명·무게·효과).
    /// 이 오브젝트는 화면을 덮는 투명한 틀이고, 창은 그 안에 런타임에 만든다(창이 꺼져 있어도 이 컴포넌트는 켜져 있다).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ItemTooltipUI : MonoBehaviour
    {
        [Tooltip("효과 줄에 스탯 이름을 보여 주는 데 쓴다")]
        [SerializeField] private SurvivalStatDefinition[] statDefinitions;
        [SerializeField] private float width = 320f;
        [SerializeField] private Color backgroundColor = new Color(0.08f, 0.09f, 0.1f, 0.95f);

        private const float Padding = 12f;

        private readonly StringBuilder builder = new StringBuilder();
        private RectTransform rect;
        private Image panel;
        private TextMeshProUGUI text;
        private readonly Vector3[] corners = new Vector3[4];

        private void Awake()
        {
            rect = (RectTransform)transform;
            panel = UiBuilder.CreateImage("Tooltip", transform, backgroundColor);
            panel.rectTransform.pivot = new Vector2(0f, 1f);
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            text = UiBuilder.CreateText("Text", panel.transform, 18f, TextAlignmentOptions.TopLeft);
            UiBuilder.Stretch(text.rectTransform, Padding);
            text.richText = true;
            panel.gameObject.SetActive(false);
        }

        public void Show(ItemStack stack, ItemDefinition def, RectTransform anchor)
        {
            if (stack == null || panel == null) return;
            text.text = BuildText(stack, def);
            float height = text.GetPreferredValues(text.text, width - Padding * 2f, 0f).y + Padding * 2f;
            panel.rectTransform.sizeDelta = new Vector2(width, height);
            panel.gameObject.SetActive(true);
            panel.transform.SetAsLastSibling();
            PlaceNextTo(anchor, height);
        }

        public void Hide()
        {
            if (panel != null) panel.gameObject.SetActive(false);
        }

        private void PlaceNextTo(RectTransform anchor, float height)
        {
            if (anchor == null) return;
            anchor.GetWorldCorners(corners); // 0 왼쪽 아래, 1 왼쪽 위, 2 오른쪽 위, 3 오른쪽 아래
            Vector2 topRight = rect.InverseTransformPoint(corners[2]);
            Vector2 topLeft = rect.InverseTransformPoint(corners[1]);
            Rect bounds = rect.rect;

            Vector2 position = topRight + new Vector2(8f, 0f);
            if (position.x + width > bounds.xMax) position.x = topLeft.x - 8f - width; // 오른쪽에 자리가 없으면 왼쪽에
            position.y = Mathf.Clamp(position.y, bounds.yMin + height, bounds.yMax);
            panel.rectTransform.anchoredPosition = position;
        }

        private string BuildText(ItemStack stack, ItemDefinition def)
        {
            long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;
            builder.Clear();
            builder.Append("<b>").Append(ItemStackDisplay.Name(def, stack)).Append("</b>\n");
            if (def != null && !string.IsNullOrEmpty(def.Description))
                builder.Append("<color=#BBBBBB>").Append(def.Description).Append("</color>\n");

            builder.Append("무게 ").Append(stack.Spec.UnitWeight.ToString("0.##"));
            if (stack.Count > 1 || stack.HasContents) builder.Append(" (합계 ").Append(stack.Weight.ToString("0.##")).Append(')');
            builder.Append(" · 크기 ").Append(stack.Spec.Width).Append('×').Append(stack.Spec.Height).Append('\n');

            if (stack.Spec.MaxStackSize > 1)
                builder.Append("개수 ").Append(stack.Count).Append(" / ").Append(stack.Spec.MaxStackSize).Append('\n');

            if (def != null && def.IsTool && stack.Durability >= 0)
                builder.Append("내구도 ").Append(stack.Durability).Append(" / ").Append(def.Tool.MaxDurability)
                    .Append(stack.Durability == 0 ? " <color=#FF7766>(못 씀)</color>" : "").Append('\n');

            if (def != null && def.IsConsumable)
            {
                AppendFreshness(stack, def, now);
                AppendEffects(def);
            }

            if (stack.IsBag)
            {
                builder.Append("가방 ").Append(stack.Spec.BagWidth).Append('×').Append(stack.Spec.BagHeight)
                    .Append(" · 무게 한도 +").Append(stack.Spec.BagWeightBonus.ToString("0.##")).Append('\n');
                if (stack.HasContents) builder.Append("안에 든 묶음 ").Append(stack.Contents.Items.Count).Append("개\n");
            }

            if (builder.Length > 0 && builder[builder.Length - 1] == '\n') builder.Length--;
            return builder.ToString();
        }

        private void AppendFreshness(ItemStack stack, ItemDefinition def, long now)
        {
            if (def.Consumable.SpoilMinutes <= 0) return;
            int spoiled = stack.SpoiledCount(now);
            int fresh = stack.Count - spoiled;
            if (spoiled > 0) builder.Append("<color=#FF7766>상함 ").Append(spoiled).Append("</color>  ");
            if (fresh > 0)
            {
                long left = stack.NextSpoilAtMinute(now) - now;
                builder.Append("신선 ").Append(fresh);
                if (left > 0) builder.Append(" (상하기까지 ").Append(left / 60).Append("시간 ").Append(left % 60).Append("분)");
            }
            builder.Append('\n');
        }

        private void AppendEffects(ItemDefinition def)
        {
            StatRestoreAmount[] restores = def.Consumable.StatRestores;
            if (restores == null) return;
            for (int i = 0; i < restores.Length; i++)
            {
                if (Mathf.Approximately(restores[i].Amount, 0f)) continue;
                builder.Append(StatName(restores[i].StatId)).Append(' ')
                    .Append(restores[i].Amount > 0f ? "+" : "").Append(restores[i].Amount.ToString("0.#")).Append('\n');
            }
        }

        private string StatName(string statId)
        {
            if (statDefinitions != null)
                for (int i = 0; i < statDefinitions.Length; i++)
                    if (statDefinitions[i] != null && statDefinitions[i].Id == statId) return statDefinitions[i].DisplayName;
            return statId;
        }
    }
}
