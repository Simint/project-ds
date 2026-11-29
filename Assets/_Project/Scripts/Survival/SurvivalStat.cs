using UnityEngine;

namespace Game.Survival
{
    /// <summary>스탯 하나의 현재 값(상태). 최소치는 정의를 따르고, 최대치는 정의 값에서 시작하지만 실행 중에
    /// SetMax로 바꿀 수 있다(치트·장비 등). 정의(ScriptableObject)는 건드리지 않는다. 바뀐 최대치는 저장하지
    /// 않는다 — 불러오면 정의의 최대치로 돌아간다.</summary>
    public sealed class SurvivalStat
    {
        public SurvivalStatDefinition Definition { get; }
        public float Value { get; private set; }

        /// <summary>현재 최대치. 기본은 정의의 Max.</summary>
        public float Max { get; private set; }

        public SurvivalStat(SurvivalStatDefinition definition, float startValue)
        {
            Definition = definition;
            Max = definition.Max;
            Value = Mathf.Clamp(startValue, definition.Min, Max);
        }

        public bool IsAtMin => Value <= Definition.Min;
        public bool IsAtMax => Value >= Max;

        /// <summary>0~1 사이 채워진 비율 (HUD 막대용).</summary>
        public float Normalized
        {
            get
            {
                float range = Max - Definition.Min;
                return range > 0f ? (Value - Definition.Min) / range : 0f;
            }
        }

        public void SetValue(float value) => Value = Mathf.Clamp(value, Definition.Min, Max);

        public void Add(float delta) => SetValue(Value + delta);

        /// <summary>최대치를 바꾼다. 최소치보다 작게는 못 내린다. 현재 값이 새 최대치를 넘으면 맞춰 줄인다.</summary>
        public void SetMax(float max)
        {
            Max = Mathf.Max(max, Definition.Min);
            SetValue(Value);
        }

        /// <summary>최대치를 정의 값으로 되돌린다.</summary>
        public void ResetMax() => SetMax(Definition.Max);

        public void Fill() => SetValue(Max);
    }
}
