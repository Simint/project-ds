using System;
using System.Collections.Generic;

namespace Game.Inventory
{
    /// <summary>
    /// 가로×세로 칸으로 된 그리드 하나 (docs/design/GAME_DESIGN.md 7장 그리드 인벤토리). 주머니, 가방 장비의
    /// 가방 그리드, 보관함, 캐비닛이 모두 이 클래스를 쓴다. MonoBehaviour 없이 테스트할 수 있는 순수 C#이다.
    /// - 아이템은 크기(ItemSpec.Width×Height)만큼 칸을 차지하고 90도 돌려 놓을 수 있다.
    /// - 중첩 없음: 물건이 든 가방은 AcceptsFilledBags인 그리드(보관함)에만 들어간다. 가방은 자기 가방
    ///   그리드에 들어갈 수 없다.
    /// - 내용이 바뀌면 Changed를 발행한다. 묶음의 상태는 반드시 이 클래스의 메서드로 바꾼다.
    /// </summary>
    public sealed class GridContainer
    {
        private readonly GridItem[] cells;
        private readonly List<GridItem> items = new List<GridItem>();

        public int Width { get; }
        public int Height { get; }

        /// <summary>물건이 든 가방을 넣을 수 있는가(보관함만 true).</summary>
        public bool AcceptsFilledBags { get; }

        public IReadOnlyList<GridItem> Items => items;

        public event Action Changed;

        public GridContainer(int width, int height, bool acceptsFilledBags = false)
        {
            Width = width > 0 ? width : 0;
            Height = height > 0 ? height : 0;
            AcceptsFilledBags = acceptsFilledBags;
            cells = new GridItem[Width * Height];
        }

