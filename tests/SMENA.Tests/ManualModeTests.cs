using System;
using System.IO;
using System.Linq;
using SMENA.Models;
using SMENA.Services;
using SMENA.ViewModels;
using Xunit;

namespace SMENA.Tests
{
    // manual must be LOUD: the working card names its task while auto capture sleeps,
    // nothing touches the log until the stop, and the stop writes exactly one offset block
    public class ManualModeTests : IDisposable
    {
        private readonly string _dir;
        private readonly ConfigManager _config;
        private readonly TaskStore _store;
        private readonly TimeLog _log;
        private readonly MainViewModel _vm;

        public ManualModeTests()
        {
            _dir = Path.Combine(Path.GetTempPath(), "smena_manual_" + Guid.NewGuid().ToString("N"));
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

        [Fact]
        public void Manual_Running_Names_Task_And_Touches_Nothing()
        {
            var proj = new Project { Name = "P" };
            var task = new TrackedTask { ProjectId = proj.Id, Name = "fw189" };
            _store.Projects.Add(proj);
            _store.Tasks.Add(task);
            _store.Save();

            Assert.True(_vm.StartManualWithOffset(task.Id, "01:30"));

            Assert.True(_vm.IsManual);
            Assert.Contains("STOP MANUAL", _vm.ManualButtonText);
            Assert.Equal("fw189", _vm.WorkingTaskName);      // hero names the manual task
            Assert.Equal("0m", _vm.TodayTotal);              // totals stay closed-only
            Assert.DoesNotContain(_log.Blocks, b => b.IsOpen);   // no phantom block in the log
        }

        [Fact]
        public void Stop_Manual_Writes_Exactly_One_Offset_Block()
        {
            var proj = new Project { Name = "P" };
            var task = new TrackedTask { ProjectId = proj.Id, Name = "fw189" };
            _store.Projects.Add(proj);
            _store.Tasks.Add(task);
            _store.Save();

            var before = DateTime.Now;
            Assert.True(_vm.StartManualWithOffset(task.Id, "01:00"));
            _vm.StopManualNow();

            var block = Assert.Single(_log.Blocks.Where(b => b.Process == "manual"));
            Assert.Equal(task.Id, block.TaskId);
            Assert.Equal(TimeSpan.FromMinutes(60), TimeSpan.FromTicks((block.End - block.Start).Ticks).RoundToMinutes());
            Assert.InRange(block.Start, before.AddHours(-1).AddMinutes(-1), before.AddHours(-1).AddMinutes(1));
            Assert.False(_vm.IsManual);
        }

        [Fact]
        public void Pausing_During_Manual_Saves_The_Block_Instead_Of_Dropping_It()
        {
            var proj = new Project { Name = "P" };
            var task = new TrackedTask { ProjectId = proj.Id, Name = "fw189" };
            _store.Projects.Add(proj);
            _store.Tasks.Add(task);
            _store.Save();

            Assert.True(_vm.StartManualWithOffset(task.Id, "01:00"));
            _vm.TogglePause();

            var block = Assert.Single(_log.Blocks.Where(b => b.Process == "manual"));
            Assert.Equal(task.Id, block.TaskId);
            Assert.Equal(TimeSpan.FromMinutes(60), TimeSpan.FromTicks((block.End - block.Start).Ticks).RoundToMinutes());
            Assert.False(_vm.IsManual);
            Assert.True(_vm.IsPaused);
        }
    }

    internal static class TimeSpanTestExt
    {
        public static TimeSpan RoundToMinutes(this TimeSpan t) => TimeSpan.FromMinutes(Math.Round(t.TotalMinutes));
    }
}
