using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>치트 창 스탯 페이지의 한 줄: [이름 현재/최대] [채우기] [최대치 칸] [적용]. 화면 요소만 들고
    /// 있고, 버튼 동작은 CheatStatPage가 붙인다.</summary>
    public sealed class CheatStatRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button fillButton;
        [SerializeField] private TMP_InputField maxInput;
        [SerializeField] private Button applyMaxButton;

        public TMP_Text Label => label;
        public Button FillButton => fillButton;
        public TMP_InputField MaxInput => maxInput;
        public Button ApplyMaxButton => applyMaxButton;
    }
}
