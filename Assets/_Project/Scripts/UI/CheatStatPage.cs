using TMPro;
using System.Collections.Generic;
using System.Globalization;
using Game.Survival;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 치트 창의 스탯 페이지 (CheatMenuUI가 켜고 끈다). 스탯 DB에 있는 모든 스탯(HP·허기·갈증·체온·스태미나 등)을
    /// 한 줄씩 보여 준다. [채우기]는 현재 최대치까지 채우고, 최대치 칸에 숫자를 넣고 [적용]하면 그 스탯의
    /// 최대치를 바꾼다(SurvivalStat.SetMax — 정의 에셋은 바꾸지 않고, 저장하지 않는다). [기본값]은 모든 스탯의
    /// 최대치를 정의 값으로 되돌린다.
    /// </summary>
    public sealed class CheatStatPage : MonoBehaviour
    {
        [SerializeField] private RectTransform listParent;
        [SerializeField] private CheatStatRow rowTemplate;
        [SerializeField] private Button fillAllButton;
        [SerializeField] private Button resetMaxButton;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private PlayerSurvival survival;

        // 스탯은 매 분(스태미나는 매 프레임)마다 바뀐다. 바뀔 때마다 글자를 다시 만들지 않고 이 간격으로만 갱신한다.
        private const float RefreshIntervalSeconds = 0.25f;

        private readonly List<CheatStatRow> rows = new List<CheatStatRow>();
        private readonly List<SurvivalStat> rowStats = new List<SurvivalStat>();
        private bool isDirty;
        private float nextRefreshTime;

        private void Awake()
        {
            if (listParent == null) Debug.LogError("[CheatStatPage] listParent 참조가 비어 있습니다.", this);
            if (rowTemplate == null) Debug.LogError("[CheatStatPage] rowTemplate 참조가 비어 있습니다.", this);
            else rowTemplate.gameObject.SetActive(false);
            if (fillAllButton == null) Debug.LogError("[CheatStatPage] fillAllButton 참조가 비어 있습니다.", this);
            if (resetMaxButton == null) Debug.LogError("[CheatStatPage] resetMaxButton 참조가 비어 있습니다.", this);
            if (survival == null) Debug.LogError("[CheatStatPage] survival 참조가 비어 있습니다.", this);
        }

        private void OnEnable()
        {
            if (fillAllButton != null) fillAllButton.onClick.AddListener(FillAll);
            if (resetMaxButton != null) resetMaxButton.onClick.AddListener(ResetAllMax);
            if (survival != null) survival.Stats.Changed += HandleStatsChanged;
            if (feedbackText != null) feedbackText.text = "";
            BuildRows();
            Refresh(updateMaxInputs: true);
        }

        private void OnDisable()
        {
            if (fillAllButton != null) fillAllButton.onClick.RemoveListener(FillAll);
            if (resetMaxButton != null) resetMaxButton.onClick.RemoveListener(ResetAllMax);
            if (survival != null) survival.Stats.Changed -= HandleStatsChanged;
        }

        private void Update()
        {
            if (!isDirty || Time.unscaledTime < nextRefreshTime) return;
            Refresh(updateMaxInputs: false);
        }

        private void HandleStatsChanged() => isDirty = true;

        private void BuildRows()
        {
            foreach (CheatStatRow row in rows)
                if (row != null) Destroy(row.gameObject);
            rows.Clear();
            rowStats.Clear();
            if (survival == null || rowTemplate == null || listParent == null) return;

            foreach (SurvivalStat stat in survival.Stats.All)
            {
                CheatStatRow row = Instantiate(rowTemplate, listParent);
                row.gameObject.SetActive(true);
                SurvivalStat target = stat;
                // 줄째 파괴되므로 람다 리스너를 따로 해제하지 않는다.
                if (row.FillButton != null) row.FillButton.onClick.AddListener(() => Fill(target));
                if (row.ApplyMaxButton != null) row.ApplyMaxButton.onClick.AddListener(() => ApplyMax(target, row));
                rows.Add(row);
                rowStats.Add(stat);
            }
        }

        private void Refresh(bool updateMaxInputs)
        {
            isDirty = false;
            nextRefreshTime = Time.unscaledTime + RefreshIntervalSeconds;
            for (int i = 0; i < rows.Count; i++)
            {
                CheatStatRow row = rows[i];
                SurvivalStat stat = rowStats[i];
                if (row == null || stat == null) continue;
                if (row.Label != null)
                    row.Label.text = $"{stat.Definition.DisplayName}  {stat.Value:0.#} / {stat.Max:0.#}";
                // 사용자가 칸에 숫자를 치는 중이면 덮어쓰지 않는다.
                if (row.MaxInput != null && (updateMaxInputs || !row.MaxInput.isFocused))
                    row.MaxInput.SetTextWithoutNotify(stat.Max.ToString("0.#", CultureInfo.InvariantCulture));
            }
        }

        private void Fill(SurvivalStat stat)
        {
            stat.Fill();
            survival.Stats.NotifyChanged();
            SetFeedback($"{stat.Definition.DisplayName} 채움");
            Refresh(updateMaxInputs: false);
        }

        private void FillAll()
        {
            if (survival == null) return;
            foreach (SurvivalStat stat in survival.Stats.All) stat.Fill();
            survival.Stats.NotifyChanged();
            SetFeedback("모든 스탯 채움");
            Refresh(updateMaxInputs: false);
        }

        private void ApplyMax(SurvivalStat stat, CheatStatRow row)
        {
            string text = row.MaxInput != null ? row.MaxInput.text : "";
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float max))
            {
                SetFeedback($"{stat.Definition.DisplayName}: 숫자를 넣으세요");
                Refresh(updateMaxInputs: true);
                return;
            }
            if (max <= stat.Definition.Min)
            {
                SetFeedback($"{stat.Definition.DisplayName}: 최대치는 {stat.Definition.Min:0.#}보다 커야 합니다");
                Refresh(updateMaxInputs: true);
                return;
            }
            stat.SetMax(max);
            survival.Stats.NotifyChanged();
            SetFeedback($"{stat.Definition.DisplayName} 최대치 {stat.Max:0.#}");
            Refresh(updateMaxInputs: true);
        }

        private void ResetAllMax()
        {
            if (survival == null) return;
            foreach (SurvivalStat stat in survival.Stats.All) stat.ResetMax();
            survival.Stats.NotifyChanged();
            SetFeedback("모든 최대치를 기본값으로");
            Refresh(updateMaxInputs: true);
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }
    }
}
