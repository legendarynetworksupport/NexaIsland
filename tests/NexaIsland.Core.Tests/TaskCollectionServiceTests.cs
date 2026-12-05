using NexaIsland.Core.Models;
using NexaIsland.Core.Tasks;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class TaskCollectionServiceTests
{
    [Fact]
    public void TrySaveAddsTrimmedTaskAtTheTop()
    {
        var tasks = new List<IslandTask>();

        var saved = TaskCollectionService.TrySave(
            tasks, null, "  Prepare report  ", null, TaskRecurrence.None, out var task);

        Assert.True(saved);
        Assert.NotNull(task);
        Assert.Equal("Prepare report", task.Title);
        Assert.Same(task, tasks[0]);
        Assert.Single(tasks);
    }

    [Fact]
    public void TrySaveRejectsBlankTitleAndRecurringTaskWithoutDueDate()
    {
        var tasks = new List<IslandTask>();

        Assert.False(TaskCollectionService.TrySave(
            tasks, null, "  ", null, TaskRecurrence.None, out _));
        Assert.False(TaskCollectionService.TrySave(
            tasks, null, "Daily review", null, TaskRecurrence.Daily, out _));
        Assert.Empty(tasks);
    }

    [Fact]
    public void TrySaveSetsMonthlyAnchorFromDueDate()
    {
        var tasks = new List<IslandTask>();
        var due = new DateTime(2027, 1, 31, 9, 0, 0);

        Assert.True(TaskCollectionService.TrySave(
            tasks, null, "Monthly review", due, TaskRecurrence.Monthly, out var task));

        Assert.NotNull(task);
        Assert.Equal(31, task.RecurrenceDayOfMonth);
    }

    [Fact]
    public void EditingMonthlyTaskKeepsAnchorWhenDateIsUnchanged()
    {
        var due = new DateTime(2027, 2, 28, 9, 0, 0);
        var task = new IslandTask
        {
            Title = "Monthly review",
            DueAt = due,
            Recurrence = TaskRecurrence.Monthly,
            RecurrenceDayOfMonth = 31,
            ReminderShown = true
        };
        var tasks = new List<IslandTask> { task };

        Assert.True(TaskCollectionService.TrySave(
            tasks, task.Id, "Renamed review", due, TaskRecurrence.Monthly, out var saved));

        Assert.Same(task, saved);
        Assert.Equal(31, task.RecurrenceDayOfMonth);
        Assert.False(task.ReminderShown);
        Assert.Equal("Renamed review", task.Title);
    }

    [Fact]
    public void EditingTaskWithDifferentDueDateResetsMonthlyAnchor()
    {
        var task = new IslandTask
        {
            DueAt = new DateTime(2027, 2, 28, 9, 0, 0),
            Recurrence = TaskRecurrence.Monthly,
            RecurrenceDayOfMonth = 31
        };
        var tasks = new List<IslandTask> { task };
        var newDue = new DateTime(2027, 3, 15, 11, 0, 0);

        Assert.True(TaskCollectionService.TrySave(
            tasks, task.Id, "Changed date", newDue, TaskRecurrence.Monthly, out _));

        Assert.Equal(15, task.RecurrenceDayOfMonth);
        Assert.Equal(newDue, task.DueAt);
    }

    [Fact]
    public void TrySaveRejectsUnknownEditIdWithoutCreatingDuplicate()
    {
        var tasks = new List<IslandTask>();
        Assert.False(TaskCollectionService.TrySave(
            tasks, Guid.NewGuid(), "No duplicate", DateTime.Today, TaskRecurrence.None, out _));
        Assert.Empty(tasks);
    }

    [Fact]
    public void FilterReturnsAllOpenAndDoneTasks()
    {
        var open = new IslandTask { Title = "Open" };
        var done = new IslandTask { Title = "Done", IsDone = true };
        var tasks = new[] { open, done };

        Assert.Equal(new[] { open, done }, TaskCollectionService.Filter(tasks, TaskListFilter.All));
        Assert.Equal(new[] { open }, TaskCollectionService.Filter(tasks, TaskListFilter.Open));
        Assert.Equal(new[] { done }, TaskCollectionService.Filter(tasks, TaskListFilter.Done));
    }

    [Fact]
    public void CompletingRecurringTaskKeepsHistoryAndCreatesExactlyOneNextTask()
    {
        var due = new DateTime(2026, 12, 5, 9, 0, 0);
        var task = new IslandTask
        {
            Title = "Daily review",
            DueAt = due,
            Recurrence = TaskRecurrence.Daily
        };
        var tasks = new List<IslandTask> { task };
        var completedAt = new DateTime(2026, 12, 5, 10, 0, 0);

        var result = TaskCollectionService.SetCompleted(tasks, task.Id, true, completedAt);

        Assert.True(result.Changed);
        Assert.True(task.IsDone);
        Assert.Same(task, tasks[1]);
        Assert.NotNull(result.NextOccurrence);
        Assert.Equal(new DateTime(2026, 12, 6, 9, 0, 0), result.NextOccurrence.DueAt);
        Assert.Equal(task.Title, result.NextOccurrence.Title);
        Assert.Equal(task.Recurrence, result.NextOccurrence.Recurrence);
        Assert.Equal(2, tasks.Count);
    }

    [Fact]
    public void CompletingSameTaskTwiceDoesNotCreateDuplicateOccurrence()
    {
        var task = new IslandTask
        {
            Title = "Weekly report",
            DueAt = new DateTime(2026, 12, 1, 9, 0, 0),
            Recurrence = TaskRecurrence.Weekly
        };
        var tasks = new List<IslandTask> { task };
        var completedAt = new DateTime(2026, 12, 2, 10, 0, 0);

        var first = TaskCollectionService.SetCompleted(tasks, task.Id, true, completedAt);
        var second = TaskCollectionService.SetCompleted(tasks, task.Id, true, completedAt);

        Assert.True(first.Changed);
        Assert.False(second.Changed);
        Assert.Equal(2, tasks.Count);
    }

    [Fact]
    public void CompletingTaskEarlyKeepsUpcomingOccurrence()
    {
        var due = new DateTime(2026, 12, 10, 9, 0, 0);
        var task = new IslandTask { Title = "Upcoming", DueAt = due, Recurrence = TaskRecurrence.Daily };
        var tasks = new List<IslandTask> { task };

        var result = TaskCollectionService.SetCompleted(
            tasks, task.Id, true, new DateTime(2026, 12, 5, 10, 0, 0));

        Assert.Equal(due, result.NextOccurrence?.DueAt);
    }

    [Fact]
    public void UncompletingTaskDoesNotCreateOccurrence()
    {
        var task = new IslandTask { Title = "Done", IsDone = true };
        var tasks = new List<IslandTask> { task };

        var result = TaskCollectionService.SetCompleted(tasks, task.Id, false, DateTime.Now);

        Assert.True(result.Changed);
        Assert.Null(result.NextOccurrence);
        Assert.False(task.IsDone);
        Assert.Single(tasks);
    }

    [Fact]
    public void MarkDueRemindersShownMarksOnlyPendingDueTasks()
    {
        var overdue = new IslandTask { Title = "Overdue", DueAt = new DateTime(2026, 12, 4, 9, 0, 0) };
        var alreadyShown = new IslandTask { Title = "Shown", DueAt = new DateTime(2026, 12, 4), ReminderShown = true };
        var done = new IslandTask { Title = "Done", DueAt = new DateTime(2026, 12, 4), IsDone = true };
        var future = new IslandTask { Title = "Future", DueAt = new DateTime(2026, 12, 6) };
        var undated = new IslandTask { Title = "Undated" };
        var tasks = new List<IslandTask> { overdue, alreadyShown, done, future, undated };

        var due = TaskCollectionService.MarkDueRemindersShown(tasks, new DateTime(2026, 12, 5));

        Assert.Equal(new[] { overdue }, due);
        Assert.True(overdue.ReminderShown);
        Assert.False(future.ReminderShown);
        Assert.Null(TaskCollectionService.GetNextReminderAt(tasks.Where(task => task.Title == "Undated")));
        Assert.Equal(future.DueAt, TaskCollectionService.GetNextReminderAt(tasks));
    }

    [Fact]
    public void RemoveDeletesOnlyRequestedTask()
    {
        var first = new IslandTask { Title = "First" };
        var second = new IslandTask { Title = "Second" };
        var tasks = new List<IslandTask> { first, second };

        Assert.True(TaskCollectionService.Remove(tasks, first.Id));
        Assert.False(TaskCollectionService.Remove(tasks, Guid.NewGuid()));
        Assert.Single(tasks);
        Assert.Same(second, tasks[0]);
    }

    [Fact]
    public void NormalizePreservesLegacyTasksAndRepairsRecurrenceFields()
    {
        var legacy = new IslandTask { Title = "Legacy", DueAt = new DateTime(2026, 12, 5) };
        var badEnum = new IslandTask { Title = "Bad enum", DueAt = DateTime.Today, Recurrence = (TaskRecurrence)99 };
        var monthly = new IslandTask { Title = "Monthly", DueAt = new DateTime(2027, 2, 28), Recurrence = TaskRecurrence.Monthly };
        var undated = new IslandTask { Title = "Undated", Recurrence = TaskRecurrence.Weekly };
        IslandTask? blank = new() { Title = " " };

        var result = TaskCollectionService.Normalize([legacy, badEnum, monthly, undated, blank, null]);

        Assert.Equal(4, result.Count);
        Assert.Equal(TaskRecurrence.None, result[0].Recurrence);
        Assert.Equal(TaskRecurrence.None, result[1].Recurrence);
        Assert.Equal(28, result[2].RecurrenceDayOfMonth);
        Assert.Equal(TaskRecurrence.None, result[3].Recurrence);
    }
}
