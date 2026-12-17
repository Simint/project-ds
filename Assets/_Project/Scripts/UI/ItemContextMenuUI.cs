using System;
using System.Collections.Generic;
using Game.Inventory;
using Game.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가방 화면의 오른쪽 클릭 메뉴 (docs/design/GAME_DESIGN.md 7장: 쓰기·버리기·나누기). 그리드 아이템이면
    /// 쓰기(소비 아이템)·장착(가방)·나누기(반으로)·단축칸 해제·버리기, 장착한 가방 장비면 벗기·버리기를 보여 준다.
    /// 이 오브젝트는 화면을 덮는 틀이고, 메뉴가 열린 동안 메뉴 밖을 누르면 닫힌다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ItemContextMenuUI : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private ItemUseController itemUseController;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private float width = 180f;
        [SerializeField] private float buttonHeight = 36f;

        private readonly List<Button> buttons = new List<Button>();
        private readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
        private readonly List<Action> actions = new List<Action>();
        private RectTransform rect;
        private Image blocker;
        private Image panel;
        private int usedCount;

        public bool IsOpen => panel != null && panel.gameObject.activeSelf;

        private void Awake()
        {
            if (inventory == null) Debug.LogError("[ItemContextMenuUI] inventory 참조가 비어 있습니다.", this);
            if (itemUseController == null) Debug.LogError("[ItemContextMenuUI] itemUseController 참조가 비어 있습니다.", this);

            rect = (RectTransform)transform;
            blocker = UiBuilder.CreateImage("Blocker", transform, new Color(0f, 0f, 0f, 0f), raycastTarget: true);
            UiBuilder.Stretch(blocker.rectTransform);
            blocker.gameObject.AddComponent<Button>().onClick.AddListener(Hide);

            panel = UiBuilder.CreateImage("Menu", transform, new Color(0.1f, 0.11f, 0.13f, 0.97f), raycastTarget: true);
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            panel.rectTransform.pivot = new Vector2(0f, 1f);

            blocker.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        public void ShowForGridItem(ItemStack stack, GridContainer container, Vector2 screenPosition)
        {
            if (stack == null || container == null || inventory == null) return;
            PlayerLoadout loadout = inventory.Loadout;
            ItemDefinition def = itemDatabase != null ? itemDatabase.Find(stack.ItemId) : null;
            bool owned = loadout.Owns(stack);

            Begin();
            if (owned && def != null && def.IsConsumable && itemUseController != null)
                Add("쓰기", () => itemUseController.UseStack(stack));
            if (stack.IsBag && loadout.EquippedBag == null)
                Add("장착", () => loadout.TryEquipBag(stack, container));
            if (stack.Count > 1)
                Add("나누기", () => container.SplitToFreeSpot(stack, stack.Count / 2));
            int quickSlot = FindQuickSlot(loadout, stack);
            if (quickSlot >= 0)
                Add("단축칸 해제", () => loadout.ClearQuickSlot(quickSlot));
            Add("버리기", () =>
            {
                if (container.Remove(stack)) inventory.DropToGround(stack);
            });
            Open(screenPosition);
        }

        public void ShowForEquippedBag(Vector2 screenPosition)
        {
            if (inventory == null) return;
            PlayerLoadout loadout = inventory.Loadout;
            if (loadout.EquippedBag == null) return;

            Begin();
            Add("벗기", () =>
            {
                ItemStack bag = loadout.EquippedBag;
                if (bag == null) return;
                if (loadout.Pockets.TryFindFreeSpot(bag, out int x, out int y, out bool rotated)
                    && loadout.TryUnequipBagTo(loadout.Pockets, x, y, rotated)) return;
                inventory.DropToGround(loadout.UnequipBag()); // 물건이 들었거나 주머니에 자리가 없으면 발밑에
            });
            Add("버리기", () => inventory.DropToGround(loadout.UnequipBag()));
            Open(screenPosition);
        }

        public void Hide()
        {
            if (panel == null) return;
            panel.gameObject.SetActive(false);
            blocker.gameObject.SetActive(false);
        }

        private void Begin()
        {
            usedCount = 0;
            actions.Clear();
        }

        private void Add(string label, Action action)
        {
            if (usedCount >= buttons.Count) CreateButton();
            labels[usedCount].text = label;
            actions.Add(action);
            usedCount++;
        }

        private void Open(Vector2 screenPosition)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                bool active = i < usedCount;
                buttons[i].gameObject.SetActive(active);
                if (active) UiBuilder.PlaceTopLeft((RectTransform)buttons[i].transform, new Vector2(4f, 4f + i * buttonHeight), new Vector2(width - 8f, buttonHeight - 2f));
            }
            float height = usedCount * buttonHeight + 8f;
            panel.rectTransform.sizeDelta = new Vector2(width, height);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPosition, null, out Vector2 local);
            Rect bounds = rect.rect;
            local.x = Mathf.Min(local.x, bounds.xMax - width);
            local.y = Mathf.Max(local.y, bounds.yMin + height);
            panel.rectTransform.anchoredPosition = local;

            blocker.gameObject.SetActive(true);
            panel.gameObject.SetActive(true);
            blocker.transform.SetAsLastSibling();
            panel.transform.SetAsLastSibling();
        }

        private void CreateButton()
        {
            int index = buttons.Count;
            Image background = UiBuilder.CreateImage("Button", panel.transform, new Color(0.2f, 0.22f, 0.25f, 1f), raycastTarget: true);
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            TextMeshProUGUI label = UiBuilder.CreateText("Label", background.transform, 20f, TextAlignmentOptions.MidlineLeft);
            UiBuilder.Stretch(label.rectTransform, 8f);
            button.onClick.AddListener(() => HandleClicked(index));
            buttons.Add(button);
            labels.Add(label);
        }

        private void HandleClicked(int index)
        {
            Action action = index < actions.Count ? actions[index] : null;
            Hide();
            action?.Invoke();
        }

        private static int FindQuickSlot(PlayerLoadout loadout, ItemStack stack)
        {
            for (int i = 0; i < PlayerLoadout.QuickSlotCount; i++)
                if (loadout.GetQuickSlotUid(i) == stack.Uid) return i;
            return -1;
        }
    }
}
