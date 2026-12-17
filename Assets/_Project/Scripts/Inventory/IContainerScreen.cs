namespace Game.Inventory
{
    /// <summary>컨테이너(보관함·캐비닛) 그리드를 내 소지품 그리드와 함께 여는 화면 (docs/design/GAME_DESIGN.md 7.1
    /// 컨테이너 루팅, 8장 보관함). 끌어서 옮긴다. 가방 화면(InventoryUI)이 맡는다.</summary>
    public interface IContainerScreen
    {
        void OpenContainer(GridContainer container, string title);
    }
}
