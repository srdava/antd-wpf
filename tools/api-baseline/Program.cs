using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace ApiBaseline
{
    /// <summary>
    /// Writes a sorted snapshot of the public API of the four packages and can diff against it.
    ///
    ///   dotnet run --project tools/api-baseline                          # write docs/api/baseline.txt
    ///   dotnet run --project tools/api-baseline -- --check               # fail when the surface shrank
    ///   dotnet run --project tools/api-baseline -- --check --config Release
    ///
    /// Removal or signature change of a public member is a breaking change in a 2.0 line, so the
    /// check prints added / removed entries separately and fails on anything removed.
    ///
    /// Compiler generated types are skipped: XamlGeneratedNamespace.GeneratedInternalTypeHelper is
    /// emitted only in some build configurations, and recording it made the baseline flap between
    /// Debug and Release on every other CI run.
    /// </summary>
    internal static class Program
    {
        private static readonly string[] Assemblies =
        {
            "Antd.Wpf.Tokens", "Antd.Wpf.Theme", "Antd.Wpf.Icons", "Antd.Wpf.Controls"
        };

        private static int Main(string[] args)
        {
            string root = FindRoot();
            if (root == null)
            {
                Console.WriteLine("cannot locate the repository root");
                return 2;
            }

            bool check = args.Any(a => string.Equals(a, "--check", StringComparison.OrdinalIgnoreCase));
            string config = ReadOption(args, "--config");
            if (config != null && !string.Equals(config, "Release", StringComparison.OrdinalIgnoreCase)
                               && !string.Equals(config, "Debug", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("--config must be Release or Debug");
                return 2;
            }

            string baselinePath = Path.Combine(root, "docs", "api", "baseline.txt");
            List<string> current = Collect(root, config);

            if (!check)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(baselinePath));
                File.WriteAllLines(baselinePath, current, new UTF8Encoding(false));
                Console.WriteLine("api baseline: " + current.Count + " entries -> " + baselinePath);
                return 0;
            }

            if (!File.Exists(baselinePath))
            {
                Console.WriteLine("api baseline missing; run without --check first");
                return 2;
            }

            var baseline = new HashSet<string>(File.ReadAllLines(baselinePath), StringComparer.Ordinal);
            var now = new HashSet<string>(current, StringComparer.Ordinal);

            List<string> added = current.Where(l => !baseline.Contains(l)).ToList();
            List<string> removed = baseline.Where(l => !now.Contains(l)).ToList();

            if (added.Count == 0 && removed.Count == 0)
            {
                Console.WriteLine("api baseline: " + current.Count + " entries, unchanged");
                return 0;
            }

            Console.WriteLine("api baseline changed: +" + added.Count + " / -" + removed.Count);
            foreach (string line in added.Take(40)) Console.WriteLine("  + " + line);
            foreach (string line in removed.Take(40)) Console.WriteLine("  - " + line);

            if (removed.Count > 0)
            {
                Console.WriteLine("RESULT: FAIL (public API removed or changed)");
                return 1;
            }

            Console.WriteLine("RESULT: PASS (additions only; re-run without --check to accept)");
            return 0;
        }

        private static string ReadOption(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            }

            return null;
        }

        private static List<string> Collect(string root, string config)
        {
            var lines = new List<string>();

            foreach (string name in Assemblies)
            {
                string path = FindAssembly(root, name, config);
                if (path == null)
                {
                    lines.Add("!missing " + name);
                    continue;
                }

                Assembly assembly = Assembly.LoadFrom(path);
                foreach (Type type in assembly.GetExportedTypes().OrderBy(t => t.FullName, StringComparer.Ordinal))
                {
                    if (type.IsNested && !type.IsNestedPublic) continue;
                    if (IsCompilerGenerated(type)) continue;

                    lines.Add("T:" + type.FullName);

                    foreach (PropertyInfo p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                        .OrderBy(p => p.Name, StringComparer.Ordinal))
                    {
                        string access = (p.GetGetMethod() != null ? "get;" : string.Empty)
                                      + (p.GetSetMethod() != null ? "set" : string.Empty);
                        lines.Add("P:" + type.FullName + "." + p.Name + " : " + Simple(p.PropertyType) + " [" + access.TrimEnd(';') + "]");
                    }

                    foreach (MethodInfo m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                        .Where(m => !m.IsSpecialName)
                        .OrderBy(m => m.Name, StringComparer.Ordinal)
                        .ThenBy(m => m.GetParameters().Length))
                    {
                        lines.Add("M:" + type.FullName + "." + m.Name + "(" + string.Join(", ", m.GetParameters().Select(x => Simple(x.ParameterType))) + ") -> " + Simple(m.ReturnType));
                    }

                    foreach (EventInfo e in type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                        .OrderBy(e => e.Name, StringComparer.Ordinal))
                    {
                        lines.Add("E:" + type.FullName + "." + e.Name);
                    }

                    foreach (FieldInfo f in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                        .Where(f => !f.IsSpecialName)
                        .OrderBy(f => f.Name, StringComparer.Ordinal))
                    {
                        lines.Add("F:" + type.FullName + "." + f.Name + " : " + Simple(f.FieldType));
                    }
                }
            }

            lines.Sort(StringComparer.Ordinal);
            return lines;
        }

        /// <summary>
        /// Skips what the compiler invents. WPF emits GeneratedInternalTypeHelper only when the
        /// XAML markup compiler decides it is needed, which differs between Debug and Release.
        /// </summary>
        private static bool IsCompilerGenerated(Type type)
        {
            if (string.Equals(type.Namespace, "XamlGeneratedNamespace", StringComparison.Ordinal)) return true;
            if (type.IsDefined(typeof(CompilerGeneratedAttribute), false)) return true;

            string name = type.Name;
            return name.StartsWith("<", StringComparison.Ordinal) || name.Contains("GeneratedInternalTypeHelper");
        }

        private static string FindAssembly(string root, string name, string config)
        {
            string[] tfms = { "net8.0-windows", "net8.0", "netstandard2.0" };
            string[] configs = config == null ? new[] { "Release", "Debug" } : new[] { config };

            // Newest wins when no configuration was requested: a stale Release build must not
            // shadow a fresh Debug one, otherwise the baseline silently reports "unchanged"
            // against yesterday's assembly. With --config the choice is explicit.
            string best = null;
            DateTime bestTime = DateTime.MinValue;

            foreach (string tfm in tfms)
            {
                foreach (string candidateConfig in configs)
                {
                    string candidate = Path.Combine(root, "src", name, "bin", candidateConfig, tfm, name + ".dll");
                    if (!File.Exists(candidate)) continue;

                    if (config != null)
                    {
                        Console.WriteLine("api baseline reads " + candidate);
                        return candidate;
                    }

                    DateTime stamp = File.GetLastWriteTimeUtc(candidate);
                    if (stamp < bestTime) continue;

                    best = candidate;
                    bestTime = stamp;
                }
            }

            return best;
        }

        private static string Simple(Type type)
        {
            if (type == null) return "void";
            if (!type.IsGenericType) return type.FullName ?? type.Name;

            string name = type.GetGenericTypeDefinition().FullName ?? type.Name;
            int tick = name.IndexOf('`');
            if (tick > 0) name = name.Substring(0, tick);

            return name + "<" + string.Join(",", type.GetGenericArguments().Select(Simple)) + ">";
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
