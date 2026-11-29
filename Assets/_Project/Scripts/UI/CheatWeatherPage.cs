using TMPro;
using System.Collections.Generic;
using Game.Core;
using Game.World;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 치트 창의 날씨 페이지 (CheatMenuUI가 켜고 끈다). 날씨 설정에 있는 모든 날씨를 버튼으로 보여 주고, 누르면
    /// 바로 그 날씨로 바꾼다(WeatherSystem.Force — 그 날씨의 보통 지속 시간이 지나면 평소처럼 다음 날씨를 뽑는다).
    /// 지금 날씨는 강조하고, 남은 시간을 위에 보여 준다.
    /// </summary>
    public sealed class CheatWeatherPage : MonoBehaviour
    {
        [SerializeField] private RectTransform listParent;
        [SerializeField] private Button entryTemplate;
        [SerializeField] private TMP_Text currentText;
        [SerializeField] private WeatherSettings weatherSettings;

        private static readonly Color EntryColor = new Color(0.22f, 0.22f, 0.26f, 1f);
        private static readonly Color CurrentEntryColor = new Color(0.35f, 0.45f, 0.70f, 1f);
        private const float RefreshIntervalSeconds = 0.5f;

        private readonly List<WeatherDefinition> weathers = new List<WeatherDefinition>();
        private readonly List<Button> entries = new List<Button>();
        private WeatherSystem subscribedWeather;
        private float nextRefreshTime;

        private void Awake()
        {
            if (listParent == null) Debug.LogError("[CheatWeatherPage] listParent 참조가 비어 있습니다.", this);
            if (entryTemplate == null) Debug.LogError("[CheatWeatherPage] entryTemplate 참조가 비어 있습니다.", this);
            else entryTemplate.gameObject.SetActive(false);
            if (weatherSettings == null) Debug.LogError("[CheatWeatherPage] weatherSettings 참조가 비어 있습니다.", this);
        }

        private void OnEnable()
        {
            subscribedWeather = GameServices.Weather;
            if (subscribedWeather != null) subscribedWeather.WeatherChanged += HandleWeatherChanged;
            BuildList();
            Refresh();
        }

        private void OnDisable()
        {
            if (subscribedWeather != null) subscribedWeather.WeatherChanged -= HandleWeatherChanged;
            subscribedWeather = null;
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextRefreshTime) Refresh();
        }

        private void HandleWeatherChanged(WeatherDefinition _) => Refresh();

        private void BuildList()
        {
            foreach (Button entry in entries)
                if (entry != null) Destroy(entry.gameObject);
            entries.Clear();
            weathers.Clear();
            if (weatherSettings == null || entryTemplate == null || listParent == null) return;

            weatherSettings.CollectAll(weathers);
            foreach (WeatherDefinition weather in weathers)
            {
                Button entry = Instantiate(entryTemplate, listParent);
                entry.gameObject.SetActive(true);
                TMP_Text label = entry.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = $"{weather.DisplayName}  ({weather.Id})";
                WeatherDefinition target = weather;
                entry.onClick.AddListener(() => ForceWeather(target)); // 목록을 다시 만들 때 버튼째 파괴되므로 해제하지 않는다
                entries.Add(entry);
            }
        }

        private void ForceWeather(WeatherDefinition weather)
        {
            GameServices.Weather?.Force(weather);
            Refresh();
        }

        private void Refresh()
        {
            nextRefreshTime = Time.unscaledTime + RefreshIntervalSeconds;
            WeatherSystem system = GameServices.Weather;
            WeatherDefinition current = system?.Current;
            for (int i = 0; i < entries.Count; i++)
            {
                Image image = entries[i] != null ? entries[i].targetGraphic as Image : null;
                if (image != null) image.color = weathers[i] == current ? CurrentEntryColor : EntryColor;
            }

            if (currentText == null) return;
            if (system == null || current == null) { currentText.text = "날씨 없음"; return; }
            long now = GameServices.WorldClock != null ? GameServices.WorldClock.TotalMinutes : 0;
            long left = System.Math.Max(0, system.EndsAtMinute - now);
            currentText.text = $"현재: {current.DisplayName}   남은 시간 {left / 60}:{left % 60:D2}";
        }
    }
}
