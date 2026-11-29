using TMPro;
using System.Collections.Generic;
using Game.Inventory;
using Game.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 치트 창의 아이템 페이지 (CheatMenuUI가 켜고 끈다). 목록에서 하나를 고르고 [-] [개수] [+] 로 개수를
    /// 정해 [획득]하면 PlayerInventory.Collect로 가방에 넣는다(다 못 담으면 바닥에 떨어진다).
    /// </summary>
    public sealed class CheatItemPage : MonoBehaviour
    {
        [SerializeField] private RectTransform itemListParent;
        [SerializeField] private Button itemEntryTemplate;
        [SerializeField] private TMP_Text selectedItemText;
        [SerializeField] private TMP_InputField countInput;
        [SerializeField] private Button minusButton;
        [SerializeField] private Button plusButton;
        [SerializeField] private Button giveButton;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private PlayerInventory inventory;

        private static readonly Color EntryColor = new Color(0.22f, 0.22f, 0.26f, 1f);
        private static readonly Color SelectedEntryColor = new Color(0.35f, 0.45f, 0.70f, 1f);

        private readonly List<Button> spawnedEntries = new List<Button>();
        private readonly List<string> spawnedEntryIds = new List<string>();
        private string selectedItemId;
        private int count = CheatItemCount.Min;

        private void Awake()
        {
            if (itemListParent == null) Debug.LogError("[CheatItemPage] itemListParent 참조가 비어 있습니다.", this);
            if (itemEntryTemplate == null) Debug.LogError("[CheatItemPage] itemEntryTemplate 참조가 비어 있습니다.", this);
            else itemEntryTemplate.gameObject.SetActive(false);
            if (countInput == null) Debug.LogError("[CheatItemPage] countInput 참조가 비어 있습니다.", this);
            if (minusButton == null) Debug.LogError("[CheatItemPage] minusButton 참조가 비어 있습니다.", this);
            if (plusButton == null) Debug.LogError("[CheatItemPage] plusButton 참조가 비어 있습니다.", this);
            if (giveButton == null) Debug.LogError("[CheatItemPage] giveButton 참조가 비어 있습니다.", this);
            if (itemDatabase == null) Debug.LogError("[CheatItemPage] itemDatabase 참조가 비어 있습니다.", this);
            if (inventory == null) Debug.LogError("[CheatItemPage] inventory 참조가 비어 있습니다.", this);
        }

        private void OnEnable()
        {
            if (minusButton != null) minusButton.onClick.AddListener(DecreaseCount);
            if (plusButton != null) plusButton.onClick.AddListener(IncreaseCount);
            if (giveButton != null) giveButton.onClick.AddListener(GiveSelected);
            if (countInput != null) countInput.onEndEdit.AddListener(HandleCountEdited);

            if (feedbackText != null) feedbackText.text = "";
            BuildItemList();
            SetCount(count);
            RefreshSelection();
        }

        private void OnDisable()
        {
            if (minusButton != null) minusButton.onClick.RemoveListener(DecreaseCount);
            if (plusButton != null) plusButton.onClick.RemoveListener(IncreaseCount);
            if (giveButton != null) giveButton.onClick.RemoveListener(GiveSelected);
            if (countInput != null) countInput.onEndEdit.RemoveListener(HandleCountEdited);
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
                TMP_Text label = entry.GetComponentInChildren<TMP_Text>();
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
