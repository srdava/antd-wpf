using System.Windows;

namespace Antd.Wpf.Controls
{
    /// <summary>
    /// antd select. The engine (multi-select, tag folding, search, grouping, popup geometry) lives in
    /// <see cref="SelectBase"/>; this type only pins the default style. Keeping it this thin is what
    /// lets the ComboBox dependency be replaced later without touching the public surface.
    /// </summary>
    public class Select : SelectBase
    {
        static Select()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Select), new FrameworkPropertyMetadata(typeof(Select)));
        }
    }
}
