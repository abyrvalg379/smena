using System;
using System.IO;
using System.Linq;
using SMENA.Models;
using SMENA.Services;
using Xunit;

namespace SMENA.Tests
{
    public class StoresTests
    {
        private static string NewDir()
        {
            var dir = Path.Combine(Path.GetTempPath(), "smena_stores_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        [Fact]
        public void TimeLog_CorruptFile_KeepsCopyLogsAndDoesNotLoseBytes()
        {
            var dir = NewDir();
            try
            {
                var path = Path.Combine(dir, "blocks.json");
                const string broken = "{ not json !!!";
                File.WriteAllText(path, broken);

                var log = new TimeLog(dir);

                Assert.Empty(log.Blocks);
                var kept = Directory.GetFiles(dir, "blocks.json.corrupt-*");
                Assert.Single(kept);
                Assert.Equal(broken, File.ReadAllText(kept[0]));
                Assert.Contains("blocks.json", File.ReadAllText(Path.Combine(dir, "error.log")));

                // the next save writes a fresh file; the original bytes stay in the corrupt copy
                log.Save();
                Assert.True(File.Exists(path));
                Assert.Equal(broken, File.ReadAllText(kept[0]));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void TaskStore_CorruptFile_KeepsCopyAndStartsEmpty()
        {
            var dir = NewDir();
            try
            {
                var path = Path.Combine(dir, "tasks.json");
                const string broken = "{\"Projects\": [ {\"Name\": ";
                File.WriteAllText(path, broken);

                var store = new TaskStore(dir);

                Assert.Empty(store.Projects);
                Assert.Empty(store.Tasks);
                Assert.Empty(store.Rules);
                var kept = Directory.GetFiles(dir, "tasks.json.corrupt-*");
                Assert.Single(kept);
                Assert.Equal(broken, File.ReadAllText(kept[0]));
                Assert.Contains("tasks.json", File.ReadAllText(Path.Combine(dir, "error.log")));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void ConfigManager_CorruptFile_FallsBackToDefaultsAndKeepsCopy()
        {
            var dir = NewDir();
            try
            {
                var path = Path.Combine(dir, "settings.json");
                const string broken = "not json";
                File.WriteAllText(path, broken);

                var cfg = new ConfigManager(dir);

                Assert.NotNull(cfg.Current);
                var kept = Directory.GetFiles(dir, "settings.json.corrupt-*");
                Assert.Single(kept);
                Assert.Equal(broken, File.ReadAllText(kept[0]));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void HealthyStores_RoundTrip()
        {
            var dir = NewDir();
            try
            {
                var store = new TaskStore(dir);
                var p = new Project { Name = "P" };
                var t = new TrackedTask { ProjectId = p.Id, Name = "TB-3", Keywords = "tb3, tb 3" };
                store.Projects.Add(p);
                store.Tasks.Add(t);
                store.Rules.Add(new Rule { TaskId = t.Id, ProcessRegex = "blender" });
                store.Save();

                var reloaded = new TaskStore(dir);
                Assert.Single(reloaded.Projects, x => x.Name == "P");
                Assert.Single(reloaded.Tasks, x => x.Name == "TB-3");
                Assert.Single(reloaded.Rules, x => x.ProcessRegex == "blender");
                Assert.Empty(Directory.GetFiles(dir, "*.corrupt-*"));
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
