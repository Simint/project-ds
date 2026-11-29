namespace Game.UI
{
    /// <summary>치트 창의 아이템 개수 칸 규칙. 1보다 작거나 숫자가 아니면 1, 너무 크면 상한으로 맞춘다.
    /// 상한은 실수로 수십만 개를 받아 바닥에 Pickup이 쏟아지지 않게 막는 기술 값이다(밸런스 값이 아님).</summary>
    public static class CheatItemCount
    {
        public const int Min = 1;
        public const int Max = 9999;

        public static int Clamp(int value) => value < Min ? Min : value > Max ? Max : value;

        /// <summary>int를 넘는 긴 숫자도 상한으로 맞춘다(int로 읽으면 실패해 1이 되어 버린다).</summary>
        public static int Parse(string text)
        {
            if (!long.TryParse(text, out long value)) return Min;
            return value < Min ? Min : value > Max ? Max : (int)value;
        }
    }
}
