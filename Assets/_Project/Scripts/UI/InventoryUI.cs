using Game.Inventory;
using Game.Player;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 가방 화면 (Tab / 패드 Select, docs/design/GAME_DESIGN.md 7장 가방 화면). 주머니·가방 그리드, 가방 장비 칸,
    /// 단축칸 10칸, 무게를 함께 보여 준다. 끌어서 옮기고(R로 돌리기), 같은 종류 위에 놓으면 겹치고, 단축칸에 놓으면
    /// 등록한다. 오른쪽 클릭 메뉴로 쓰기·장착·나누기·버리기. 열려 있는 동안 플레이어 입력을 잠근다(단축칸 사용
    /// 키도 — 오른쪽 클릭이 메뉴와 겹치므로 아이템은 메뉴의 '쓰기'로 쓴다).
    /// 보관함·캐비닛을 열면(IContainerScreen, 7.1·8장) 컨테이너 그리드를 왼쪽에 함께 띄우고 끌어서 옮긴다.
    /// </summary>
    public sealed class InventoryUI : MonoBehaviour, IContainerScreen
    {
        private const float ContainerGap = 20f;

        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text weightText;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private ItemGridView pocketsView;
        [SerializeField] private ItemGridView bagView;
        [SerializeField] private GameObject bagEmptyLabel;
        [SerializeField] private BagEquipSlotView bagEquipSlot;
        [SerializeField] private QuickSlotBarView quickSlotBar;
        [SerializeField] private InventoryDragController dragController;
        [SerializeField] private ItemTooltipUI tooltip;
        [SerializeField] private ItemContextMenuUI contextMenu;
        [Tooltip("소지품 패널 — 컨테이너를 열면 오른쪽으로 비켜 선다")]
        [SerializeField] private RectTransform inventoryPanel;
        [SerializeField] private RectTransform containerPanel;
        [SerializeField] private TMP_Text containerTitle;
        [SerializeField] private ItemGridView containerView;

        private GridContainer openContainer;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private void Awake()
        {
            if (panelRoot == null) Debug.LogError("[InventoryUI] panelRoot 참조가 비어 있습니다.", this);
            if (weightText == null) Debug.LogError("[InventoryUI] weightText 참조가 비어 있습니다.", this);
            if (inventory == null) Debug.LogError("[InventoryUI] inventory 참조가 비어 있습니다.", this);
            if (inputReader == null) Debug.LogError("[InventoryUI] inputReader 참조가 비어 있습니다.", this);
            if (pocketsView == null) Debug.LogError("[InventoryUI] pocketsView 참조가 비어 있습니다.", this);
            if (bagView == null) Debug.LogError("[InventoryUI] bagView 참조가 비어 있습니다.", this);
            if (bagEquipSlot == null) Debug.LogError("[InventoryUI] bagEquipSlot 참조가 비어 있습니다.", this);
            if (quickSlotBar == null) Debug.LogError("[InventoryUI] quickSlotBar 참조가 비어 있습니다.", this);
            if (dragController == null) Debug.LogError("[InventoryUI] dragController 참조가 비어 있습니다.", this);

            if (containerPanel != null) containerPanel.gameObject.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.ToggleInventoryPressed += HandleTogglePressed;
                inputReader.UICancelPressed += HandleCancelPressed;
            }
            if (inventory != null) inventory.Loadout.Changed += HandleLoadoutChanged;
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.ToggleInventoryPressed -= HandleTogglePressed;
                inputReader.UICancelPressed -= HandleCancelPressed;
                inputReader.SetLocked(this, false); // 열려 있는 채로 비활성화돼도 잠금이 영원히 남지 않게 한다
            }
            if (inventory != null) inventory.Loadout.Changed -= HandleLoadoutChanged;
        }

        private void HandleLoadoutChanged()
        {
            if (IsOpen) RefreshLoadout();
        }

        private void HandleTogglePressed()
        {
            if (IsOpen) { Hide(); return; }
            // 다른 UI(상점·제작대·건설 모드 등)가 이미 잠궈 둔 동안엔 Tab으로 가방까지 겹쳐 열지 않는다.
            if (inputReader != null && inputReader.IsLockedByOthers(this)) return;
            Show();
        }

        /// <summary>Esc: 메뉴가 열려 있으면 메뉴만, 끄는 중이면 끌기만 취소하고, 아니면 창을 닫는다.</summary>
        private void HandleCancelPressed()
        {
            if (!IsOpen) return;
            if (contextMenu != null && contextMenu.IsOpen) { contextMenu.Hide(); return; }
            if (dragController != null && dragController.IsDragging) { dragController.Cancel(); RefreshLoadout(); return; }
            Hide();
        }

        public void Show()
        {
            if (panelRoot == null || inventory == null) return;
            panelRoot.SetActive(true); // 그리드 표시는 켜진 뒤 Awake에서 칸을 만든다 — 먼저 켜고 연결한다
            PlayerLoadout loadout = inventory.Loadout;
            if (pocketsView != null) pocketsView.Bind(loadout.Pockets, loadout);
            RefreshLoadout();
            if (inputReader != null) inputReader.SetLocked(this, true);
        }

        /// <summary>컨테이너 그리드를 소지품과 함께 연다(보관함·캐비닛의 E).</summary>
        public void OpenContainer(GridContainer container, string title)
        {
            if (container == null || inventory == null) return;
            if (inputReader != null && inputReader.IsLockedByOthers(this)) return;
            if (!IsOpen) Show();
            openContainer = container;
            if (containerTitle != null) containerTitle.text = title;
            LayoutPanels(true);
            if (containerView != null) containerView.Bind(container, inventory.Loadout);
        }

        public void CloseContainer(GridContainer container)
        {
            if (this == null || container == null || openContainer != container) return; // 종료 중 파괴됐을 수 있다
            Hide();
        }

        public void Hide()
        {
            if (containerView != null) containerView.Bind(null, null);
            openContainer = null;
            LayoutPanels(false);
            if (dragController != null) dragController.Cancel();
            if (tooltip != null) tooltip.Hide();
            if (contextMenu != null) contextMenu.Hide();
            if (pocketsView != null) pocketsView.Bind(null, null);
            if (bagView != null) bagView.Bind(null, null);
            if (panelRoot != null) panelRoot.SetActive(false);
            if (inputReader != null) inputReader.SetLocked(this, false);
        }

        /// <summary>컨테이너가 열려 있으면 컨테이너 패널(왼쪽)과 소지품 패널(오른쪽)을 나란히, 아니면 소지품만 가운데.</summary>
        private void LayoutPanels(bool withContainer)
        {
            if (containerPanel != null) containerPanel.gameObject.SetActive(withContainer);
            if (inventoryPanel == null) return;
            if (!withContainer || containerPanel == null)
            {
                inventoryPanel.anchoredPosition = Vector2.zero;
                return;
            }
            float inventoryWidth = inventoryPanel.sizeDelta.x;
            float containerWidth = containerPanel.sizeDelta.x;
            float total = inventoryWidth + ContainerGap + containerWidth;
            inventoryPanel.anchoredPosition = new Vector2(total * 0.5f - inventoryWidth * 0.5f, 0f);
            containerPanel.anchoredPosition = new Vector2(-total * 0.5f + containerWidth * 0.5f, 0f);
        }

        private void RefreshLoadout()
        {
            PlayerLoadout loadout = inventory.Loadout;
            if (bagView != null)
            {
                bool hasBag = loadout.BagGrid != null;
                if (hasBag) bagView.gameObject.SetActive(true); // 켠 다음 연결해야 칸이 바로 그려진다
                bagView.Bind(loadout.BagGrid, loadout);
                bagView.Refresh();
                if (!hasBag) bagView.gameObject.SetActive(false);
            }
            if (bagEmptyLabel != null) bagEmptyLabel.SetActive(loadout.BagGrid == null);
            // 단축칸 표시(칸 번호)는 그리드 내용이 안 바뀌어도 달라지므로 주머니도 다시 그린다.
            if (pocketsView != null) pocketsView.Refresh();
            if (containerView != null && openContainer != null) containerView.Refresh();
            if (bagEquipSlot != null) bagEquipSlot.Bind(loadout);
            if (quickSlotBar != null) quickSlotBar.Bind(loadout);
            if (weightText != null)
                weightText.text = $"무게 {inventory.TotalWeight:0.#} / {inventory.WeightLimit:0.#}";
        }
    }
}
