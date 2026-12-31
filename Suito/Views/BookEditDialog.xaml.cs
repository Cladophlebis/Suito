using Cladophlebis.Utils;
using R3;
using Suito.ViewModels;
using System.Windows;

namespace Suito.Views
{
    /// <summary>
    /// 帳簿の追加と変更のダイアログ
    /// </summary>
    public partial class BookEditDialog : Window
    {
        public BookEditDialog()
        {
            InitializeComponent();

            if (this.DataContext is BookEditDialogViewModel vm)
            {
                vm.MessageBoxService = new WpfMessageBoxService(this);
                vm.CloseCommand
                    .Subscribe(x => {
                        this.DialogResult = x;
                        this.Close();
                    });
            }
        }
    }
}
