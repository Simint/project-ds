using TMPro;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 테스트용 치트 창 (~ 키). 에디터와 개발 빌드에서만 켜진다 — 일반 빌드에서는 Awake에서 스스로 꺼진다.
    /// 메인 페이지의 버튼으로 하위 페이지(아이템 CheatItemPage · 스탯 CheatStatPage · 상태 이상
    /// CheatStatusEffectPage · 날씨 CheatWeatherPage · 시간 CheatTimePage)를 연다. 이 컴포넌트는 열고 닫기와 페이지 이동만 맡고, 각 페이지가 자기 기능을 한다.
    /// 닫기·뒤로: ~ 는 어디서든 창을 닫는다. Esc(패드 B)와 왼쪽 위 [뒤로] 버튼은 하위 페이지면 메인으로,
    /// 메인이면 창을 닫는다. 열린 동안 플레이어 입력을 잠근다(다른 창이 열려 있으면 열지 않는다).
    /// </summary>
    public sealed class CheatMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject mainPage;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private PlayerInputReader inputReader;

        [Header("하위 페이지")]
        [SerializeField] private Button itemsButton;
        [SerializeField] private CheatItemPage itemPage;
        [SerializeField] private Button statsButton;
        [SerializeField] private CheatStatPage statPage;
        [SerializeField] private Button statusEffectsButton;
        [SerializeField] private CheatStatusEffectPage statusEffectPage;
        [SerializeField] private Button weatherButton;
        [SerializeField] private CheatWeatherPage weatherPage;
        [SerializeField] private Button timeButton;
        [SerializeField] private CheatTimePage timePage;

        private bool IsOpen => panelRoot != null && panelRoot.activeSelf;
        private bool IsOnMainPage => mainPage != null && mainPage.activeSelf;

        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                // 일반(릴리스) 빌드에는 치트를 열 수 없게 한다.
                if (panelRoot != null) panelRoot.SetActive(false);
                enabled = false;
                return;
            }

            if (panelRoot == null) Debug.LogError("[CheatMenuUI] panelRoot 참조가 비어 있습니다.", this);
            if (mainPage == null) Debug.LogError("[CheatMenuUI] mainPage 참조가 비어 있습니다.", this);
            if (backButton == null) Debug.LogError("[CheatMenuUI] backButton 참조가 비어 있습니다.", this);
            if (inputReader == null) Debug.LogError("[CheatMenuUI] inputReader 참조가 비어 있습니다.", this);
            if (itemsButton == null || itemPage == null) Debug.LogError("[CheatMenuUI] 아이템 페이지 참조가 비어 있습니다.", this);
            if (statsButton == null || statPage == null) Debug.LogError("[CheatMenuUI] 스탯 페이지 참조가 비어 있습니다.", this);
            if (statusEffectsButton == null || statusEffectPage == null) Debug.LogError("[CheatMenuUI] 상태 이상 페이지 참조가 비어 있습니다.", this);
            if (weatherButton == null || weatherPage == null) Debug.LogError("[CheatMenuUI] 날씨 페이지 참조가 비어 있습니다.", this);
            if (timeButton == null || timePage == null) Debug.LogError("[CheatMenuUI] 시간 페이지 참조가 비어 있습니다.", this);

            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.ToggleCheatPressed += HandleTogglePressed;
                inputReader.UICancelPressed += HandleCancelPressed;
            }
            if (backButton != null) backButton.onClick.AddListener(GoBack);
            if (itemsButton != null) itemsButton.onClick.AddListener(ShowItemPage);
            if (statsButton != null) statsButton.onClick.AddListener(ShowStatPage);
            if (statusEffectsButton != null) statusEffectsButton.onClick.AddListener(ShowStatusEffectPage);
            if (weatherButton != null) weatherButton.onClick.AddListener(ShowWeatherPage);
            if (timeButton != null) timeButton.onClick.AddListener(ShowTimePage);
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.ToggleCheatPressed -= HandleTogglePressed;
                inputReader.UICancelPressed -= HandleCancelPressed;
                inputReader.SetLocked(this, false); // 열린 채로 꺼져도 잠금이 남지 않게 한다
            }
            if (backButton != null) backButton.onClick.RemoveListener(GoBack);
            if (itemsButton != null) itemsButton.onClick.RemoveListener(ShowItemPage);
            if (statsButton != null) statsButton.onClick.RemoveListener(ShowStatPage);
            if (statusEffectsButton != null) statusEffectsButton.onClick.RemoveListener(ShowStatusEffectPage);
            if (weatherButton != null) weatherButton.onClick.RemoveListener(ShowWeatherPage);
            if (timeButton != null) timeButton.onClick.RemoveListener(ShowTimePage);
        }

        private void HandleTogglePressed()
        {
            if (IsOpen) { Close(); return; }
            if (inputReader != null && inputReader.IsLockedByOthers(this)) return;
            Open();
        }

        private void HandleCancelPressed()
        {
            if (IsOpen) GoBack();
        }

        private void Open()
        {
            if (panelRoot == null) return;
            panelRoot.SetActive(true);
            ShowMainPage();
            inputReader?.SetLocked(this, true);
        }

        private void Close()
        {
            ShowMainPage(); // 하위 페이지를 꺼서 구독을 풀어 둔다
            if (panelRoot != null) panelRoot.SetActive(false);
            inputReader?.SetLocked(this, false);
        }

        /// <summary>왼쪽 위 [뒤로] 버튼과 Esc: 하위 페이지면 메인으로, 메인이면 창을 닫는다.</summary>
        private void GoBack()
        {
            if (IsOnMainPage) Close();
            else ShowMainPage();
        }

        private void ShowMainPage() => ShowPage(null, "치트");

        private void ShowItemPage() => ShowPage(itemPage != null ? itemPage.gameObject : null, "치트 - 아이템");

        private void ShowStatPage() => ShowPage(statPage != null ? statPage.gameObject : null, "치트 - 스탯");

        private void ShowStatusEffectPage() =>
            ShowPage(statusEffectPage != null ? statusEffectPage.gameObject : null, "치트 - 상태 이상");

        private void ShowWeatherPage() => ShowPage(weatherPage != null ? weatherPage.gameObject : null, "치트 - 날씨");

        private void ShowTimePage() => ShowPage(timePage != null ? timePage.gameObject : null, "치트 - 시간");

        /// <summary>page가 null이면 메인 페이지. 다른 페이지는 모두 끈다.</summary>
        private void ShowPage(GameObject page, string title)
        {
            if (itemPage != null) itemPage.gameObject.SetActive(itemPage.gameObject == page);
            if (statPage != null) statPage.gameObject.SetActive(statPage.gameObject == page);
            if (statusEffectPage != null) statusEffectPage.gameObject.SetActive(statusEffectPage.gameObject == page);
            if (weatherPage != null) weatherPage.gameObject.SetActive(weatherPage.gameObject == page);
            if (timePage != null) timePage.gameObject.SetActive(timePage.gameObject == page);
            if (mainPage != null) mainPage.SetActive(page == null);
            if (titleText != null) titleText.text = title;
        }
    }
}
