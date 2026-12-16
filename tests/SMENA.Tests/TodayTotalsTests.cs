using System;
using System.IO;
using System.Linq;
using SMENA.Models;
using SMENA.Services;
using SMENA.ViewModels;
using Xunit;

namespace SMENA.Tests
{
    // widget rows and dashboard numbers must agree: blocks count in full (no midnight
    // clipping), closed tasks stay visible while they own time today, deleted tasks'
    // time lands in the Unsorted row
    public class TodayTotalsTests : IDisposable
    {
        private readonly string _dir;
        private readonly ConfigManager _config;
        private readonly TaskStore _store;
        private readonly TimeLog _log;
        private readonly MainViewModel _vm;

        public TodayTotalsTests()
        {
            _dir = Path.Combine(Path.GetTempPath(), "smena_today_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _config = new ConfigManager(_dir);
            _store = new TaskStore(_dir);
            _log = new TimeLog(_dir);
            var poller = new Poller(_log, new Matcher(() => _store.ActiveTasks()), _config, _store);
            _vm = new MainViewModel(_store, _log, _config, poller);
        }

        public void Dispose()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
        }

        private TaskTimerRow Row(Guid? id) => _vm.TimerRows.First(r => r.TaskId == id);

        private static TimeSpan ParseDuration(string s)
        {
            // FormatSpan: "1h 05m" / "45m"
            var hours = s.Contains("h") ? int.Parse(s.Split('h')[0].Trim()) : 0;
            var minutes = int.Parse((s.Contains("h") ? s.Split('h')[1] : s).Replace("m", "").Trim());
            return TimeSpan.FromMinutes(hours * 60 + minutes);
        }

        [Fact]
        public void Midnight_Block_Counts_In_Full_On_Row_And_Header()
        {
            var proj = new Project { Name = "P" };
            var task = new TrackedTask { ProjectId = proj.Id, Name = "overnight" };
            _store.Projects.Add(proj);
            _store.Tasks.Add(task);
            _store.Save();

            var start = DateTime.Today.AddMinutes(-20);   // 23:40 yesterday
            var end = DateTime.Today.AddMinutes(10);      // 00:10 today
            _log.Blocks.Add(new ActivityBlock { Start = start, End = end, Process = "maya", TaskId = task.Id });
            _vm.RefreshAll();

            Assert.Equal(TimeSpan.FromMinutes(30), ParseDuration(Row(task.Id).TodayText));
            Assert.Equal(TimeSpan.FromMinutes(30), ParseDuration(_vm.TodayTotal));
        }

        [Fact]
        public void Deleted_Task_Time_Lands_In_Unsorted_Row()
        {
            var ghost = Guid.NewGuid();   // task was deleted, its blocks stay in the log
            _log.Blocks.Add(new ActivityBlock
            {
                Start = DateTime.Now.AddHours(-1), End = DateTime.Now, Process = "maya", TaskId = ghost
            });
            _vm.RefreshAll();

            Assert.Equal(TimeSpan.FromMinutes(60), ParseDuration(Row(null).TodayText));
            Assert.Equal(TimeSpan.FromMinutes(60), ParseDuration(_vm.TodayTotal));
        }

        [Fact]
        public void Archived_Task_Stays_On_Board_While_It_Has_Time_Today()
        {
            var proj = new Project { Name = "P" };
            var keep = new TrackedTask { ProjectId = proj.Id, Name = "today-only" };
            var gone = new TrackedTask { ProjectId = proj.Id, Name = "old-news" };
            _store.Projects.Add(proj);
            _store.Tasks.Add(keep);
            _store.Tasks.Add(gone);
            _store.Save();

            _log.Blocks.Add(new ActivityBlock
            {
                Start = DateTime.Now.AddHours(-2), End = DateTime.Now.AddHours(-1), Process = "maya", TaskId = keep.Id
            });
            _vm.RefreshAll();

            keep.ArchivedAt = DateTime.Now;
            gone.ArchivedAt = DateTime.Now;
            _store.Save();
            _vm.RefreshAll();

            var row = Row(keep.Id);
            Assert.True(row.Archived);
            Assert.Contains("(closed)", row.DisplayName);
            Assert.Equal(TimeSpan.FromMinutes(60), ParseDuration(row.TodayText));
            Assert.DoesNotContain(_vm.TimerRows, r => r.TaskId == gone.Id);   // no time today — no row
            Assert.Equal(TimeSpan.FromMinutes(60), ParseDuration(_vm.TodayTotal));
        }

        [Fact]
        public void Widget_Rows_Sum_To_Header_Today_Total()
        {
            var proj = new Project { Name = "P" };
            var t1 = new TrackedTask { ProjectId = proj.Id, Name = "a" };
            var t2 = new TrackedTask { ProjectId = proj.Id, Name = "b" };
            _store.Projects.Add(proj);
            _store.Tasks.Add(t1);
            _store.Tasks.Add(t2);
            _store.Save();

            _log.Blocks.AddRange(new[]
            {
                new ActivityBlock { Start = DateTime.Now.AddHours(-3), End = DateTime.Now.AddHours(-2), Process = "maya", TaskId = t1.Id },
                new ActivityBlock { Start = DateTime.Now.AddMinutes(-90), End = DateTime.Now, Process = "chrome", TaskId = t2.Id },
                new ActivityBlock { Start = DateTime.Now.AddMinutes(-50), End = DateTime.Now.AddMinutes(-10), Process = "explorer" },
                new ActivityBlock { Start = DateTime.Now.AddMinutes(-40), End = DateTime.Now.AddMinutes(-10), Process = "maya", TaskId = Guid.NewGuid() },
            });
            _vm.RefreshAll();

            var rowsSum = _vm.TimerRows.Sum(r => ParseDuration(r.TodayText).TotalMinutes);
            Assert.Equal(ParseDuration(_vm.TodayTotal).TotalMinutes, rowsSum, 1);
        }

        [Fact]
        public void Today_Card_Title_Follows_Selected_Date()
        {
            Assert.Equal("Today", _vm.TodayCardTitle);
            _vm.SelectedDate = DateTime.Today.AddDays(-1);
            Assert.NotEqual("Today", _vm.TodayCardTitle);
            Assert.Contains(DateTime.Today.AddDays(-1).ToString("dd MMM"), _vm.TodayCardTitle);
        }
    }
}
