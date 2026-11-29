using Game.World;

namespace Game.UI
{
    /// <summary>치트 창 시간 페이지의 계산. 시간은 앞으로만 넘긴다(되돌리면 리스폰·부패·날씨 시각이 꼬인다).</summary>
    public static class CheatTimeMath
    {
        /// <summary>지금부터 다음 hour:minute까지 몇 분인지. 지금이 바로 그 시각이면 하루 뒤(1440분)다.
        /// hour·minute는 0~23, 0~59로 맞춘다.</summary>
        public static long MinutesUntil(long nowTotalMinutes, int hour, int minute)
        {
            hour = hour < 0 ? 0 : hour > 23 ? 23 : hour;
            minute = minute < 0 ? 0 : minute > 59 ? 59 : minute;
            int target = hour * 60 + minute;
            int current = DayNightMath.MinuteOfDay(nowTotalMinutes);
            int diff = target - current;
            return diff > 0 ? diff : diff + WorldClock.MinutesPerDay;
        }

        public static int Day(long totalMinutes) => (int)(totalMinutes / WorldClock.MinutesPerDay) + 1;

        public static string SeasonName(Season season) => season switch
        {
            Season.Spring => "봄",
            Season.Summer => "여름",
            Season.Autumn => "가을",
            Season.Winter => "겨울",
            _ => season.ToString()
        };
    }
}
