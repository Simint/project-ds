using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using Game.Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가방 화면 안의 단축칸 10칸 (docs/design/GAME_DESIGN.md 7장 단축칸: 소지품 안의 아이템 하나를 끌어다 등록하고,
    /// 아이템은 그리드에 그대로 있다). 칸 위에 아이템을 놓으면 그 칸에 등록하고, 오른쪽 클릭하면 등록을 푼다.
    /// 칸은 런타임에 만든다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class QuickSlotBarView : MonoBehaviour, IInventoryDropTarget, IPointerClickHandler
    {
        [SerializeField] private InventoryDragController drag;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private float slotSize = 72f;
        [SerializeField] private float spacing = 4f;
        [SerializeField] private Color slotColor = new Color(0.16f, 0.18f, 0.2f, 0.95f);
        [SerializeField] private Color previewOkColor = new Color(0.25f, 0.55f, 0.3f, 1f);
        [SerializeField] private Color previewBadColor = new Color(0.55f, 0.2f, 0.18f, 1f);

        private readonly List<Image> slots = new List<Image>();
        private readonly List<TextMeshProUGUI> nameLabels = new List<TextMeshProUGUI>();
        private readonly List<TextMeshProUGUI> countLabels = new List<TextMeshProUGUI>();
        private RectTransform rect;
        private PlayerLoadout loadout;
        private bool isRegistered;

        public RectTransform DropArea => rect;
        public bool IsDropAvailable => loadout != null && isActiveAndEnabled;

        private void Awake()
        {
            if (drag == null) Debug.LogError("[QuickSlotBarView] drag 참조가 비어 있습니다.", this);
            rect = (RectTransform)transform;
            rect.pivot = new Vector2(0f, 1f);
            for (int i = 0; i < PlayerLoadout.QuickSlotCount; i++)
            {
                Image slot = UiBuilder.CreateImage($"Slot{(i + 1) % 10}", transform, slotColor, raycastTarget: true);
                UiBuilder.PlaceTopLeft(slot.rectTransform, new Vector2(i * (slotSize + spacing), 0f), new Vector2(slotSize, slotSize));

                TextMeshProUGUI number = UiBuilder.CreateText("Number", slot.transform, 14f, TextAlignmentOptions.TopLeft);
                UiBuilder.Stretch(number.rectTransform, 3f);
                number.text = ((i + 1) % 10).ToString();
                number.color = new Color(1f, 0.85f, 0.3f);

                TextMeshProUGUI nameLabel = UiBuilder.CreateText("Name", slot.transform, 14f, TextAlignmentOptions.Center);
                UiBuilder.Stretch(nameLabel.rectTransform, 4f);
                TextMeshProUGUI countLabel = UiBuilder.CreateText("Count", slot.transform, 14f, TextAlignmentOptions.BottomRight);
                UiBuilder.Stretch(countLabel.rectTransform, 3f);

                slots.Add(slot);
                nameLabels.Add(nameLabel);
                countLabels.Add(countLabel);
            }
            rect.sizeDelta = new Vector2(PlayerLoadout.QuickSlotCount * (slotSize + spacing) - spacing, slotSize);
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
            if (slots.Count == 0) return;
            long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].color = slotColor;
                ItemStack stack = loadout != null ? loadout.GetQuickSlot(i) : null;
                if (stack == null)
                {
                    nameLabels[i].text = "";
                    countLabels[i].text = "";
                    continue;
                }
                ItemDefinition def = itemDatabase != null ? itemDatabase.Find(stack.ItemId) : null;
                nameLabels[i].text = ItemStackDisplay.Name(def, stack);
                nameLabels[i].color = ItemStackDisplay.IsAllSpoiled(stack, now) ? ItemStackDisplay.SpoiledText : Color.white;
                countLabels[i].text = stack.Count > 1 ? stack.Count.ToString() : "";
            }
        }

        public bool ShowDropPreview(InventoryDragController dragController, Vector2 screenPosition)
        {
            ClearDropPreview();
            int index = SlotAt(screenPosition);
            if (index < 0) return false;
            bool ok = CanAssign(dragController);
            slots[index].color = ok ? previewOkColor : previewBadColor;
            return ok;
        }

        public void ClearDropPreview()
        {
            for (int i = 0; i < slots.Count; i++) slots[i].color = slotColor;
        }

        public bool Drop(InventoryDragController dragController, Vector2 screenPosition)
        {
            ClearDropPreview();
            int index = SlotAt(screenPosition);
            if (index < 0 || !CanAssign(dragController)) return false;
            return loadout.AssignQuickSlot(index, dragController.Stack);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Right || loadout == null) return;
            int index = SlotAt(eventData.position);
            if (index >= 0) loadout.ClearQuickSlot(index);
        }

        /// <summary>소지품(주머니·가방) 안의 묶음만 등록할 수 있다 — 장착한 가방 장비나 보관함 안의 것은 안 된다.</summary>
        private bool CanAssign(InventoryDragController dragController) =>
            loadout != null && dragController != null && dragController.IsDragging
            && !dragController.IsFromEquippedBag && loadout.Owns(dragController.Stack);

        private int SlotAt(Vector2 screenPosition)
        {
            Camera cam = drag != null ? drag.UiCamera : null;
            for (int i = 0; i < slots.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].rectTransform, screenPosition, cam)) return i;
            return -1;
        }
    }
}
