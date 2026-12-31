using Cladophlebis.Utils;
using Suito.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Suito.Views
{
    /// <summary>
    /// Interaction logic for AnnualSummaryWindow.xaml
    /// </summary>
    public partial class AnnualSummaryWindow : Window
    {
        public AnnualSummaryWindow()
        {
            InitializeComponent();

            if (this.DataContext is AnnualSummaryWindowViewModel vm)
            {
                vm.MessageBoxService = new WpfMessageBoxService(this);
                for (var i = 0; i < vm.MonthHeaders.Count; i++)
                {
                    AddMoneyColumn(vm.MonthHeaders[i], $"MonthsView[{i}]");
                }
                AddMoneyColumn("平均", "AverageView");
                AddMoneyColumn("合計", "TotalView");
                Closed += (s, e) => vm.Dispose();
            }

            // 最初は全部の列が見える幅にする(画面の幅まで)。その後は、内容が変わってもウィンドウの幅は変えない。
            MaxWidth = SystemParameters.WorkArea.Width;
            ContentRendered += (s, e) =>
            {
                SizeToContent = SizeToContent.Manual;
                MaxWidth = double.PositiveInfinity;
            };
        }

        /// <summary>
        /// 金額の列を追加する。
        /// </summary>
        /// <param name="header">見出し</param>
        /// <param name="path">紐づけるプロパティのパス</param>
        private void AddMoneyColumn(string header, string path)
        {
            SummaryDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = header,
                Binding = new Binding(path),
                ElementStyle = (Style)SummaryDataGrid.Resources["MoneyCellStyle"],
                MinWidth = 60,
            });
        }
    }
}
