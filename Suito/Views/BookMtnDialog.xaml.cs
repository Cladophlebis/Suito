using Cladophlebis.Utils;
using R3;
using Suito.ViewModels;
using System.Windows;

namespace Suito.Views
{
    public partial class BookMtnDialog : Window
    {
        private DisposableBag disposables;

        public BookMtnDialog()
        {
            InitializeComponent();

            if (this.DataContext is BookMtnDialogViewModel vm)
            {
                vm.MessageBoxService = new WpfMessageBoxService(this);
                vm.BookEditDialogService = new MvvmDialogService<BookEditDialog, BookEditDialogViewModel, BookEditDialogViewModel.InitParams>(this);
            }

            Closed += (s, e) => disposables.Dispose();
        }
    }
}