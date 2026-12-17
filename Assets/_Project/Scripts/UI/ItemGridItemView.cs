using Game.Inventory;
using Game.Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 그리드 안 묶음 하나의 표시 (docs/design/GAME_DESIGN.md 7장 가방 화면): 차지한 칸 전체에 아이콘(없으면 이름),
    /// 개수, 신선도·내구도 막대. 왼쪽 버튼으로 끌고, 마우스를 올리면 정보 창, 오른쪽 클릭이면 메뉴를 연다.
    /// ItemGridView가 만들고 다시 쓴다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ItemGridItemView : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private static readonly Color BackgroundColor = new Color(0.22f, 0.25f, 0.28f, 0.95f);
        private static readonly Color QuickSlotMarkColor = new Color(1f, 0.85f, 0.3f);

        private ItemGridView owner;
        private Image background;
        private Image icon;
        private TextMeshProUGUI nameLabel;
        private TextMeshProUGUI countLabel;
        private TextMeshProUGUI quickSlotLabel;
        private Image barBack;
        private Image barFill;
        private CanvasGroup canvasGroup;
        private GridItem item;
        private ItemDefinition definition;

        public RectTransform Rect => (RectTransform)transform;

        public void Initialize(ItemGridView view)
        {
            owner = view;
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

            background = gameObject.AddComponent<Image>();
            background.color = BackgroundColor;
            background.raycastTarget = true;

            icon = UiBuilder.CreateImage("Icon", transform, Color.white);
            UiBuilder.Stretch(icon.rectTransform, 6f);
            icon.preserveAspect = true;

            nameLabel = UiBuilder.CreateText("Name", transform, 16f, TextAlignmentOptions.Center);
            UiBuilder.Stretch(nameLabel.rectTransform, 4f);

            countLabel = UiBuilder.CreateText("Count", transform, 16f, TextAlignmentOptions.BottomRight);
            UiBuilder.Stretch(countLabel.rectTransform, 4f);
            countLabel.rectTransform.offsetMin = new Vector2(4f, 8f);

            quickSlotLabel = UiBuilder.CreateText("QuickSlot", transform, 14f, TextAlignmentOptions.TopLeft);
            UiBuilder.Stretch(quickSlotLabel.rectTransform, 3f);
            quickSlotLabel.color = QuickSlotMarkColor;

            barBack = UiBuilder.CreateImage("Bar", transform, new Color(0f, 0f, 0f, 0.6f));
            barBack.rectTransform.anchorMin = new Vector2(0f, 0f);
            barBack.rectTransform.anchorMax = new Vector2(1f, 0f);
            barBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            barBack.rectTransform.offsetMin = new Vector2(3f, 3f);
            barBack.rectTransform.offsetMax = new Vector2(-3f, 8f);
            barFill = UiBuilder.CreateImage("Fill", barBack.transform, ItemStackDisplay.BarGood);
            barFill.rectTransform.anchorMin = Vector2.zero;
            barFill.rectTransform.anchorMax = Vector2.one;
            barFill.rectTransform.offsetMin = Vector2.zero;
            barFill.rectTransform.offsetMax = Vector2.zero;
        }

        public void Bind(GridItem gridItem, ItemDefinition def, long nowMinute, PlayerLoadout loadout)
        {
            item = gridItem;
            definition = def;
            ItemStack stack = gridItem.Stack;

            Sprite sprite = def != null ? def.Icon : null;
            icon.gameObject.SetActive(sprite != null);
            icon.sprite = sprite;
            // 돌려 놓은 아이템은 아이콘도 90도 돌린다 — 돌리기 전 크기(가로·세로를 바꾼 크기)로 가운데에 놓고 돌린다.
            RectTransform iconRect = icon.rectTransform;
            if (gridItem.IsRotated)
            {
                Vector2 size = Rect.sizeDelta;
                iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(size.y - 12f, size.x - 12f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            else
            {
                UiBuilder.Stretch(iconRect, 6f);
                iconRect.localRotation = Quaternion.identity;
            }

            nameLabel.gameObject.SetActive(sprite == null);
            nameLabel.text = ItemStackDisplay.Name(def, stack);
            nameLabel.color = ItemStackDisplay.IsAllSpoiled(stack, nowMinute) ? ItemStackDisplay.SpoiledText : Color.white;

            countLabel.text = stack.Count > 1 ? stack.Count.ToString() : "";

            int quickSlot = FindQuickSlot(loadout, stack);
            quickSlotLabel.text = quickSlot >= 0 ? ((quickSlot + 1) % 10).ToString() : "";

            bool hasBar = ItemStackDisplay.TryGetBar(stack, def, nowMinute, out float fraction, out Color color);
            barBack.gameObject.SetActive(hasBar);
            if (hasBar)
            {
                barFill.rectTransform.anchorMax = new Vector2(fraction, 1f);
                barFill.color = color;
            }

            canvasGroup.alpha = 1f;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || item == null || owner.DragController == null)
            {
                eventData.pointerDrag = null;
                return;
            }
            if (owner.Tooltip != null) owner.Tooltip.Hide();
            if (owner.ContextMenu != null) owner.ContextMenu.Hide();
            canvasGroup.alpha = 0.4f;
            owner.DragController.BeginDrag(item.Stack, owner.Container, item.IsRotated, owner.Loadout, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (owner.DragController != null) owner.DragController.Drag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            canvasGroup.alpha = 1f;
            if (owner.DragController != null) owner.DragController.EndDrag(eventData.position);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (item == null || owner.Tooltip == null) return;
            if (owner.DragController != null && owner.DragController.IsDragging) return;
            if (owner.ContextMenu != null && owner.ContextMenu.IsOpen) return;
            owner.Tooltip.Show(item.Stack, definition, Rect);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (owner.Tooltip != null) owner.Tooltip.Hide();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Right || item == null || owner.ContextMenu == null) return;
            if (owner.Tooltip != null) owner.Tooltip.Hide();
            owner.ContextMenu.ShowForGridItem(item.Stack, owner.Container, eventData.position);
        }

        private static int FindQuickSlot(PlayerLoadout loadout, ItemStack stack)
        {
            if (loadout == null) return -1;
            for (int i = 0; i < PlayerLoadout.QuickSlotCount; i++)
                if (loadout.GetQuickSlotUid(i) == stack.Uid) return i;
            return -1;
        }
    }
}
