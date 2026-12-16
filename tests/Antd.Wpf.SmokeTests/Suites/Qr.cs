// Split out of the monolithic harness so a suite can be read and run (--filter) on its own.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Antd.Wpf.Controls;
using Antd.Wpf.Controls.Internal;
using AntdButton = Antd.Wpf.Controls.Button;
using AntdInput = Antd.Wpf.Controls.Input;
using AntdCalendar = Antd.Wpf.Controls.Calendar;
using AntdAutoComplete = Antd.Wpf.Controls.AutoComplete;
using AntdDatePicker = Antd.Wpf.Controls.DatePicker;
using AntdList = Antd.Wpf.Controls.List;
using AntdMenu = Antd.Wpf.Controls.Menu;
using AntdImage = Antd.Wpf.Controls.Image;
using AntdCard = Antd.Wpf.Controls.Card;
using Antd.Wpf.Icons;
using Antd.Wpf.Gallery;
using Antd.Wpf.Theme;
using Antd.Wpf.Tokens;

namespace Antd.Wpf.SmokeTests
{
    internal static partial class Program
    {
        private static void CheckQrEncoder()
        {
            bool[,] small = QrEncoder.Encode("HELLO", QrEcc.Medium);
            Check("qr uses version 1 for a short payload", small.GetLength(0) == 21, small.GetLength(0).ToString());

            int reserved = CountFunctionModules(small.GetLength(0));
            Check("qr v1 has 208 data modules", small.GetLength(0) * small.GetLength(0) - reserved == 208,
                (small.GetLength(0) * small.GetLength(0) - reserved).ToString());

            Check("qr draws all three finder patterns",
                IsFinder(small, 0, 0) && IsFinder(small, 0, 14) && IsFinder(small, 14, 0), "finder");
            Check("qr keeps the dark module", small[13, 8], small[13, 8].ToString());

            int level;
            int mask;
            Check("qr format bits decode",
                QrFormatOf(small, out level, out mask) && level == 0 && mask >= 0 && mask <= 7,
                "level " + level + " mask " + mask);

            bool[,] medium = QrEncoder.Encode(new string('x', 120), QrEcc.Medium);
            Check("qr grows with the payload", medium.GetLength(0) > 21, medium.GetLength(0).ToString());

            bool[,] high = QrEncoder.Encode("Antd.Wpf 二维码", QrEcc.High);
            Check("qr handles non-ascii payloads", high.GetLength(0) >= 21, high.GetLength(0).ToString());
        }

        private static void DumpQr(string directory)
        {
            Directory.CreateDirectory(directory);

            string[] payloads =
            {
                "https://ant.design",
                "HELLO",
                "Antd.Wpf 二维码",
                "The quick brown fox jumps over the lazy dog. 0123456789"
            };

            for (int i = 0; i < payloads.Length; i++)
            {
                bool[,] matrix = QrEncoder.Encode(payloads[i], (QrEcc)(i % 4));
                var lines = new List<string> { payloads[i] };
                lines.AddRange(ToRows(matrix));
                File.WriteAllLines(Path.Combine(directory, "case" + i + ".txt"), lines);
            }

            Console.WriteLine("qr matrices written to " + directory);
        }

        private static string[] ToRows(bool[,] matrix)
        {
            int size = matrix.GetLength(0);
            var rows = new string[size];
            for (int row = 0; row < size; row++)
            {
                var builder = new System.Text.StringBuilder(size);
                for (int col = 0; col < size; col++) builder.Append(matrix[row, col] ? '#' : '.');
                rows[row] = builder.ToString();
            }
            return rows;
        }

        private static int CountFunctionModules(int size)
        {
            // Three 8x8 finder+separator blocks, two timing runs of (size - 16), both format
            // copies (15 each) and the dark module.
            return 3 * 64 + 2 * (size - 16) + 30 + 1;
        }

        private static bool IsFinder(bool[,] matrix, int row, int col)
        {
            for (int r = 0; r < 7; r++)
            {
                for (int c = 0; c < 7; c++)
                {
                    bool edge = r == 0 || r == 6 || c == 0 || c == 6;
                    bool core = r >= 2 && r <= 4 && c >= 2 && c <= 4;
                    if (matrix[row + r, col + c] != (edge || core)) return false;
                }
            }
            return true;
        }

        private static bool QrFormatOf(bool[,] matrix, out int level, out int mask)
        {
            int size = matrix.GetLength(0);
            int word = 0;

            for (int i = 0; i < 15; i++)
            {
                int row;
                int col;

                if (i < 6) { row = i; col = 8; }
                else if (i == 6) { row = 7; col = 8; }
                else if (i == 7) { row = 8; col = 8; }
                else if (i == 8) { row = 8; col = 7; }
                else { row = 8; col = 14 - i; }

                if (matrix[row, col]) word |= 1 << i;
            }

            // Undo the 0x5412 mask, then split the five data bits.
            int data = (word ^ 0x5412) >> 10;
            level = data >> 3;
            mask = data & 7;
            return size > 0;
        }
    }
}