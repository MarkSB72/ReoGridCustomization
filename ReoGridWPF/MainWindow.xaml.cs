using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using unvell.ReoGrid;

namespace ReoGridWPF
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Worksheet wks = grid.CurrentWorksheet;
            wks["A1"] = $"PI";
            wks["B1"] = $"{Math.PI}";

            for(int i = 1; i < 10; i ++)
            {
                wks[$"A{i + 1}"] = i + 1;
                wks[$"B{i + 1}"] = $"= \"PI = %&&&\" & ROUND(A{i + 1} * $B$1, 2)";
            }
        }

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            grid.CurrentWorksheet.SetRangeDataFormat(grid.CurrentWorksheet.selectionRange, unvell.ReoGrid.DataFormat.CellDataFormatFlag.Text, null);
        }
    }
}
