using System.Collections.Generic;
using Game.Inventory;
using Game.Items;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 테스트용 치트 창 (~ 키). 에디터와 개발 빌드에서만 켜진다 — 일반 빌드에서는 Awake에서 스스로 꺼진다.
    /// 메인 페이지 → "아이템" → 아이템 목록에서 하나를 고르고 [-] [개수] [+] 로 개수를 정해 [획득]하면 가방에
    /// 넣는다(PlayerInventory.Collect — 다 못 담으면 바닥에 떨어진다).
    /// 닫기·뒤로: ~ 는 어디서든 창을 닫는다. Esc(패드 B)와 왼쪽 위 [뒤로] 버튼은 하위 페이지면 메인으로,
    /// 메인이면 창을 닫는다. 열린 동안 플레이어 입력을 잠근다(다른 창이 열려 있으면 열지 않는다).
    /// </summary>
    public sealed class CheatMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject mainPage;
        [SerializeField] private GameObject itemPage;
        [SerializeField] private Button backButton;
        [SerializeField] private Button itemsButton;
        [SerializeField] private Text titleText;

        [Header("아이템 페이지")]
        [SerializeField] private RectTransform itemListParent;
        [SerializeField] private Button itemEntryTemplate;
        [SerializeField] private Text selectedItemText;
        [SerializeField] private InputField countInput;
        [SerializeField] private Button minusButton;
        [SerializeField] private Button plusButton;
        [SerializeField] private Button giveButton;
        [SerializeField] private Text feedbackText;

        [Header("참조")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private PlayerInventory inventory;

        private static readonly Color EntryColor = new Color(0.22f, 0.22f, 0.26f, 1f);
        private static readonly Color SelectedEntryColor = new Color(0.35f, 0.45f, 0.70f, 1f);

        private readonly List<Button> spawnedEntries = new List<Button>();
        private readonly List<string> spawnedEntryIds = new List<string>();
        private string selectedItemId;
        private int count = CheatItemCount.Min;

        private bool IsOpen => panelRoot != null && panelRoot.activeSelf;
        private bool IsOnItemPage => itemPage != null && itemPage.activeSelf;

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
            if (itemPage == null) Debug.LogError("[CheatMenuUI] itemPage 참조가 비어 있습니다.", this);
            if (backButton == null) Debug.LogError("[CheatMenuUI] backButton 참조가 비어 있습니다.", this);
            if (itemsButton == null) Debug.LogError("[CheatMenuUI] itemsButton 참조가 비어 있습니다.", this);
            if (itemListParent == null) Debug.LogError("[CheatMenuUI] itemListParent 참조가 비어 있습니다.", this);
            if (itemEntryTemplate == null) Debug.LogError("[CheatMenuUI] itemEntryTemplate 참조가 비어 있습니다.", this);
            else itemEntryTemplate.gameObject.SetActive(false);
            if (countInput == null) Debug.LogError("[CheatMenuUI] countInput 참조가 비어 있습니다.", this);
            if (minusButton == null) Debug.LogError("[CheatMenuUI] minusButton 참조가 비어 있습니다.", this);
            if (plusButton == null) Debug.LogError("[CheatMenuUI] plusButton 참조가 비어 있습니다.", this);
            if (giveButton == null) Debug.LogError("[CheatMenuUI] giveButton 참조가 비어 있습니다.", this);
            if (inputReader == null) Debug.LogError("[CheatMenuUI] inputReader 참조가 비어 있습니다.", this);
            if (itemDatabase == null) Debug.LogError("[CheatMenuUI] itemDatabase 참조가 비어 있습니다.", this);
            if (inventory == null) Debug.LogError("[CheatMenuUI] inventory 참조가 비어 있습니다.", this);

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
            if (minusButton != null) minusButton.onClick.AddListener(DecreaseCount);
            if (plusButton != null) plusButton.onClick.AddListener(IncreaseCount);
            if (giveButton != null) giveButton.onClick.AddListener(GiveSelected);
            if (countInput != null) countInput.onEndEdit.AddListener(HandleCountEdited);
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
            if (minusButton != null) minusButton.onClick.RemoveListener(DecreaseCount);
            if (plusButton != null) plusButton.onClick.RemoveListener(IncreaseCount);
            if (giveButton != null) giveButton.onClick.RemoveListener(GiveSelected);
            if (countInput != null) countInput.onEndEdit.RemoveListener(HandleCountEdited);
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
            if (panelRoot != null) panelRoot.SetActive(false);
            inputReader?.SetLocked(this, false);
        }

        /// <summary>왼쪽 위 [뒤로] 버튼과 Esc: 하위 페이지면 메인으로, 메인이면 창을 닫는다.</summary>
        private void GoBack()
        {
            if (IsOnItemPage) ShowMainPage();
            else Close();
        }

        private void ShowMainPage()
        {
            if (mainPage != null) mainPage.SetActive(true);
            if (itemPage != null) itemPage.SetActive(false);
            if (titleText != null) titleText.text = "치트";
        }

        private void ShowItemPage()
        {
            if (mainPage != null) mainPage.SetActive(false);
            if (itemPage != null) itemPage.SetActive(true);
            if (titleText != null) titleText.text = "치트 - 아이템";
            if (feedbackText != null) feedbackText.text = "";
            BuildItemList();
            SetCount(count);
            RefreshSelection();
        }

        private void BuildItemList()
        {
            foreach (Button entry in spawnedEntries)
                if (entry != null) Destroy(entry.gameObject);
            spawnedEntries.Clear();
            spawnedEntryIds.Clear();
            if (itemDatabase == null || itemEntryTemplate == null || itemListParent == null) return;

            foreach (ItemDefinition def in itemDatabase.Items)
            {
                if (def == null || string.IsNullOrEmpty(def.Id)) continue;
                Button entry = Instantiate(itemEntryTemplate, itemListParent);
                entry.gameObject.SetActive(true);
                Text label = entry.GetComponentInChildren<Text>();
                if (label != null) label.text = $"{def.DisplayName}  ({def.Id})";
                string id = def.Id;
                entry.onClick.AddListener(() => SelectItem(id)); // 목록을 다시 만들 때 버튼째 파괴되므로 해제하지 않아도 된다
                spawnedEntries.Add(entry);
                spawnedEntryIds.Add(id);
            }

            if (!string.IsNullOrEmpty(selectedItemId) && !spawnedEntryIds.Contains(selectedItemId))
                selectedItemId = null;
        }

        private void SelectItem(string id)
        {
            selectedItemId = id;
            if (feedbackText != null) feedbackText.text = "";
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            for (int i = 0; i < spawnedEntries.Count; i++)
            {
                Image image = spawnedEntries[i] != null ? spawnedEntries[i].targetGraphic as Image : null;
                if (image != null) image.color = spawnedEntryIds[i] == selectedItemId ? SelectedEntryColor : EntryColor;
            }

            ItemDefinition def = itemDatabase != null ? itemDatabase.Find(selectedItemId) : null;
            if (selectedItemText != null)
                selectedItemText.text = def != null ? $"{def.DisplayName}\n({def.Id})" : "아이템을 고르세요";
            if (giveButton != null) giveButton.interactable = def != null;
        }

        private void DecreaseCount() => SetCount(count - 1);

        private void IncreaseCount() => SetCount(count + 1);

        private void HandleCountEdited(string text) => SetCount(CheatItemCount.Parse(text));

        private void SetCount(int value)
        {
            count = CheatItemCount.Clamp(value);
            if (countInput != null) countInput.SetTextWithoutNotify(count.ToString());
        }

        private void GiveSelected()
        {
            if (inventory == null || string.IsNullOrEmpty(selectedItemId)) return;
            // 입력 칸에 친 숫자를 Enter 없이 바로 [획득]을 눌러도 그 숫자를 쓴다.
            if (countInput != null) SetCount(CheatItemCount.Parse(countInput.text));
            inventory.Collect(selectedItemId, count);
            ItemDefinition def = itemDatabase != null ? itemDatabase.Find(selectedItemId) : null;
            if (feedbackText != null)
                feedbackText.text = $"{(def != null ? def.DisplayName : selectedItemId)} x{count} 획득";
        }
    }
}
