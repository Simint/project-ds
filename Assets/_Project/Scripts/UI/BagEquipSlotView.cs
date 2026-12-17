using Game.Inventory;
using Game.Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가방 화면의 가방 장비 칸 (docs/design/GAME_DESIGN.md 7장 장비 칸). 빈 가방 장비를 끌어다 놓으면 장착하고,
    /// 장착한 가방을 그리드로 끌어내면 벗는다(물건이 든 가방은 주머니·가방 그리드에 못 들어간다 — 중첩 없음).
    /// 오른쪽 클릭 메뉴로 벗기·버리기. 머리·몸 칸은 그 장비가 생기는 단계에서 추가한다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class BagEquipSlotView : MonoBehaviour, IInventoryDropTarget,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private InventoryDragController drag;
        [SerializeField] private ItemTooltipUI tooltip;
        [SerializeField] private ItemContextMenuUI contextMenu;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private Color emptyColor = new Color(0.16f, 0.18f, 0.2f, 0.95f);
        [SerializeField] private Color filledColor = new Color(0.22f, 0.25f, 0.28f, 0.95f);
        [SerializeField] private Color previewOkColor = new Color(0.25f, 0.55f, 0.3f, 1f);
        [SerializeField] private Color previewBadColor = new Color(0.55f, 0.2f, 0.18f, 1f);

        private RectTransform rect;
        private Image background;
        private Image icon;
        private TextMeshProUGUI label;
        private PlayerLoadout loadout;
        private bool isRegistered;

        public RectTransform DropArea => rect;
        public bool IsDropAvailable => loadout != null && isActiveAndEnabled;

        private void Awake()
        {
            if (drag == null) Debug.LogError("[BagEquipSlotView] drag 참조가 비어 있습니다.", this);
            rect = (RectTransform)transform;
            background = GetComponent<Image>();
            if (background == null) background = gameObject.AddComponent<Image>();
            background.raycastTarget = true;
            icon = UiBuilder.CreateImage("Icon", transform, Color.white);
            UiBuilder.Stretch(icon.rectTransform, 8f);
            icon.preserveAspect = true;
            label = UiBuilder.CreateText("Label", transform, 18f, TextAlignmentOptions.Center);
            UiBuilder.Stretch(label.rectTransform, 6f);
        }

        private void OnEnable()
        {
            if (drag != null && !isRegistered)
            {
                drag.Register(this);
                isRegistered = true;
            }
        }

        private void OnDisable()
        {
            if (drag != null && isRegistered)
            {
                drag.Unregister(this);
                isRegistered = false;
            }
        }

        public void Bind(PlayerLoadout playerLoadout)
        {
            loadout = playerLoadout;
            Refresh();
        }

        public void Refresh()
        {
            if (background == null) return;
            ItemStack bag = loadout != null ? loadout.EquippedBag : null;
            background.color = bag != null ? filledColor : emptyColor;
            ItemDefinition def = bag != null && itemDatabase != null ? itemDatabase.Find(bag.ItemId) : null;
            Sprite sprite = def != null ? def.Icon : null;
            icon.gameObject.SetActive(sprite != null);
            icon.sprite = sprite;
            label.gameObject.SetActive(sprite == null);
            label.text = bag != null ? ItemStackDisplay.Name(def, bag) : "<color=#777777>비어 있음</color>";
        }

        // ---------- 받기: 빈 가방 장비를 끌어다 놓으면 장착 ----------

        public bool ShowDropPreview(InventoryDragController dragController, Vector2 screenPosition)
        {
            bool ok = CanEquip(dragController);
            background.color = ok ? previewOkColor : previewBadColor;
            return ok;
        }

        public void ClearDropPreview() => Refresh();

        public bool Drop(InventoryDragController dragController, Vector2 screenPosition)
        {
            if (!CanEquip(dragController)) { Refresh(); return false; }
            bool equipped = loadout.TryEquipBag(dragController.Stack, dragController.SourceGrid);
            Refresh();
            return equipped;
        }

        private bool CanEquip(InventoryDragController dragController) =>
            loadout != null && dragController != null && dragController.IsDragging && !dragController.IsFromEquippedBag
            && dragController.SourceGrid != null && dragController.Stack.IsBag && loadout.EquippedBag == null;

        // ---------- 끌어내기: 장착한 가방을 그리드로 ----------

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || loadout?.EquippedBag == null || drag == null)
            {
                eventData.pointerDrag = null;
                return;
            }
            if (tooltip != null) tooltip.Hide();
            drag.BeginDragEquippedBag(loadout, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (drag != null) drag.Drag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (drag != null) drag.EndDrag(eventData.position);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (tooltip == null || loadout?.EquippedBag == null) return;
            if (drag != null && drag.IsDragging) return;
            ItemDefinition def = itemDatabase != null ? itemDatabase.Find(loadout.EquippedBag.ItemId) : null;
            tooltip.Show(loadout.EquippedBag, def, rect);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (tooltip != null) tooltip.Hide();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Right || contextMenu == null || loadout?.EquippedBag == null) return;
            if (tooltip != null) tooltip.Hide();
            contextMenu.ShowForEquippedBag(eventData.position);
        }
    }
}
