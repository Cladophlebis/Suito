using Cladophlebis.Utils;
using R3;
using Suito.ViewModels;
using System.Windows;

namespace Suito.Views
{
    /// <summary>
    /// Interaction logic for EnvMtnDialog
    /// </summary>
    public partial class EnvMtnDialog : Window
    {
        public EnvMtnDialog()
        {
            InitializeComponent();

            if (this.DataContext is EnvMtnDialogViewModel vm)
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
