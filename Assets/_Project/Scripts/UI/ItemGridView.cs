using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using Game.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// GridContainer 하나(주머니·가방, 6단계부터 보관함·캐비닛도)를 칸과 아이템으로 그리고, 끌어 온 아이템을
    /// 받는다 (docs/design/GAME_DESIGN.md 7장 가방 화면). 칸·아이템 표시는 그리드 크기에 따라 런타임에 만들고
    /// 다시 쓴다(아이템 표시는 묶음 수만큼 재사용 목록으로 돌린다). 이 RectTransform의 왼쪽 위가 (0, 0) 칸이다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ItemGridView : MonoBehaviour, IInventoryDropTarget
    {
        [SerializeField] private InventoryDragController drag;
        [SerializeField] private ItemTooltipUI tooltip;
        [SerializeField] private ItemContextMenuUI contextMenu;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private Color cellColor = new Color(1f, 1f, 1f, 0.08f);
        [SerializeField] private Color previewOkColor = new Color(0.3f, 0.9f, 0.35f, 0.35f);
        [SerializeField] private Color previewBadColor = new Color(0.95f, 0.25f, 0.2f, 0.35f);

        private readonly List<Image> cells = new List<Image>();
        private readonly List<ItemGridItemView> itemViews = new List<ItemGridItemView>();
        private RectTransform rect;
        private RectTransform cellLayer;
        private RectTransform itemLayer;
        private Image preview;
        private bool isRegistered;

        public GridContainer Container { get; private set; }
        public PlayerLoadout Loadout { get; private set; }
        public InventoryDragController DragController => drag;
        public ItemTooltipUI Tooltip => tooltip;
        public ItemContextMenuUI ContextMenu => contextMenu;

        public RectTransform DropArea => rect;
        public bool IsDropAvailable => Container != null && isActiveAndEnabled;

        private void Awake()
        {
            if (drag == null) Debug.LogError("[ItemGridView] drag 참조가 비어 있습니다.", this);
            if (itemDatabase == null) Debug.LogError("[ItemGridView] itemDatabase 참조가 비어 있습니다.", this);

            rect = (RectTransform)transform;
            rect.pivot = new Vector2(0f, 1f);
            cellLayer = UiBuilder.CreateRect("Cells", transform);
            UiBuilder.Stretch(cellLayer);
            itemLayer = UiBuilder.CreateRect("Items", transform);
            UiBuilder.Stretch(itemLayer);
            preview = UiBuilder.CreateImage("DropPreview", transform, previewOkColor);
            preview.gameObject.SetActive(false);

            // 꺼져 있는 동안 Bind됐으면 켜질 때 그린다.
            if (Container != null)
            {
                BuildCells();
                Refresh();
            }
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

        private void OnDestroy()
        {
            if (Container != null) Container.Changed -= Refresh;
            Container = null;
        }

        /// <summary>보여 줄 그리드를 바꾼다. 같은 그리드면 아무것도 하지 않는다. null이면 비운다.</summary>
        public void Bind(GridContainer container, PlayerLoadout loadout)
        {
            Loadout = loadout;
            if (container == Container) return;
            if (Container != null) Container.Changed -= Refresh;
            Container = container;
            if (Container != null) Container.Changed += Refresh;
            BuildCells();
            Refresh();
        }

        public void Refresh()
        {
            if (rect == null) return;
            int count = Container != null ? Container.Items.Count : 0;
            long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;
            float cell = CellSize;

            for (int i = 0; i < count; i++)
            {
                if (i >= itemViews.Count) itemViews.Add(CreateItemView());
                GridItem item = Container.Items[i];
                ItemGridItemView view = itemViews[i];
                view.gameObject.SetActive(true);
                UiBuilder.PlaceTopLeft(view.Rect, new Vector2(item.X * cell, item.Y * cell), new Vector2(item.Width * cell, item.Height * cell));
                view.Bind(item, FindDefinition(item.Stack.ItemId), now, Loadout);
            }
            for (int i = count; i < itemViews.Count; i++)
                itemViews[i].gameObject.SetActive(false);
        }

        public ItemDefinition FindDefinition(string itemId) => itemDatabase != null ? itemDatabase.Find(itemId) : null;

        // ---------- 끌어 놓기 받기 ----------

        public bool ShowDropPreview(InventoryDragController dragController, Vector2 screenPosition)
        {
            if (!TryResolveDrop(dragController, screenPosition, out int x, out int y, out int w, out int h, out bool ok))
            {
                ClearDropPreview();
                return false;
            }
            float cell = CellSize;
            preview.gameObject.SetActive(true);
            preview.transform.SetAsLastSibling();
            preview.color = ok ? previewOkColor : previewBadColor;
            UiBuilder.PlaceTopLeft(preview.rectTransform, new Vector2(x * cell, y * cell), new Vector2(w * cell, h * cell));
            return ok;
        }

        public void ClearDropPreview()
        {
            if (preview != null) preview.gameObject.SetActive(false);
        }

        public bool Drop(InventoryDragController dragController, Vector2 screenPosition)
        {
            ClearDropPreview();
            if (!TryGetPointerCell(screenPosition, out float cx, out float cy)) return false;
            ItemStack stack = dragController.Stack;

            if (dragController.IsFromEquippedBag)
            {
                GetFootprintOrigin(dragController, cx, cy, out int bx, out int by);
                return dragController.Loadout != null && dragController.Loadout.TryUnequipBagTo(Container, bx, by, dragController.IsRotated);
            }

            GridItem occupant = Container.ItemAt((int)cx, (int)cy);
            if (occupant != null && occupant.Stack != stack && occupant.Stack.CanStackWith(stack))
                return InventoryTransfer.TryMove(dragController.SourceGrid, stack, Container, occupant.X, occupant.Y, occupant.IsRotated);

            GetFootprintOrigin(dragController, cx, cy, out int x, out int y);
            return InventoryTransfer.TryMove(dragController.SourceGrid, stack, Container, x, y, dragController.IsRotated);
        }

        /// <summary>포인터 위치에서 놓일 자리(겹치기면 대상 묶음 자리)와 들어가는지를 구한다.</summary>
        private bool TryResolveDrop(InventoryDragController dragController, Vector2 screenPosition,
            out int x, out int y, out int w, out int h, out bool ok)
        {
            x = y = w = h = 0;
            ok = false;
            if (Container == null || dragController == null || !dragController.IsDragging) return false;
            if (!TryGetPointerCell(screenPosition, out float cx, out float cy)) return false;
            ItemStack stack = dragController.Stack;

            if (!dragController.IsFromEquippedBag)
            {
                GridItem occupant = Container.ItemAt((int)cx, (int)cy);
                if (occupant != null && occupant.Stack != stack && occupant.Stack.CanStackWith(stack))
                {
                    x = occupant.X;
                    y = occupant.Y;
                    w = occupant.Width;
                    h = occupant.Height;
                    ok = occupant.Stack.RemainingCapacity > 0;
                    return true;
                }
            }

            GetFootprintOrigin(dragController, cx, cy, out x, out y);
            w = dragController.FootprintWidth;
            h = dragController.FootprintHeight;
            ok = Container.CanPlace(stack, x, y, dragController.IsRotated);
            return true;
        }

        /// <summary>포인터가 아이템 한가운데에 오도록 왼쪽 위 칸을 구하고, 그리드 안으로 당겨 넣는다.</summary>
        private void GetFootprintOrigin(InventoryDragController dragController, float cx, float cy, out int x, out int y)
        {
            int w = dragController.FootprintWidth;
            int h = dragController.FootprintHeight;
            x = Mathf.Clamp(Mathf.RoundToInt(cx - w * 0.5f), 0, Mathf.Max(0, Container.Width - w));
            y = Mathf.Clamp(Mathf.RoundToInt(cy - h * 0.5f), 0, Mathf.Max(0, Container.Height - h));
        }

        /// <summary>포인터의 칸 좌표(소수). 그리드 밖이면 false.</summary>
        private bool TryGetPointerCell(Vector2 screenPosition, out float cx, out float cy)
        {
            cx = cy = 0f;
            if (Container == null || drag == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPosition, drag.UiCamera, out Vector2 local)) return false;
            float cell = CellSize;
            cx = local.x / cell;
            cy = -local.y / cell;
            return cx >= 0f && cy >= 0f && cx < Container.Width && cy < Container.Height;
        }

        private float CellSize => drag != null ? drag.CellSize : 64f;

        private void BuildCells()
        {
            if (rect == null) return; // 아직 한 번도 켜지지 않았다 — Awake에서 다시 부른다
            int needed = Container != null ? Container.Width * Container.Height : 0;
            while (cells.Count < needed) cells.Add(UiBuilder.CreateImage("Cell", cellLayer, cellColor));
            float cell = CellSize;
            for (int i = 0; i < cells.Count; i++)
            {
                bool active = i < needed;
                cells[i].gameObject.SetActive(active);
                if (!active) continue;
                int cx = i % Container.Width;
                int cy = i / Container.Width;
                UiBuilder.PlaceTopLeft(cells[i].rectTransform, new Vector2(cx * cell + 1f, cy * cell + 1f), new Vector2(cell - 2f, cell - 2f));
            }
            rect.sizeDelta = Container != null ? new Vector2(Container.Width * cell, Container.Height * cell) : Vector2.zero;
        }

        private ItemGridItemView CreateItemView()
        {
            RectTransform viewRect = UiBuilder.CreateRect("Item", itemLayer);
            ItemGridItemView view = viewRect.gameObject.AddComponent<ItemGridItemView>();
            view.Initialize(this);
            return view;
        }
    }
}
