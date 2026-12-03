using System;
using System.Windows.Controls;

namespace Antd.Wpf.Controls
{
    /// <summary>Reports a committed cell edit so the host can persist it.</summary>
    public sealed class TableCellEditEventArgs : EventArgs
    {
        public TableCellEditEventArgs(object item, DataGridColumn column, object value)
        {
            Item = item;
            Column = column;
            Value = value;
        }

        /// <summary>Row the edit belongs to.</summary>
        public object Item { get; private set; }

        /// <summary>Column that was edited.</summary>
        public DataGridColumn Column { get; private set; }

        /// <summary>Value the editor held when the edit was committed.</summary>
        public object Value { get; private set; }
    }
}
