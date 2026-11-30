using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Changelog
{
    /// <summary>
    /// Builds CHANGELOG.md from conventional commits between the last tag and HEAD.
    ///
    ///   dotnet run --project tools/changelog              # write / update CHANGELOG.md
    ///   dotnet run --project tools/changelog -- --dry-run # print only
    ///
    /// Grouping follows the commit prefixes we already use; anything unclassified lands in "其它".
    /// </summary>
    internal static class Program
    {
        private static readonly (string Key, string Title)[] Groups =
        {
            ("feat", "新增"),
            ("fix", "修复"),
            ("perf", "性能"),
            ("refactor", "重构"),
            ("test", "测试"),
            ("docs", "文档")
        };

        private static int Main(string[] args)
        {
            string root = FindRoot();
            if (root == null) { Console.WriteLine("repo root not found"); return 2; }

            bool dryRun = args.Any(a => a == "--dry-run");

            string version = ReadVersion(root);
            string lastTag = Git(root, "describe --tags --abbrev=0").Trim();
            string range = string.IsNullOrEmpty(lastTag) ? "HEAD" : lastTag + "..HEAD";

            string log = Git(root, "log " + range + " --pretty=format:%s");
            var lines = log.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .ToList();

            if (lines.Count == 0)
            {
                Console.WriteLine("no commits since " + (lastTag == "" ? "the beginning" : lastTag));
                return 0;
            }

            var section = new StringBuilder();
            section.AppendLine("## " + version + " — " + DateTime.Today.ToString("yyyy-MM-dd"));
            section.AppendLine();

            foreach (var group in Groups)
            {
                var items = lines
                    .Select(l => Match(l, group.Key))
                    .Where(x => x != null)
                    .ToList();

                if (items.Count == 0) continue;

                section.AppendLine("### " + group.Title);
                section.AppendLine();
                foreach (string item in items) section.AppendLine("- " + item);
                section.AppendLine();
            }

            var other = lines.Where(l => Groups.All(g => Match(l, g.Key) == null)).ToList();
            if (other.Count > 0)
            {
                section.AppendLine("### 其它");
                section.AppendLine();
                foreach (string item in other) section.AppendLine("- " + item);
                section.AppendLine();
            }

            if (dryRun)
            {
                Console.WriteLine(section.ToString());
                return 0;
            }

            string path = Path.Combine(root, "CHANGELOG.md");
            string existing = File.Exists(path) ? File.ReadAllText(path) : string.Empty;

            if (existing.Contains("## " + version + " "))
            {
                Console.WriteLine("CHANGELOG already has " + version + "; not touching it");
                return 0;
            }

            string header = "# 更新记录\n\n由 `tools/changelog` 从 conventional commits 生成，手工改动会在下一次生成时被覆盖。\n\n";
            string body = section.ToString();

            if (existing.StartsWith("# 更新记录"))
            {
                int firstSection = existing.IndexOf("\n## ", StringComparison.Ordinal);
                existing = firstSection > 0
                    ? existing.Substring(0, firstSection + 1) + body + existing.Substring(firstSection + 1)
                    : existing.TrimEnd() + "\n\n" + body;
                File.WriteAllText(path, existing, new UTF8Encoding(false));
            }
            else
            {
                File.WriteAllText(path, header + body, new UTF8Encoding(false));
            }

            Console.WriteLine("CHANGELOG.md updated: " + version + " (" + lines.Count + " commits)");
            return 0;
        }

        private static string Match(string subject, string key)
        {
            var m = Regex.Match(subject, "^(?:" + key + ")(?:\\(([^)]*)\\))?!?:\\s*(.+)$", RegexOptions.IgnoreCase);
            if (!m.Success) return null;

            string scope = m.Groups[1].Value;
            string text = m.Groups[2].Value.Trim();
            return scope.Length > 0 ? "**" + scope + "**: " + text : text;
        }

        private static string ReadVersion(string root)
        {
            string props = Path.Combine(root, "src", "Directory.Build.props");
            if (!File.Exists(props)) return "0.0.0";

            var m = Regex.Match(File.ReadAllText(props), "<Version>([^<]+)</Version>");
            return m.Success ? m.Groups[1].Value : "0.0.0";
        }

        private static string Git(string root, string args)
        {
            var info = new ProcessStartInfo("git", args)
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                StandardOutputEncoding = Encoding.UTF8
            };

            using (var process = Process.Start(info))
            {
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return output;
            }
        }

        private static string FindRoot()
        {
            DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 8 && dir != null; i++)
            {
                if (File.Exists(Path.Combine(dir.FullName, "Antd.Wpf.sln"))) return dir.FullName;
                dir = dir.Parent;
            }
            return null;
        }
    }
}
