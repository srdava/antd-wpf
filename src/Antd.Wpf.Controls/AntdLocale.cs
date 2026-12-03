using System;
using System.Windows;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// The handful of strings the controls render themselves. Anything a host supplies (button
    /// text, placeholders, table cells) is not here - only text that is baked into a template or a
    /// validation message.
    /// </summary>
    public sealed class AntdStrings
    {
        public AntdStrings()
        {
            RequiredField = "Please fill in this field";
            NoData = "No Data";
            Remove = "Remove";
            AllFiles = "All files (*.*)|*.*";
            Close = "Close";
            Ok = "OK";
            Cancel = "Cancel";
            Search = "Search";
            Today = "Today";
            Uploading = "uploading";
            LoadMore = "Load more";
            JumpTo = "Go to";
            PageSuffix = "page";
            Loading = "Loading...";
            UploadDone = "done";
            UploadFailed = "upload failed";
            UploadCancelled = "cancelled";
            Expand = "Expand";
            Collapse = "Collapse";
            Last7Days = "Last 7 days";
            Last30Days = "Last 30 days";
        }

        /// <summary>Validation message for a required <see cref="FormItem"/> that is empty.</summary>
        public string RequiredField { get; set; }

        /// <summary>Placeholder of <see cref="Empty"/>.</summary>
        public string NoData { get; set; }

        /// <summary>Remove action in the <see cref="Upload"/> file list.</summary>
        public string Remove { get; set; }

        /// <summary>Win32 file-dialog filter entry for "any file".</summary>
        public string AllFiles { get; set; }

        /// <summary>Accessible name of close buttons (Alert, Modal, Drawer, toast).</summary>
        public string Close { get; set; }

        /// <summary>Default confirm button of Modal and Popconfirm.</summary>
        public string Ok { get; set; }

        /// <summary>Default dismiss button of Modal and Popconfirm.</summary>
        public string Cancel { get; set; }

        /// <summary>Placeholder of the Select search box.</summary>
        public string Search { get; set; }

        /// <summary>Footer shortcut in the date picker panel.</summary>
        public string Today { get; set; }

        /// <summary>Upload row states.</summary>
        public string Uploading { get; set; }

        /// <summary>Paged dropdown footer.</summary>
        public string LoadMore { get; set; }

        /// <summary>Pagination quick jump label.</summary>
        public string JumpTo { get; set; }

        /// <summary>Pagination suffix after the jump box.</summary>
        public string PageSuffix { get; set; }

        /// <summary>Placeholder while a tree node fetches its children.</summary>
        public string Loading { get; set; }
        public string UploadDone { get; set; }
        public string UploadFailed { get; set; }
        public string UploadCancelled { get; set; }

        /// <summary>Tree/table expander names.</summary>
        public string Expand { get; set; }
        public string Collapse { get; set; }

        /// <summary>Date range shortcuts.</summary>
        public string Last7Days { get; set; }
        public string Last30Days { get; set; }

        public static AntdStrings CreateEnglish()
        {
            return new AntdStrings();
        }

        public static AntdStrings CreateChinese()
        {
            var strings = new AntdStrings();
            strings.RequiredField = "请填写此项";
            strings.NoData = "暂无数据";
            strings.Remove = "移除";
            strings.AllFiles = "所有文件 (*.*)|*.*";
            strings.Close = "关闭";
            strings.Ok = "确定";
            strings.Cancel = "取消";
            strings.Search = "搜索";
            strings.Today = "今天";
            strings.Uploading = "上传中";
            strings.LoadMore = "加载更多";
            strings.JumpTo = "跳至";
            strings.PageSuffix = "页";
            strings.Loading = "加载中…";
            strings.UploadDone = "已完成";
            strings.UploadFailed = "上传失败";
            strings.UploadCancelled = "已取消";
            strings.Expand = "展开";
            strings.Collapse = "收起";
            strings.Last7Days = "近 7 天";
            strings.Last30Days = "近 30 天";
            return strings;
        }

        public AntdStrings Clone()
        {
            return new AntdStrings
            {
                RequiredField = RequiredField,
                NoData = NoData,
                Remove = Remove,
                AllFiles = AllFiles,
                Close = Close,
                Ok = Ok,
                Cancel = Cancel,
                Search = Search,
                Today = Today,
                Uploading = Uploading,
                LoadMore = LoadMore,
                JumpTo = JumpTo,
                PageSuffix = PageSuffix,
                Loading = Loading,
                UploadDone = UploadDone,
                UploadFailed = UploadFailed,
                UploadCancelled = UploadCancelled,
                Expand = Expand,
                Collapse = Collapse,
                Last7Days = Last7Days,
                Last30Days = Last30Days
            };
        }
    }

    /// <summary>
    /// Process-wide UI strings. antd does this through ConfigProvider's locale prop; a static
    /// switch is enough here because the whole app shares one language.
    /// </summary>
    public static class AntdLocale
    {
        private static AntdStrings _current = AntdStrings.CreateEnglish();

        public static AntdStrings Current
        {
            get { return _current; }
        }

        /// <summary>Raised after the strings changed so templates can refresh.</summary>
        public static event EventHandler Changed;

        public static void Use(AntdStrings strings)
        {
            if (strings == null) throw new ArgumentNullException("strings");

            _current = strings;

            EventHandler handler = Changed;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        /// <summary>Convenience switch for the two languages this port ships with.</summary>
        public static void UseCulture(string cultureName)
        {
            bool chinese = !string.IsNullOrEmpty(cultureName)
                           && cultureName.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            Use(chinese ? AntdStrings.CreateChinese() : AntdStrings.CreateEnglish());
        }
    }

    /// <summary>
    /// Keeps a control in sync with <see cref="AntdLocale"/> the same way ThemeLink does with the
    /// theme: subscribe on Loaded, release on Unloaded so no control leaks the static event.
    /// </summary>
    internal static class LocaleLink
    {
        public static void Attach(FrameworkElement element, Action onLocaleChanged)
        {
            if (element == null || onLocaleChanged == null) return;

            EventHandler localeHandler = delegate { onLocaleChanged(); };

            element.Loaded += delegate { AntdLocale.Changed += localeHandler; onLocaleChanged(); };
            element.Unloaded += delegate { AntdLocale.Changed -= localeHandler; };
        }
    }
}
