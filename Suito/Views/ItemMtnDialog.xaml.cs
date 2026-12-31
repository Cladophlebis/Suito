using Cladophlebis.Utils;
using Suito.ViewModels;
using System.Windows;

namespace Suito.Views
{
    /// <summary>
    /// ItemMtnDialog.xaml の相互作用ロジック
    /// </summary>
    public partial class ItemMtnDialog : Window
    {
        public ItemMtnDialog()
        {
            InitializeComponent();

            if (this.DataContext is ItemMtnDialogViewModel vm)
            {
                vm.MessageBoxService = new WpfMessageBoxService(this);
                vm.TextEditDialogService = new MvvmDialogService<TextEditDialog, TextEditDialogViewModel, TextEditDialogViewModel.InitParams>(this);
            }
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (DataContext is ItemMtnDialogViewModel vm)
            {
                vm.SelectedNode.Value = e.NewValue as ContentTreeNodeVM;
            }
        }
    }
}
