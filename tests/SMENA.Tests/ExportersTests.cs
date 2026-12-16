using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using SMENA.Models;
using SMENA.Services;
using Xunit;

namespace SMENA.Tests
{
    public class ExportersTests
    {
        private static string NewDir()
        {
            var dir = Path.Combine(Path.GetTempPath(), "smena_export_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        [Fact]
        public void WriteJson_EscapesQuotesBackslashesTabsAndNewlines()
        {
            var dir = NewDir();
            try
            {
                var path = Path.Combine(dir, "blocks.json");
                var t0 = new DateTime(2026, 12, 16, 9, 0, 0);
                var id = Guid.NewGuid();
                var blocks = new List<ActivityBlock>
                {
                    new ActivityBlock
                    {
                        Start = t0, End = t0.AddMinutes(30), Process = "Blender",
                        Title = "scene \"A\"\tpath\\file.blend", Note = "line1\nline2", TaskId = id
                    }
                };

                Exporters.WriteJson(path, blocks, _ => ("Task \"X\"", "Proj\\Y"));

                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                var el = doc.RootElement[0];
                Assert.Equal("Task \"X\"", el.GetProperty("task").GetString());
                Assert.Equal("Proj\\Y", el.GetProperty("project").GetString());
                Assert.Equal("scene \"A\"\tpath\\file.blend", el.GetProperty("file").GetString());
                Assert.Equal("line1\nline2", el.GetProperty("note").GetString());
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void WriteTreeJson_EscapesStringsAsJson_NotCsv()
        {
            var dir = NewDir();
            try
            {
                var path = Path.Combine(dir, "tree.json");
                var rows = new List<(string Project, string Task, string Phase, double Minutes)>
                {
                    ("Proj \"P\"\\1", "Task | X", "phase\t1", 90)
                };

                Exporters.WriteTreeJson(path, rows);

                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                var el = doc.RootElement[0];
                Assert.Equal("Proj \"P\"\\1", el.GetProperty("project").GetString());
                Assert.Equal("Task | X", el.GetProperty("task").GetString());
                Assert.Equal("phase\t1", el.GetProperty("phase").GetString());
                Assert.Equal(90, el.GetProperty("minutes").GetDouble());
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void WriteTreeMd_KeepsPipesAndLineBreaksOutOfTheTable()
        {
            var dir = NewDir();
            try
            {
                var path = Path.Combine(dir, "tree.md");
                var rows = new List<(string Project, string Task, string Phase, double Minutes)>
                {
                    ("P", "Task | X\nY", "ph|ase", 30)
                };

                Exporters.WriteTreeMd(path, rows, "Week");

                var md = File.ReadAllText(path);
                Assert.Contains("| P | Task \\| X Y | ph\\|ase | 30 | 0.50 |", md);
                // header + separator + one row + total = 5 lines, the row did not split
                Assert.Equal(5, md.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void WriteCsv_QuotesCommasQuotesAndLineBreaks()
        {
            var dir = NewDir();
            try
            {
                var path = Path.Combine(dir, "report.csv");
                var t0 = new DateTime(2026, 12, 16, 9, 0, 0);
                var blocks = new List<ActivityBlock>
                {
                    new ActivityBlock { Start = t0, End = t0.AddMinutes(45), TaskId = null }
                };

                Exporters.WriteCsv(path, blocks, _ => ("A, \"B\"", "Proj"));

                var csv = File.ReadAllText(path);
                Assert.Contains(",\"A, \"\"B\"\"\",45,0.75,1", csv);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void IsNewer_ComparesTagsAgainstAssemblyVersion()
        {
            Assert.True(UpdateChecker.IsNewer("v0.36", new Version(0, 35)));
            Assert.True(UpdateChecker.IsNewer("0.35.1", new Version(0, 35)));
            Assert.False(UpdateChecker.IsNewer("v0.35", new Version(0, 35)));
            Assert.False(UpdateChecker.IsNewer("garbage", new Version(0, 35)));
            Assert.False(UpdateChecker.IsNewer(null!, new Version(0, 35)));
        }
    }
}
