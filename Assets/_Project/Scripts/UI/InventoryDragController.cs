using System.Collections.Generic;
using Game.Inventory;
using Game.Items;
using Game.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가방 화면의 끌어 놓기 한 번을 관리한다 (docs/design/GAME_DESIGN.md 7장 가방 화면). 끄는 동안 포인터를
    /// 따라가는 고스트를 그리고, R(RotateItem)로 90도 돌리고, 포인터 아래 놓을 곳(IInventoryDropTarget)에
    /// 초록·빨강 미리보기를 맡긴다. 놓을 곳이 아닌 데서 놓으면 아무것도 바뀌지 않는다(버리기는 오른쪽 클릭 메뉴).
    /// 그리드 칸 크기(cellSize)는 화면 전체가 이 값을 함께 쓴다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class InventoryDragController : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private ItemDatabase itemDatabase;
        [Tooltip("그리드 한 칸의 화면 크기 (1920×1080 기준 px)")]
        [SerializeField] private float cellSize = 64f;
        [SerializeField] private Color ghostColor = new Color(0.4f, 0.45f, 0.5f, 0.75f);

        private readonly List<IInventoryDropTarget> targets = new List<IInventoryDropTarget>();
        private RectTransform rect;
        private Canvas rootCanvas;
        private Image ghost;
        private TextMeshProUGUI ghostLabel;
        private IInventoryDropTarget hoveredTarget;
        private Vector2 lastScreenPosition;

        public float CellSize => cellSize;
        public bool IsDragging => Stack != null;

        /// <summary>끌고 있는 묶음. 끌지 않을 때는 null.</summary>
        public ItemStack Stack { get; private set; }

        /// <summary>묶음이 원래 있던 그리드. 장착한 가방 장비를 끌 때는 null.</summary>
        public GridContainer SourceGrid { get; private set; }

        /// <summary>장비 칸의 가방을 끌고 있는가.</summary>
        public bool IsFromEquippedBag { get; private set; }

        /// <summary>끌어 온 소지품(단축칸 등록·가방 장착에 쓴다).</summary>
        public PlayerLoadout Loadout { get; private set; }

        public bool IsRotated { get; private set; }

        public int FootprintWidth => Stack == null ? 0 : IsRotated ? Stack.Spec.Height : Stack.Spec.Width;
        public int FootprintHeight => Stack == null ? 0 : IsRotated ? Stack.Spec.Width : Stack.Spec.Height;

        /// <summary>캔버스가 Screen Space Overlay면 null.</summary>
        public Camera UiCamera => rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;

        private void Awake()
        {
            if (inputReader == null) Debug.LogError("[InventoryDragController] inputReader 참조가 비어 있습니다.", this);
            if (itemDatabase == null) Debug.LogError("[InventoryDragController] itemDatabase 참조가 비어 있습니다.", this);

            rect = (RectTransform)transform;
            Canvas canvas = GetComponentInParent<Canvas>();
            rootCanvas = canvas != null ? canvas.rootCanvas : null;

            ghost = UiBuilder.CreateImage("DragGhost", transform, ghostColor);
            ghostLabel = UiBuilder.CreateText("Label", ghost.transform, 18f, TextAlignmentOptions.Center);
            UiBuilder.Stretch(ghostLabel.rectTransform, 4f);
            ghost.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ghost.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (inputReader != null) inputReader.RotateItemPressed += Rotate;
        }

        private void OnDisable()
        {
            if (inputReader != null) inputReader.RotateItemPressed -= Rotate;
            Cancel();
        }

        public void Register(IInventoryDropTarget target)
        {
            if (target != null && !targets.Contains(target)) targets.Add(target);
        }

        public void Unregister(IInventoryDropTarget target)
        {
            if (hoveredTarget == target)
            {
                hoveredTarget.ClearDropPreview();
                hoveredTarget = null;
            }
            targets.Remove(target);
        }

        /// <summary>그리드의 묶음을 끌기 시작한다.</summary>
        public void BeginDrag(ItemStack stack, GridContainer sourceGrid, bool rotated, PlayerLoadout loadout, Vector2 screenPosition)
        {
            Begin(stack, sourceGrid, false, rotated, loadout, screenPosition);
        }

        /// <summary>장비 칸의 가방을 끌기 시작한다.</summary>
        public void BeginDragEquippedBag(PlayerLoadout loadout, Vector2 screenPosition)
        {
            if (loadout?.EquippedBag == null) return;
            Begin(loadout.EquippedBag, null, true, false, loadout, screenPosition);
        }

        public void Drag(Vector2 screenPosition)
        {
            if (!IsDragging) return;
            lastScreenPosition = screenPosition;
            MoveGhost(screenPosition);
            UpdateHover(screenPosition);
        }

        public void EndDrag(Vector2 screenPosition)
        {
            if (!IsDragging) return;
            IInventoryDropTarget target = FindTarget(screenPosition);
            if (target != null) target.Drop(this, screenPosition);
            Cancel();
        }

        /// <summary>끌기를 아무것도 바꾸지 않고 끝낸다(창 닫기, Esc).</summary>
        public void Cancel()
        {
            if (hoveredTarget != null) hoveredTarget.ClearDropPreview();
            hoveredTarget = null;
            Stack = null;
            SourceGrid = null;
            Loadout = null;
            IsFromEquippedBag = false;
            IsRotated = false;
            if (ghost != null) ghost.gameObject.SetActive(false);
        }

        private void Begin(ItemStack stack, GridContainer sourceGrid, bool fromEquippedBag, bool rotated, PlayerLoadout loadout, Vector2 screenPosition)
        {
            if (stack == null) return;
            Cancel();
            Stack = stack;
            SourceGrid = sourceGrid;
            IsFromEquippedBag = fromEquippedBag;
            IsRotated = rotated;
            Loadout = loadout;

            ItemDefinition def = itemDatabase != null ? itemDatabase.Find(stack.ItemId) : null;
            ghostLabel.text = ItemStackDisplay.Name(def, stack);
            ghost.transform.SetAsLastSibling();
            ghost.gameObject.SetActive(true);
            ResizeGhost();
            Drag(screenPosition);
        }

        private void Rotate()
        {
            if (!IsDragging || Stack.Spec.Width == Stack.Spec.Height) return;
            IsRotated = !IsRotated;
            ResizeGhost();
            if (hoveredTarget != null) hoveredTarget.ClearDropPreview();
            hoveredTarget = null;
            UpdateHover(lastScreenPosition);
        }

        private void ResizeGhost()
        {
            ghost.rectTransform.sizeDelta = new Vector2(FootprintWidth * cellSize, FootprintHeight * cellSize);
        }

        private void MoveGhost(Vector2 screenPosition)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPosition, UiCamera, out Vector2 local))
                ghost.rectTransform.localPosition = local;
        }

        private void UpdateHover(Vector2 screenPosition)
        {
            IInventoryDropTarget target = FindTarget(screenPosition);
            if (target != hoveredTarget && hoveredTarget != null) hoveredTarget.ClearDropPreview();
            hoveredTarget = target;
            if (target != null) target.ShowDropPreview(this, screenPosition);
        }

        private IInventoryDropTarget FindTarget(Vector2 screenPosition)
        {
            Camera cam = UiCamera;
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                IInventoryDropTarget target = targets[i];
                if (!target.IsDropAvailable || target.DropArea == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(target.DropArea, screenPosition, cam)) return target;
            }
            return null;
        }
    }
}
