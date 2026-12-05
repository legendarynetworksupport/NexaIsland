using NexaIsland.Core.Tasks;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class QuickTaskEntryParserTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 8, 0, 0);

    [Fact]
    public void ParsesTomorrowAndTime()
    {
        var result = QuickTaskEntryParser.Parse("Gửi báo cáo #tomorrow @09:30", Now);

        Assert.Equal("Gửi báo cáo", result.Title);
        Assert.Equal(new DateTime(2026, 12, 6, 9, 30, 0), result.DueAt);
        Assert.Equal(new TimeOnly(9, 30), result.TimeOfDay);
    }

    [Fact]
    public void ParsesTodayWithDefaultEndOfDayTime()
    {
        var result = QuickTaskEntryParser.Parse("Họp nhóm #today", Now);

        Assert.Equal("Họp nhóm", result.Title);
        Assert.Equal(new DateTime(2026, 12, 5, 17, 0, 0), result.DueAt);
    }

    [Fact]
    public void ParsesIsoDateAndTime()
    {
        var result = QuickTaskEntryParser.Parse("Thanh toán hóa đơn #2026-12-15 @7:05", Now);

        Assert.Equal("Thanh toán hóa đơn", result.Title);
        Assert.Equal(new DateTime(2026, 12, 15, 7, 5, 0), result.DueAt);
    }

    [Fact]
    public void TimeWithoutDateMeansToday()
    {
        var result = QuickTaskEntryParser.Parse("Gọi khách hàng @14:00", Now);

        Assert.Equal("Gọi khách hàng", result.Title);
        Assert.Equal(new DateTime(2026, 12, 5, 14, 0, 0), result.DueAt);
    }

    [Fact]
    public void OrdinaryTaskHasNoDueDate()
    {
        var result = QuickTaskEntryParser.Parse("Viết tài liệu", Now);

        Assert.Equal("Viết tài liệu", result.Title);
        Assert.Null(result.DueAt);
    }

    [Fact]
    public void InvalidDateTokenIsPreserved()
    {
        var result = QuickTaskEntryParser.Parse("Task #2026-13-99", Now);

        Assert.Equal("Task #2026-13-99", result.Title);
        Assert.Null(result.DueAt);
    }

    [Fact]
    public void InvalidTimeTokenIsPreserved()
    {
        var result = QuickTaskEntryParser.Parse("Task #today @29:70", Now);

        Assert.Equal("Task #today @29:70", result.Title);
        Assert.Null(result.DueAt);
    }

    [Fact]
    public void EmptyTaskRemainsEmpty()
    {
        var result = QuickTaskEntryParser.Parse("   ", Now);
        Assert.Equal(string.Empty, result.Title);
        Assert.Null(result.DueAt);
    }
}
