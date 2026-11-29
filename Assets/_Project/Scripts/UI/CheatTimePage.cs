using TMPro;
using Game.Core;
using Game.Survival;
using Game.World;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 치트 창의 시간 페이지 (CheatMenuUI가 켜고 끈다). 지금 날짜·시각·계절·날씨를 보여 주고, 시간을 앞으로 넘긴다.
    /// [시] [분] + [이동]은 다음에 오는 그 시각까지, [+1시간]·[+6시간]·[+1일]은 그만큼 넘긴다. 모두
    /// WorldClock.Advance를 써서 날씨·계절·리스폰·빗물 통 같은 다른 시스템은 잠을 잔 것처럼 따라온다.
    /// [스탯 유지]가 켜져 있으면 생존 스탯은 계산하지 않는다(PlayerSurvival.IsTimeSkipStatsSuppressed).
    /// 시간을 되돌리는 기능은 없다 — 리스폰·부패·날씨 끝나는 시각이 뒤엉킨다.
    /// </summary>
    public sealed class CheatTimePage : MonoBehaviour
    {
        [SerializeField] private TMP_Text clockText;
        [SerializeField] private TMP_InputField hourInput;
        [SerializeField] private TMP_InputField minuteInput;
        [SerializeField] private Button goToTimeButton;
        [SerializeField] private Button plusHourButton;
        [SerializeField] private Button plusSixHoursButton;
        [SerializeField] private Button plusDayButton;
        [SerializeField] private Toggle keepStatsToggle;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private PlayerSurvival survival;

        private const float RefreshIntervalSeconds = 0.25f;
        private const long MinutesPerHour = 60;

        private float nextRefreshTime;

        private void Awake()
        {
            if (clockText == null) Debug.LogError("[CheatTimePage] clockText 참조가 비어 있습니다.", this);
            if (hourInput == null || minuteInput == null) Debug.LogError("[CheatTimePage] 시각 입력 칸 참조가 비어 있습니다.", this);
            if (goToTimeButton == null) Debug.LogError("[CheatTimePage] goToTimeButton 참조가 비어 있습니다.", this);
            if (plusHourButton == null || plusSixHoursButton == null || plusDayButton == null)
                Debug.LogError("[CheatTimePage] 시간 넘기기 버튼 참조가 비어 있습니다.", this);
            if (keepStatsToggle == null) Debug.LogError("[CheatTimePage] keepStatsToggle 참조가 비어 있습니다.", this);
            if (survival == null) Debug.LogError("[CheatTimePage] survival 참조가 비어 있습니다.", this);
        }

        private void OnEnable()
        {
            if (goToTimeButton != null) goToTimeButton.onClick.AddListener(GoToTime);
            if (plusHourButton != null) plusHourButton.onClick.AddListener(AdvanceHour);
            if (plusSixHoursButton != null) plusSixHoursButton.onClick.AddListener(AdvanceSixHours);
            if (plusDayButton != null) plusDayButton.onClick.AddListener(AdvanceDay);
            if (feedbackText != null) feedbackText.text = "";
            Refresh();
        }

        private void OnDisable()
        {
            if (goToTimeButton != null) goToTimeButton.onClick.RemoveListener(GoToTime);
            if (plusHourButton != null) plusHourButton.onClick.RemoveListener(AdvanceHour);
            if (plusSixHoursButton != null) plusSixHoursButton.onClick.RemoveListener(AdvanceSixHours);
            if (plusDayButton != null) plusDayButton.onClick.RemoveListener(AdvanceDay);
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextRefreshTime) Refresh();
        }

        private void Refresh()
        {
            nextRefreshTime = Time.unscaledTime + RefreshIntervalSeconds;
            if (clockText == null) return;
            IWorldClock clock = GameServices.WorldClock;
            if (clock == null) { clockText.text = "시계 없음"; return; }
            long now = clock.TotalMinutes;
            int minuteOfDay = DayNightMath.MinuteOfDay(now);
            string season = GameServices.Seasons != null ? CheatTimeMath.SeasonName(GameServices.Seasons.Current) : "-";
            WeatherDefinition weather = GameServices.Weather?.Current;
            string weatherName = weather != null ? weather.DisplayName : "-";
            clockText.text = $"{CheatTimeMath.Day(now)}일차  {minuteOfDay / 60:D2}:{minuteOfDay % 60:D2}   {season}   {weatherName}";
        }

        private void GoToTime()
        {
            IWorldClock clock = GameServices.WorldClock;
            if (clock == null) return;
            if (!TryReadInt(hourInput, out int hour) || !TryReadInt(minuteInput, out int minute))
            {
                SetFeedback("시(0~23)와 분(0~59)을 숫자로 넣으세요");
                return;
            }
            Advance(CheatTimeMath.MinutesUntil(clock.TotalMinutes, hour, minute));
        }

        private void AdvanceHour() => Advance(MinutesPerHour);

        private void AdvanceSixHours() => Advance(6 * MinutesPerHour);

        private void AdvanceDay() => Advance(WorldClock.MinutesPerDay);

        private void Advance(long minutes)
        {
            IWorldClock clock = GameServices.WorldClock;
            if (clock == null || minutes <= 0) return;
            bool keepStats = keepStatsToggle != null && keepStatsToggle.isOn && survival != null;
            if (keepStats) survival.IsTimeSkipStatsSuppressed = true;
            try
            {
                clock.Advance(minutes);
            }
            finally
            {
                if (keepStats) survival.IsTimeSkipStatsSuppressed = false;
            }
            SetFeedback($"{minutes / 60}시간 {minutes % 60}분 넘김{(keepStats ? " (스탯 유지)" : "")}");
            Refresh();
        }

        private static bool TryReadInt(TMP_InputField field, out int value)
        {
            value = 0;
            return field != null && int.TryParse(field.text, out value);
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }
    }
}
