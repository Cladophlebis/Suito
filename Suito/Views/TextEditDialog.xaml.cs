using Cladophlebis.Utils;
using R3;
using Suito.ViewModels;
using System.Windows;

namespace Suito.Views
{
    public partial class TextEditDialog : Window
    {
        public TextEditDialog()
        {
            InitializeComponent();

            if (this.DataContext is TextEditDialogViewModel vm)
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
