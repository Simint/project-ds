using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>치트 창 상태 이상 페이지의 한 줄: [이름 (id)] [켜짐/꺼짐]. 버튼 동작은 CheatStatusEffectPage가 붙인다.</summary>
    public sealed class CheatStatusEffectRow : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Text toggleLabel;

        public Text Label => label;
        public Button ToggleButton => toggleButton;
        public Text ToggleLabel => toggleLabel;
    }
}
