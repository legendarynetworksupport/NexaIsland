using NexaIsland.Core.Tasks;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class TaskRecurrenceSchedulerTests
{
    [Fact]
    public void DailyRecurrenceKeepsTimeAndMovesToNextDay()
    {
        var due = new DateTime(2026, 12, 5, 17, 0, 0);
        var completed = new DateTime(2026, 12, 5, 18, 30, 0);

        var next = TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.Daily, completed);

        Assert.Equal(new DateTime(2026, 12, 6, 17, 0, 0), next);
    }

    [Fact]
    public void DailyRecurrenceSkipsMissedOccurrences()
    {
        var due = new DateTime(2026, 12, 1, 9, 15, 0);
        var completed = new DateTime(2026, 12, 5, 10, 0, 0);

        var next = TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.Daily, completed);

        Assert.Equal(new DateTime(2026, 12, 6, 9, 15, 0), next);
    }

    [Fact]
    public void WeeklyRecurrenceSkipsMissedOccurrences()
    {
        var due = new DateTime(2026, 12, 1, 9, 0, 0);
        var completed = new DateTime(2026, 12, 17, 10, 0, 0);

        var next = TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.Weekly, completed);

        Assert.Equal(new DateTime(2026, 12, 22, 9, 0, 0), next);
    }

    [Fact]
    public void MonthlyRecurrenceKeepsAnchorDayAcrossShortMonths()
    {
        var due = new DateTime(2027, 1, 30, 10, 0, 0);
        var completed = new DateTime(2027, 2, 1, 8, 0, 0);

        var next = TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.Monthly, completed, monthDay: 30);

        Assert.Equal(new DateTime(2027, 2, 28, 10, 0, 0), next);
    }

    [Fact]
    public void MonthlyRecurrenceRestoresAnchorDayAfterFebruary()
    {
        var due = new DateTime(2027, 2, 28, 10, 0, 0);
        var completed = new DateTime(2027, 3, 1, 8, 0, 0);

        var next = TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.Monthly, completed, monthDay: 30);

        Assert.Equal(new DateTime(2027, 3, 30, 10, 0, 0), next);
    }

    [Fact]
    public void DisabledOrUndatedTasksDoNotCreateOccurrences()
    {
        var due = new DateTime(2026, 12, 5, 9, 0, 0);
        var completed = new DateTime(2026, 12, 5, 10, 0, 0);

        Assert.Null(TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.None, completed));
        Assert.Null(TaskRecurrenceScheduler.GetNextDue(null, TaskRecurrence.Daily, completed));

    [Fact]
    public void DailyRecurrenceKeepsTheFirstOccurrenceWhenCompletedEarly()
    {
        var due = new DateTime(2026, 12, 10, 9, 0, 0);
        var completed = new DateTime(2026, 12, 5, 10, 0, 0);

        var next = TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.Daily, completed);

        Assert.Equal(due, next);
    }

    [Fact]
    public void WeeklyRecurrenceKeepsTheFirstOccurrenceWhenCompletedEarly()
    {
        var due = new DateTime(2026, 12, 8, 9, 0, 0);
        var completed = new DateTime(2026, 12, 5, 10, 0, 0);

        var next = TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.Weekly, completed);

        Assert.Equal(due, next);
    }

    [Fact]
    public void MonthlyRecurrenceKeepsTheFirstOccurrenceWhenCompletedEarly()
    {
        var due = new DateTime(2027, 1, 31, 9, 0, 0);
        var completed = new DateTime(2027, 1, 5, 10, 0, 0);

        var next = TaskRecurrenceScheduler.GetNextDue(due, TaskRecurrence.Monthly, completed, monthDay: 31);

        Assert.Equal(due, next);
    }
    }
}
