using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 가방 화면에서 끌고 있는 아이템을 받을 수 있는 곳(그리드, 단축칸 줄, 가방 장비 칸). InventoryDragController가
    /// 포인터 아래의 대상을 찾아 미리보기와 놓기를 맡긴다.
    /// </summary>
    public interface IInventoryDropTarget
    {
        /// <summary>포인터가 이 대상 위에 있는지 판정하는 영역.</summary>
        RectTransform DropArea { get; }

        /// <summary>지금 받을 수 있는 상태인지(창이 열려 있고 그리드가 연결됨).</summary>
        bool IsDropAvailable { get; }

        /// <summary>놓을 자리를 보여 준다(초록 = 들어감, 빨강 = 안 들어감). 들어가면 true.</summary>
        bool ShowDropPreview(InventoryDragController drag, Vector2 screenPosition);

        void ClearDropPreview();

        /// <summary>실제로 놓는다. 무엇이든 바뀌었으면 true.</summary>
        bool Drop(InventoryDragController drag, Vector2 screenPosition);
    }
}
