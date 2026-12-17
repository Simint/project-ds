namespace Game.Inventory
{
    /// <summary>
    /// 그리드 사이에서 끌어 놓기 한 번을 처리하는 규칙 (docs/design/GAME_DESIGN.md 7장 가방 화면). 같은 종류
    /// 위에 놓으면 겹치고, 빈 자리면 그 자리로 옮긴다. 자리를 바꾸는(스왑) 동작은 없다.
    /// </summary>
    public static class InventoryTransfer
    {
        /// <summary>
        /// from 그리드의 stack을 to 그리드의 (x, y)로 옮긴다. (x, y)에 같은 종류가 있으면 들어가는 만큼 겹치고,
        /// 다 겹쳐지면 from에서 뺀다. 무엇이든 움직였으면 true.
        /// </summary>
        public static bool TryMove(GridContainer from, ItemStack stack, GridContainer to, int x, int y, bool rotated)
        {
            if (from == null || to == null || stack == null || !from.Contains(stack)) return false;

            GridItem occupant = to.ItemAt(x, y);
            if (occupant != null && occupant.Stack != stack && occupant.Stack.CanStackWith(stack))
            {
                int moved = to.MergeInto(occupant.Stack, stack, stack.Count);
                if (moved <= 0) return false;
                if (stack.IsEmpty) from.Remove(stack);
                else if (from != to) from.NotifyChanged();
                return true;
            }

            if (!to.CanPlace(stack, x, y, rotated)) return false;
            if (from == to) return to.TryPlace(stack, x, y, rotated);

            // 새 자리에 먼저 놓고 원래 자리에서 뺀다 — 중간에 소지품 어디에도 없는 순간이 생기면 단축칸 등록이 풀린다.
            if (!to.TryPlace(stack, x, y, rotated)) return false;
            from.Remove(stack);
            return true;
        }

        /// <summary>
        /// stack에서 amount개만 떼어 to 그리드의 (x, y)에 새 묶음으로 놓는다(나누기). (x, y)에 같은 종류가 있으면
        /// 거기에 amount개만 겹친다. 무엇이든 움직였으면 true.
        /// </summary>
        public static bool TrySplitMove(GridContainer from, ItemStack stack, int amount, GridContainer to, int x, int y, bool rotated)
        {
            if (from == null || to == null || stack == null || !from.Contains(stack)) return false;
            if (amount <= 0) return false;
            if (amount >= stack.Count) return TryMove(from, stack, to, x, y, rotated);

            GridItem occupant = to.ItemAt(x, y);
            if (occupant != null && occupant.Stack != stack && occupant.Stack.CanStackWith(stack))
            {
                if (to.MergeInto(occupant.Stack, stack, amount) <= 0) return false;
                if (from != to) from.NotifyChanged();
                return true;
            }

            if (from == to) return from.SplitTo(stack, amount, x, y, rotated) != null;

            if (!to.CanAccept(stack)) return false;
            ItemStack piece = stack.Split(amount);
            if (piece == null) return false;
            if (to.TryPlace(piece, x, y, rotated))
            {
                from.NotifyChanged(); // stack의 개수가 줄었으니 from의 무게·표시도 바뀌었다.
                return true;
            }

            // 놓지 못했으면 되돌린다.
            stack.AbsorbFrom(piece, piece.Count);
            return false;
        }
    }
}