        public float TotalWeight
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < items.Count; i++) total += items[i].Stack.Weight;
                return total;
            }
        }

        /// <summary>(x, y) 칸을 차지한 묶음. 비었거나 범위 밖이면 null.</summary>
        public GridItem ItemAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return null;
            return cells[y * Width + x];
        }

        public GridItem Find(ItemStack stack)
        {
            if (stack == null) return null;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Stack == stack) return items[i];
            return null;
        }

        public bool Contains(ItemStack stack) => Find(stack) != null;

        public ItemStack FindByUid(string uid)
        {
            if (string.IsNullOrEmpty(uid)) return null;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Stack.Uid == uid) return items[i].Stack;
            return null;
        }

        /// <summary>크기와 상관없이 이 그리드에 들어갈 자격이 있는가(중첩 규칙).</summary>
        public bool CanAccept(ItemStack stack)
        {
            if (stack == null || stack.IsEmpty) return false;
            if (stack.Contents == this) return false;
            if (stack.HasContents && !AcceptsFilledBags) return false;
            return true;
        }

        /// <summary>(x, y)를 왼쪽 위로 해서 놓을 수 있는가. 이미 이 그리드에 있는 묶음이면 자기 자리는 빈 칸으로 본다.</summary>
        public bool CanPlace(ItemStack stack, int x, int y, bool rotated)
        {
            if (!CanAccept(stack)) return false;
            int w = rotated ? stack.Spec.Height : stack.Spec.Width;
            int h = rotated ? stack.Spec.Width : stack.Spec.Height;
            if (x < 0 || y < 0 || x + w > Width || y + h > Height) return false;

            for (int cy = y; cy < y + h; cy++)
            {
                for (int cx = x; cx < x + w; cx++)
                {
                    GridItem occupant = cells[cy * Width + cx];
                    if (occupant != null && occupant.Stack != stack) return false;
                }
            }
            return true;
        }

        /// <summary>(x, y)에 놓는다. 이미 이 그리드에 있으면 그 자리로 옮긴다(회전 포함). 다른 그리드에서 오는
        /// 묶음은 호출한 쪽이 먼저 원래 그리드에서 빼야 한다.</summary>
        public bool TryPlace(ItemStack stack, int x, int y, bool rotated)
        {
            if (!CanPlace(stack, x, y, rotated)) return false;

            GridItem existing = Find(stack);
            if (existing != null)
            {
                SetCells(existing, null);
                existing.X = x;
                existing.Y = y;
                existing.IsRotated = rotated;
                SetCells(existing, existing);
            }
            else
            {
                var placed = new GridItem(stack, x, y, rotated);
                items.Add(placed);
                SetCells(placed, placed);
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>들어갈 빈 자리를 찾는다. 위 줄 왼쪽부터 찾고, 돌리지 않은 채로 없을 때만 돌려서 찾는다.</summary>
        public bool TryFindFreeSpot(ItemStack stack, out int x, out int y, out bool rotated)
        {
            if (TryFindFreeSpot(stack, false, out x, out y))
            {
                rotated = false;
                return true;
            }
            rotated = true;
            if (stack != null && stack.Spec.Width != stack.Spec.Height && TryFindFreeSpot(stack, true, out x, out y))
                return true;
            rotated = false;
            return false;
        }

        /// <summary>빈 자리를 찾아 놓는다.</summary>
        public bool TryAutoPlace(ItemStack stack)
        {
            if (!TryFindFreeSpot(stack, out int x, out int y, out bool rotated)) return false;
            return TryPlace(stack, x, y, rotated);
        }

        public bool Remove(ItemStack stack)
        {
            GridItem existing = Find(stack);
            if (existing == null) return false;
            RemoveItem(existing);
            Changed?.Invoke();
            return true;
        }

        /// <summary>incoming을 이 그리드에 이미 있는 같은 종류 묶음들에 최대한 겹친다(incoming의 개수가 준다).
        /// 옮긴 개수를 돌려준다.</summary>
        public int MergeIntoExisting(ItemStack incoming)
        {
            if (incoming == null || incoming.IsEmpty) return 0;
            int moved = 0;
            for (int i = 0; i < items.Count && !incoming.IsEmpty; i++)
            {
                ItemStack target = items[i].Stack;
                if (!target.CanStackWith(incoming)) continue;
                moved += target.AbsorbFrom(incoming, incoming.Count);
            }
            if (moved > 0) Changed?.Invoke();
            return moved;
        }

        /// <summary>source 묶음에서 amount개를 이 그리드의 target 묶음으로 겹친다(끌어서 같은 종류 위에 놓기).
        /// source가 비면 source가 있던 그리드에서 빼는 것은 호출한 쪽의 몫이다. 옮긴 개수를 돌려준다.</summary>
        public int MergeInto(ItemStack target, ItemStack source, int amount)
        {
            if (!Contains(target) || source == null) return 0;
            int moved = target.AbsorbFrom(source, amount);
            if (moved > 0) Changed?.Invoke();
            return moved;
        }

        /// <summary>이 그리드에 있는 묶음을 amount개만큼 떼어 (x, y)에 새 묶음으로 놓는다. 실패하면 null이고
        /// 아무것도 바뀌지 않는다.</summary>
        public ItemStack SplitTo(ItemStack stack, int amount, int x, int y, bool rotated)
        {
            if (!Contains(stack) || amount <= 0 || amount >= stack.Count) return null;
            if (!CanPlaceFootprint(stack.Spec, x, y, rotated)) return null;

            ItemStack piece = stack.Split(amount);
            if (piece == null) return null;
            var placed = new GridItem(piece, x, y, rotated);
            items.Add(placed);
            SetCells(placed, placed);
            Changed?.Invoke();
            return piece;
        }

        /// <summary>이 그리드에 있는 묶음을 amount개만큼 떼어 이 그리드의 빈 자리(원래 묶음이 차지한 칸은 빈 칸으로
        /// 보지 않는다)에 새 묶음으로 놓는다 — 가방 화면의 '나누기'. 위 줄 왼쪽부터, 돌리지 않은 자리를 먼저 찾는다.
        /// 자리가 없으면 null이고 아무것도 바뀌지 않는다.</summary>
        public ItemStack SplitToFreeSpot(ItemStack stack, int amount)
        {
            if (!Contains(stack) || amount <= 0 || amount >= stack.Count) return null;
            bool canRotate = stack.Spec.Width != stack.Spec.Height;
            for (int pass = 0; pass < (canRotate ? 2 : 1); pass++)
            {
                bool rotated = pass == 1;
                for (int cy = 0; cy < Height; cy++)
                    for (int cx = 0; cx < Width; cx++)
                        if (CanPlaceFootprint(stack.Spec, cx, cy, rotated))
                            return SplitTo(stack, amount, cx, cy, rotated);
            }
            return null;
        }

        /// <summary>그리드 안 묶음 하나를 쓴다(소비 아이템). 비면 그리드에서 뺀다.</summary>
        public bool TryConsumeOne(ItemStack stack, long nowMinute, out bool wasSpoiled)
        {
            wasSpoiled = false;
            GridItem existing = Find(stack);
            if (existing == null || stack.IsEmpty) return false;
            wasSpoiled = stack.ConsumeOne(nowMinute);
            if (stack.IsEmpty) RemoveItem(existing);
            Changed?.Invoke();
            return true;
        }

        /// <summary>그리드 안 묶음 하나에서 amount개를 치운다. 실제로 치운 개수를 돌려준다.</summary>
        public int RemoveFromStack(ItemStack stack, int amount)
        {
            GridItem existing = Find(stack);
            if (existing == null || amount <= 0) return 0;
            int removed = stack.Remove(amount);
            if (stack.IsEmpty) RemoveItem(existing);
            if (removed > 0) Changed?.Invoke();
            return removed;
        }

        public bool SetDurability(ItemStack stack, int value)
        {
            if (!Contains(stack) || stack.Durability < 0) return false;
            stack.SetDurability(value < 0 ? 0 : value);
            Changed?.Invoke();
            return true;
        }

        /// <summary>그리드 안(가방 안의 물건 포함)의 이 종류 개수.</summary>
        public int CountOf(string itemId)
        {
            int total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                ItemStack stack = items[i].Stack;
                if (stack.ItemId == itemId) total += stack.Count;
                if (stack.Contents != null) total += stack.Contents.CountOf(itemId);
            }
            return total;
        }

        /// <summary>이 종류를 count개 치운다(놓인 순서대로, 그다음 가방 안의 물건). 실제로 치운 개수를 돌려준다.</summary>
        public int RemoveItems(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return 0;
            int remaining = count;

            for (int i = 0; i < items.Count && remaining > 0;)
            {
                GridItem item = items[i];
                if (item.Stack.ItemId != itemId)
                {
                    i++;
                    continue;
                }
                remaining -= item.Stack.Remove(remaining);
                if (item.Stack.IsEmpty) RemoveItem(item);
                else i++;
            }

            for (int i = 0; i < items.Count && remaining > 0; i++)
            {
                GridContainer contents = items[i].Stack.Contents;
                if (contents != null) remaining -= contents.RemoveItems(itemId, remaining);
            }

            int removed = count - remaining;
            if (removed > 0) Changed?.Invoke();
            return removed;
        }

        /// <summary>그리드 밖(다른 그리드로의 나누기·겹치기)에서 이 그리드의 묶음 개수가 바뀌었을 때 알린다.</summary>
        internal void NotifyChanged() => Changed?.Invoke();

        public void Clear()
        {
            items.Clear();
            Array.Clear(cells, 0, cells.Length);
            Changed?.Invoke();
        }

        private bool TryFindFreeSpot(ItemStack stack, bool rotated, out int x, out int y)
        {
            x = 0;
            y = 0;
            if (!CanAccept(stack)) return false;
            for (int cy = 0; cy < Height; cy++)
            {
                for (int cx = 0; cx < Width; cx++)
                {
                    if (!CanPlace(stack, cx, cy, rotated)) continue;
                    x = cx;
                    y = cy;
                    return true;
                }
            }
            return false;
        }

        private bool CanPlaceFootprint(ItemSpec spec, int x, int y, bool rotated)
        {
            int w = rotated ? spec.Height : spec.Width;
            int h = rotated ? spec.Width : spec.Height;
            if (x < 0 || y < 0 || x + w > Width || y + h > Height) return false;
            for (int cy = y; cy < y + h; cy++)
                for (int cx = x; cx < x + w; cx++)
                    if (cells[cy * Width + cx] != null) return false;
            return true;
        }

        private void RemoveItem(GridItem item)
        {
            SetCells(item, null);
            items.Remove(item);
        }

        private void SetCells(GridItem item, GridItem value)
        {
            for (int cy = item.Y; cy < item.Y + item.Height; cy++)
                for (int cx = item.X; cx < item.X + item.Width; cx++)
                    cells[cy * Width + cx] = value;
        }
    }
}
