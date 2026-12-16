using System;
using System.IO;
using System.Linq;
using SMENA.Models;
using SMENA.Services;
using SMENA.ViewModels;
using Xunit;

namespace SMENA.Tests
{
    public class MergeUnsortedTests : IDisposable
    {
        private readonly string _dir;
        private readonly ConfigManager _config;
        private readonly TaskStore _store;
        private readonly TimeLog _log;
        private readonly MainViewModel _vm;

        public MergeUnsortedTests()
        {
            _dir = Path.Combine(Path.GetTempPath(), "smena_merge_" + Guid.NewGuid().ToString("N"));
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
        public void MergeUnsortedInto_Moves_All_Unassigned_Blocks()
        {
            var target = new TrackedTask { ProjectId = Guid.NewGuid(), Name = "fw189" };
            _store.Tasks.Add(target);
            _store.Save();

            var open = new ActivityBlock { Start = DateTime.Now.AddMinutes(-5), End = DateTime.Now, Process = "maya", IsOpen = true };
            var closed = new ActivityBlock { Start = DateTime.Now.AddHours(-2), End = DateTime.Now.AddHours(-1), Process = "chrome" };
            var assigned = new ActivityBlock { Start = DateTime.Now, End = DateTime.Now, Process = "maya", TaskId = Guid.NewGuid() };
            _log.Blocks.AddRange(new[] { open, closed, assigned });

            _vm.MergeUnsortedInto(target.Id);

            Assert.All(new[] { open, closed }, b => { Assert.Equal(target.Id, b.TaskId); Assert.Equal("manual", b.Assigned); });
            Assert.NotEqual(target.Id, assigned.TaskId);   // already assigned — untouched
        }

        [Fact]
        public void MergeUnsortedInto_Unknown_Target_Is_NoOp()
        {
            var block = new ActivityBlock { Start = DateTime.Now, End = DateTime.Now, Process = "chrome" };
            _log.Blocks.Add(block);
            _vm.MergeUnsortedInto(Guid.NewGuid());
            Assert.Null(block.TaskId);
        }
    }
}
