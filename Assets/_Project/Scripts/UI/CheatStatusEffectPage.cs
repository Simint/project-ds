using System.Collections.Generic;
using Game.Survival;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 치트 창의 상태 이상 페이지 (CheatMenuUI가 켜고 끈다). 상태 이상 DB의 모든 효과(출혈·골절·질병 등)를
    /// 한 줄씩 보여 주고, 버튼으로 켜고 끈다. 켜기는 PlayerStatusEffects.Apply라 정의된 지속 시간이 있으면 그
    /// 시간이 지나 저절로 풀린다. 끄기는 Cure.
    /// </summary>
    public sealed class CheatStatusEffectPage : MonoBehaviour
    {
        [SerializeField] private RectTransform listParent;
        [SerializeField] private CheatStatusEffectRow rowTemplate;
        [SerializeField] private StatusEffectDatabase database;
        [SerializeField] private PlayerStatusEffects statusEffects;

        private static readonly Color OnColor = new Color(0.70f, 0.30f, 0.30f, 1f);
        private static readonly Color OffColor = new Color(0.26f, 0.28f, 0.36f, 1f);

        private readonly List<CheatStatusEffectRow> rows = new List<CheatStatusEffectRow>();
        private readonly List<string> rowIds = new List<string>();

        private void Awake()
        {
            if (listParent == null) Debug.LogError("[CheatStatusEffectPage] listParent 참조가 비어 있습니다.", this);
            if (rowTemplate == null) Debug.LogError("[CheatStatusEffectPage] rowTemplate 참조가 비어 있습니다.", this);
            else rowTemplate.gameObject.SetActive(false);
            if (database == null) Debug.LogError("[CheatStatusEffectPage] database 참조가 비어 있습니다.", this);
            if (statusEffects == null) Debug.LogError("[CheatStatusEffectPage] statusEffects 참조가 비어 있습니다.", this);
        }

        private void OnEnable()
        {
            if (statusEffects != null)
            {
                statusEffects.Effects.EffectApplied += HandleEffectChanged;
                statusEffects.Effects.EffectCleared += HandleEffectChanged;
            }
            BuildRows();
            Refresh();
        }

        private void OnDisable()
        {
            if (statusEffects != null)
            {
                statusEffects.Effects.EffectApplied -= HandleEffectChanged;
                statusEffects.Effects.EffectCleared -= HandleEffectChanged;
            }
        }

        private void HandleEffectChanged(string _) => Refresh();

        private void BuildRows()
        {
            foreach (CheatStatusEffectRow row in rows)
                if (row != null) Destroy(row.gameObject);
            rows.Clear();
            rowIds.Clear();
            if (database == null || rowTemplate == null || listParent == null) return;

            foreach (StatusEffectDefinition def in database.Effects)
            {
                if (def == null || string.IsNullOrEmpty(def.Id)) continue;
                CheatStatusEffectRow row = Instantiate(rowTemplate, listParent);
                row.gameObject.SetActive(true);
                if (row.Label != null) row.Label.text = $"{def.DisplayName}  ({def.Id})";
                string id = def.Id;
                // 줄째 파괴되므로 람다 리스너를 따로 해제하지 않는다.
                if (row.ToggleButton != null) row.ToggleButton.onClick.AddListener(() => Toggle(id));
                rows.Add(row);
                rowIds.Add(id);
            }
        }

        private void Toggle(string id)
        {
            if (statusEffects == null) return;
            if (statusEffects.Effects.Has(id)) statusEffects.Cure(id);
            else statusEffects.Apply(id);
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                CheatStatusEffectRow row = rows[i];
                if (row == null) continue;
                bool isOn = statusEffects != null && statusEffects.Effects.Has(rowIds[i]);
                if (row.ToggleLabel != null) row.ToggleLabel.text = isOn ? "켜짐" : "꺼짐";
                if (row.ToggleButton != null && row.ToggleButton.targetGraphic is Image image)
                    image.color = isOn ? OnColor : OffColor;
            }
        }
    }
}
