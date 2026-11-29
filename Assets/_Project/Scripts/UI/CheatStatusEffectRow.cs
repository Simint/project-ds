using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>치트 창 상태 이상 페이지의 한 줄: [이름 (id)] [켜짐/꺼짐]. 버튼 동작은 CheatStatusEffectPage가 붙인다.</summary>
    public sealed class CheatStatusEffectRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button toggleButton;
        [SerializeField] private TMP_Text toggleLabel;

        public TMP_Text Label => label;
        public Button ToggleButton => toggleButton;
        public TMP_Text ToggleLabel => toggleLabel;
    }
}
