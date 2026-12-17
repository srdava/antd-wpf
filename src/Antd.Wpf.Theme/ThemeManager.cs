using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.Theme
{
    /// <summary>
    /// Single entry point for theming. Owns the active <see cref="ThemeSnapshot"/> and a
    /// resource dictionary that exposes every token as <c>Antd.&lt;tokenName&gt;</c> so XAML can
    /// use <c>{DynamicResource Antd.colorPrimary}</c>.
    ///
    /// Two consumption paths on purpose:
    ///  - XAML: DynamicResource, because Setter.Value cannot hold a Binding.
    ///  - Code: Snapshot/Brushes, pre-frozen and allocation free.
    /// </summary>
    public sealed class ThemeManager : INotifyPropertyChanged
    {
        public const string ResourcePrefix = "Antd.";
        private const int MaxCachedThemes = 16;

        private static readonly object SnapshotCacheLock = new object();
        private static readonly Dictionary<string, ThemeSnapshot> SnapshotCache =
            new Dictionary<string, ThemeSnapshot>(StringComparer.Ordinal);
        private static readonly ThemeManager Instance = new ThemeManager();

        [ThreadStatic]
        private static Dictionary<ThemeSnapshot, ResourceDictionary> _resourceCache;

        private readonly List<Attachment> _attachments = new List<Attachment>();
        private ThemeConfig _config;
        private ThemeSnapshot _snapshot;
        private ResourceDictionary _resources;

        private ThemeManager()
        {
            _config = ThemeConfig.CreateDefault();
            _snapshot = CreateSnapshot(_config);
            _resources = BuildResources(_snapshot);
        }

        public static ThemeManager Current
        {
            get { return Instance; }
        }

        public ThemeConfig Config
        {
            get { return _config; }
        }

        public ThemeSnapshot Snapshot
        {
            get { return _snapshot; }
        }

        public ResourceDictionary Resources
        {
            get { return _resources; }
        }

        /// <summary>Raised after a new snapshot is installed. Controls subscribe to refresh.</summary>
        public event EventHandler ThemeChanged;

        public event PropertyChangedEventHandler PropertyChanged;

        // ---------------------------------------------------------------- apply

        public void Apply(ThemeConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");

            _config = config;
            ThemeSnapshot next = CreateSnapshot(config);

            _snapshot = next;
            _resources = BuildResources(next);

            foreach (Attachment attachment in _attachments)
            {
                attachment.Replace(_resources);
            }

            OnPropertyChanged("Snapshot");
            EventHandler handler = ThemeChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public void ApplyLight()
        {
            SetDark(false);
        }

        public void ApplyDark()
        {
            SetDark(true);
        }

        /// <summary>
        /// Flips only the Dark bit. Assigning a whole new algorithm (as this used to) dropped
        /// Compact on the floor, so switching colour mode also changed every control's height.
        /// </summary>
        private void SetDark(bool dark)
        {
            ThemeConfig next = _config.Clone();
            ThemeAlgorithm algorithm = next.Algorithm;

            if (dark) algorithm |= ThemeAlgorithm.Dark;
            else algorithm &= ~ThemeAlgorithm.Dark;

            next.Algorithm = algorithm;
            Apply(next);
        }

        public void ToggleDark()
        {
            if (_config.IsDark) ApplyLight();
            else ApplyDark();
        }

        /// <summary>Changes a single seed value and re-derives everything.</summary>
        public void UpdateSeed(Action<SeedToken> mutate)
        {
            if (mutate == null) throw new ArgumentNullException("mutate");
            ThemeConfig next = _config.Clone();
            mutate(next.Seed);
            Apply(next);
        }

        // ---------------------------------------------------------------- attach

        /// <summary>
        /// Merges the token dictionary into a resource host (Application.Resources or
        /// Window.Resources). Call once per host; theme changes update it automatically.
        /// </summary>
        public void Attach(ResourceDictionary host)
        {
            if (host == null) throw new ArgumentNullException("host");
            var attachment = new Attachment(host, _resources);
            host.MergedDictionaries.Insert(0, _resources);
            _attachments.Add(attachment);
        }

        public void Detach(ResourceDictionary host)
        {
            for (int i = _attachments.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_attachments[i].Host, host))
                {
                    _attachments[i].Dispose();
                    _attachments.RemoveAt(i);
                }
            }
        }

        // ---------------------------------------------------------------- resources

        /// <summary>
        /// Returns an immutable <see cref="ThemeSnapshot"/> for <paramref name="config"/>, reusing
        /// a bounded cache so multiple <c>ThemeScope</c> panels and repeated Light/Dark toggles do
        /// not recompute all 536 tokens.
        /// </summary>
        public static ThemeSnapshot CreateSnapshot(ThemeConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");

            string key = Fingerprint(config);
            lock (SnapshotCacheLock)
            {
                ThemeSnapshot cached;
                if (SnapshotCache.TryGetValue(key, out cached)) return cached;
            }

            var built = new ThemeSnapshot(TokenBuilder.Build(config.Seed, config.Algorithm), config.Algorithm);

            lock (SnapshotCacheLock)
            {
                if (SnapshotCache.Count >= MaxCachedThemes) SnapshotCache.Clear();
                SnapshotCache[key] = built;
            }
            return built;
        }

        public static ResourceDictionary ResourcesFor(ThemeConfig config)
        {
            return BuildResources(CreateSnapshot(config));
        }

        public static ResourceDictionary BuildResources(ThemeSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");

            if (_resourceCache == null) _resourceCache = new Dictionary<ThemeSnapshot, ResourceDictionary>();

            ResourceDictionary cached;
            if (_resourceCache.TryGetValue(snapshot, out cached)) return cached;

            var dictionary = new ResourceDictionary();
            AliasToken tokens = snapshot.Tokens;

            foreach (KeyValuePair<string, object> pair in tokens.Values)
            {
                string key = ResourcePrefix + pair.Key;

                if (pair.Value is AntdColor)
                {
                    dictionary[key] = ColorInterop.ToFrozenBrush((AntdColor)pair.Value);
                }
                else if (pair.Value is double || pair.Value is string || pair.Value is bool)
                {
                    dictionary[key] = pair.Value;
                }
            }

            dictionary[ResourcePrefix + "FontFamily"] = snapshot.FontFamily;
            dictionary[ResourcePrefix + "FontFamilyCode"] = snapshot.FontFamilyCode;
            dictionary[ResourcePrefix + "IsDark"] = snapshot.IsDark;

            if (_resourceCache.Count >= MaxCachedThemes) _resourceCache.Clear();
            _resourceCache[snapshot] = dictionary;
            return dictionary;
        }

        private static string Fingerprint(ThemeConfig config)
        {
            SeedToken s = config.Seed ?? new SeedToken();
            var ic = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(256);
            sb.Append((int)config.Algorithm).Append('|')
              .Append(s.Blue).Append('|').Append(s.Purple).Append('|').Append(s.Cyan).Append('|')
              .Append(s.Green).Append('|').Append(s.Magenta).Append('|').Append(s.Pink).Append('|')
              .Append(s.Red).Append('|').Append(s.Orange).Append('|').Append(s.Yellow).Append('|')
              .Append(s.Volcano).Append('|').Append(s.Geekblue).Append('|').Append(s.Gold).Append('|')
              .Append(s.Lime).Append('|')
              .Append(s.ColorPrimary).Append('|').Append(s.ColorSuccess).Append('|')
              .Append(s.ColorWarning).Append('|').Append(s.ColorError).Append('|').Append(s.ColorInfo).Append('|')
              .Append(s.ColorLink).Append('|').Append(s.ColorTextBase).Append('|').Append(s.ColorBgBase).Append('|')
              .Append(s.FontFamily).Append('|').Append(s.FontFamilyCode).Append('|')
              .Append(s.FontSize.ToString("R", ic)).Append('|')
              .Append(s.LineWidth.ToString("R", ic)).Append('|').Append(s.LineType).Append('|')
              .Append(s.MotionUnit.ToString("R", ic)).Append('|').Append(s.MotionBase.ToString("R", ic)).Append('|')
              .Append(s.Motion).Append('|')
              .Append(s.BorderRadius.ToString("R", ic)).Append('|')
              .Append(s.SizeUnit.ToString("R", ic)).Append('|').Append(s.SizeStep.ToString("R", ic)).Append('|')
              .Append(s.SizePopupArrow.ToString("R", ic)).Append('|')
              .Append(s.ControlHeight.ToString("R", ic)).Append('|')
              .Append(s.ZIndexBase.ToString("R", ic)).Append('|').Append(s.ZIndexPopupBase.ToString("R", ic)).Append('|')
              .Append(s.OpacityImage.ToString("R", ic)).Append('|')
              .Append(s.Wireframe).Append('|').Append(s.FocusOutline);
            return sb.ToString();
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(propertyName));
        }

        private sealed class Attachment
        {
            private ResourceDictionary _current;

            public Attachment(ResourceDictionary host, ResourceDictionary current)
            {
                Host = host;
                _current = current;
            }

            public ResourceDictionary Host { get; private set; }

            public void Replace(ResourceDictionary next)
            {
                int index = Host.MergedDictionaries.IndexOf(_current);
                if (index >= 0) Host.MergedDictionaries.RemoveAt(index);
                if (next != null)
                {
                    int insertAt = index >= 0 ? index : 0;
                    Host.MergedDictionaries.Insert(insertAt, next);
                }
                _current = next;
            }

            public void Dispose()
            {
                if (_current != null)
                {
                    Host.MergedDictionaries.Remove(_current);
                    _current = null;
                }
            }
        }
    }
}
