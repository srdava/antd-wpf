using System;
using System.Collections.Generic;
using System.Windows;

namespace Antd.Wpf.Theme.Markup
{
    /// <summary>
    /// ResourceDictionary that caches loaded dictionaries per UI thread by URI so shared theme
    /// dictionaries (such as Shared.xaml) are parsed once instead of once per merging file.
    /// </summary>
    public class SharedResourceDictionary : ResourceDictionary
    {
        [ThreadStatic]
        private static Dictionary<Uri, ResourceDictionary> _cache;

        private Uri _sourceUri;

        /// <summary>Pack URI of the shared dictionary to load or reuse.</summary>
        public new Uri Source
        {
            get { return _sourceUri; }
            set
            {
                _sourceUri = value;
                if (value == null) return;

                if (_cache == null) _cache = new Dictionary<Uri, ResourceDictionary>();

                ResourceDictionary existing;
                if (_cache.TryGetValue(value, out existing))
                {
                    MergedDictionaries.Add(existing);
                    return;
                }

                base.Source = value;
                _cache[value] = this;
            }
        }
    }
}
