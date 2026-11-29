using Game.UI;
using NUnit.Framework;

public sealed class CheatTimeMathTests
{
    [Test]
    public void MinutesUntil_LaterToday_IsTheGap()
    {
        long now = 1440 * 2 + 8 * 60; // 3일차 08:00
        Assert.AreEqual(4 * 60 + 30, CheatTimeMath.MinutesUntil(now, 12, 30));
    }

    [Test]
    public void MinutesUntil_EarlierOrSameTime_GoesToNextDay()
    {
        long now = 20 * 60;
        Assert.AreEqual(10 * 60, CheatTimeMath.MinutesUntil(now, 6, 0));
        Assert.AreEqual(1440, CheatTimeMath.MinutesUntil(now, 20, 0));
    }

    [Test]
    public void MinutesUntil_ClampsOutOfRangeInput()
    {
        Assert.AreEqual(23 * 60 + 59, CheatTimeMath.MinutesUntil(0, 99, 99));
    }

    [Test]
    public void Day_StartsAtOne()
    {
        Assert.AreEqual(1, CheatTimeMath.Day(0));
        Assert.AreEqual(2, CheatTimeMath.Day(1440));
    }
}
