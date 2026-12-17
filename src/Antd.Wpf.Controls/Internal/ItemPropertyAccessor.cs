using System;
using System.Collections.Generic;
using System.Reflection;

namespace Antd.Wpf.Controls.Internal
{
    /// <summary>
    /// Cached property-path reader shared by data-bound controls (Select, TagStrip, etc.).
    /// Supports simple names ("Name") and dotted paths ("Department.Name") without repeating
    /// reflection lookups on every item during filtering or display.
    /// </summary>
    internal static class ItemPropertyAccessor
    {
        private static readonly object SyncRoot = new object();
        private static readonly Dictionary<CacheKey, PropertyInfo[]> Cache = new Dictionary<CacheKey, PropertyInfo[]>();

        public static object ReadValue(object item, string path)
        {
            if (item == null || string.IsNullOrEmpty(path)) return item;

            PropertyInfo[] chain = ResolveChain(item.GetType(), path);
            if (chain == null) return null;

            object current = item;
            for (int i = 0; i < chain.Length; i++)
            {
                if (current == null) return null;
                current = chain[i].GetValue(current, null);
            }
            return current;
        }

        public static string ReadText(object item, string path)
        {
            if (item == null) return string.Empty;
            if (string.IsNullOrEmpty(path))
            {
                string s = item as string;
                return s ?? item.ToString();
            }

            PropertyInfo[] chain = ResolveChain(item.GetType(), path);
            if (chain == null) return item.ToString();

            object current = item;
            for (int i = 0; i < chain.Length; i++)
            {
                if (current == null) return string.Empty;
                current = chain[i].GetValue(current, null);
            }
            return current == null ? string.Empty : current.ToString();
        }

        private static PropertyInfo[] ResolveChain(Type rootType, string path)
        {
            var key = new CacheKey(rootType, path);
            lock (SyncRoot)
            {
                PropertyInfo[] cached;
                if (Cache.TryGetValue(key, out cached)) return cached;
            }

            string[] segments = path.Split('.');
            var chain = new PropertyInfo[segments.Length];
            Type currentType = rootType;

            for (int i = 0; i < segments.Length; i++)
            {
                if (currentType == null) { chain = null; break; }
                PropertyInfo prop = currentType.GetProperty(segments[i], BindingFlags.Public | BindingFlags.Instance);
                if (prop == null) { chain = null; break; }
                chain[i] = prop;
                currentType = prop.PropertyType;
            }

            lock (SyncRoot)
            {
                Cache[key] = chain;
            }
            return chain;
        }

        private struct CacheKey : IEquatable<CacheKey>
        {
            private readonly Type _type;
            private readonly string _path;

            public CacheKey(Type type, string path)
            {
                _type = type;
                _path = path;
            }

            public bool Equals(CacheKey other)
            {
                return ReferenceEquals(_type, other._type) && string.Equals(_path, other._path, StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is CacheKey && Equals((CacheKey)obj);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = _type == null ? 0 : _type.GetHashCode();
                    return (h * 397) ^ (_path == null ? 0 : StringComparer.Ordinal.GetHashCode(_path));
                }
            }
        }
    }
}
