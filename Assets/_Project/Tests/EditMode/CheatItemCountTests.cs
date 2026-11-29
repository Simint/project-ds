using Game.UI;
using NUnit.Framework;

public sealed class CheatItemCountTests
{
    [Test]
    public void Parse_NotANumberOrEmpty_FallsBackToMin()
    {
        Assert.AreEqual(CheatItemCount.Min, CheatItemCount.Parse(""));
        Assert.AreEqual(CheatItemCount.Min, CheatItemCount.Parse("abc"));
        Assert.AreEqual(CheatItemCount.Min, CheatItemCount.Parse("-5"));
    }

    [Test]
    public void Parse_ValidNumber_ReturnsIt()
    {
        Assert.AreEqual(7, CheatItemCount.Parse("7"));
    }

    [Test]
    public void Clamp_KeepsWithinMinAndMax()
    {
        Assert.AreEqual(CheatItemCount.Min, CheatItemCount.Clamp(0));
        Assert.AreEqual(CheatItemCount.Max, CheatItemCount.Clamp(CheatItemCount.Max + 1));
        Assert.AreEqual(CheatItemCount.Max, CheatItemCount.Parse("99999999999"));
    }
}
