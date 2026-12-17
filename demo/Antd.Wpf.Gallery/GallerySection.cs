using System.Windows;
using System.Windows.Controls;
using Antd.Wpf.Controls;

namespace Antd.Wpf.Gallery
{
    internal enum ComponentTier
    {
        Tier1 = 1,
        Tier2 = 2,
        Tier3 = 3
    }

    internal sealed class GallerySection
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public ComponentTier Tier { get; set; }
        public string Keywords { get; set; }
        public string BoundaryNote { get; set; }

        public Border Card { get; set; }
        public Border NavRow { get; set; }
        public Border NavAccent { get; set; }
        public TextBlock NavTitle { get; set; }
        public TextBlock BoundaryText { get; set; }
        public Border BoundaryHost { get; set; }

        public static string TierBadgeLabel(ComponentTier tier)
        {
            switch (tier)
            {
                case ComponentTier.Tier1: return "Tier 1 · 生产核心";
                case ComponentTier.Tier2: return "Tier 2 · 标准";
                default: return "Tier 3 · 实验性";
            }
        }

        public static string TierShortLabel(ComponentTier tier)
        {
            switch (tier)
            {
                case ComponentTier.Tier1: return "T1";
                case ComponentTier.Tier2: return "T2";
                default: return "T3";
            }
        }

        public static AntdTagColor TierTagColor(ComponentTier tier)
        {
            switch (tier)
            {
                case ComponentTier.Tier1: return AntdTagColor.Success;
                case ComponentTier.Tier2: return AntdTagColor.Processing;
                default: return AntdTagColor.Warning;
            }
        }

        public bool Matches(int tierFilterIndex, string query)
        {
            if (tierFilterIndex > 0 && (int)Tier != tierFilterIndex) return false;
            if (string.IsNullOrEmpty(query)) return true;

            string q = query.Trim();
            if (q.Length == 0) return true;

            if (ContainsIgnoreCase(Title, q)) return true;
            if (ContainsIgnoreCase(Category, q)) return true;
            if (ContainsIgnoreCase(Keywords, q)) return true;
            if (ContainsIgnoreCase(TierBadgeLabel(Tier), q)) return true;
            if (ContainsIgnoreCase(TierShortLabel(Tier), q)) return true;
            return false;
        }

        private static bool ContainsIgnoreCase(string text, string value)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return text.IndexOf(value, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}

