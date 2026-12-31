using Cladophlebis.Utils;
using R3;
using Suito.ViewModels;
using System.Windows;

namespace Suito.Views
{
    public partial class MonthSelectDialog : Window
    {
        public MonthSelectDialog()
        {
            InitializeComponent();

            if (this.DataContext is MonthSelectDialogViewModel vm)
            {
                vm.MessageBoxService = new WpfMessageBoxService(this);
                vm.CloseCommand
                    .Subscribe(x => {
                        this.DialogResult = x;
                        this.Close();
                    });
                Closed += (s, e) => vm.Dispose();
            }

            // すぐに年を入力できるようにする
            Loaded += (s, e) =>
            {
                YearTextBox.Focus();
                YearTextBox.SelectAll();
            };
        }
    }
}
