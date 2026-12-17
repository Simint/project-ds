namespace Game.Inventory
{
    /// <summary>컨테이너(보관함·캐비닛) 그리드를 내 소지품 그리드와 함께 여는 화면 (docs/design/GAME_DESIGN.md 7.1
    /// 컨테이너 루팅, 8장 보관함). 끌어서 옮긴다. 가방 화면(InventoryUI)이 맡는다.</summary>
    public interface IContainerScreen
    {
        void OpenContainer(GridContainer container, string title);

        /// <summary>그 컨테이너가 열려 있으면 화면을 닫는다. 컨테이너가 사라질 때(맵 언로드·철거) 부른다 — 사라진
        /// 그리드에 물건을 넣으면 저장되지 않고 없어진다.</summary>
        void CloseContainer(GridContainer container);
    }
}
