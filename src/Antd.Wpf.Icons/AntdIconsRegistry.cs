using System;
using System.Collections.Generic;
using System.Reflection;

namespace Antd.Wpf.Icons
{
    /// <summary>
    /// Lookup extension point for icon packs outside the core assembly.
    ///
    /// The core package carries the icons the library itself draws plus a common set; the extended
    /// pack registers the rest at load time. Registration is by name, so a core-only build returns
    /// null for an extended icon instead of failing to compile.
    /// </summary>
    public static partial class AntdIcons
    {
        private static readonly Dictionary<string, string> External =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static bool _packProbed;

        /// <summary>Adds icon path data from another pack. Later registrations win.</summary>
        public static void RegisterExternal(string name, string pathData)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(pathData)) return;

            External[name] = pathData;
            if (Cache.ContainsKey(name)) Cache.Remove(name);
        }

        /// <summary>Names supplied by external packs.</summary>
        public static IEnumerable<string> ExternalNames
        {
            get { return External.Keys; }
        }

        /// <summary>True once an external pack answered a lookup.</summary>
        public static bool HasExternalPack
        {
            get { return External.Count > 0; }
        }

        /// <summary>
        /// Loads the extended pack if the application referenced it. Resolved by name so the core
        /// package keeps no compile-time dependency on the optional one.
        /// </summary>
        internal static bool ResolveExternal(string name)
        {
            if (External.ContainsKey(name)) return true;
            if (_packProbed) return false;

            _packProbed = true;

            Type pack = Type.GetType("Antd.Wpf.Icons.Extended.IconPack, Antd.Wpf.Icons.Extended", false);
            if (pack == null) return false;

            MethodInfo register = pack.GetMethod("EnsureRegistered", BindingFlags.Public | BindingFlags.Static);
            if (register != null) register.Invoke(null, null);

            return External.ContainsKey(name);
        }

        /// <summary>Path data for an external icon, or null.</summary>
        internal static string ExternalData(string name)
        {
            if (name == null) return null;

            string data;
            if (External.TryGetValue(name, out data)) return data;

            return ResolveExternal(name) && External.TryGetValue(name, out data) ? data : null;
        }
    }
}
