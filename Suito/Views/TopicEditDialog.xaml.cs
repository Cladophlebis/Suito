using Cladophlebis.Utils;
using R3;
using Suito.ViewModels;
using System.Windows;

namespace Suito.Views
{
    /* 
     * If some events were receive from ViewModel, then please use PropertyChangedWeakEventListener and CollectionChangedWeakEventListener.
     * If you want to subscribe custome events, then you can use LivetWeakEventListener.
     * When window closing and any timing, Dispose method of LivetCompositeDisposable is useful to release subscribing events.
     *
     * Those events are managed using WeakEventListener, so it is not occurred memory leak, but you should release explicitly.
     */
    public partial class TopicEditDialog : Window
    {
        public TopicEditDialog()
        {
            InitializeComponent();

            if (this.DataContext is TopicEditDialogViewModel vm)
            {
                vm.CloseCommand
                    .Subscribe(x => {
                        this.DialogResult = x;
                        this.Close();
                    });
                vm.MessageBoxService = new WpfMessageBoxService(this);
            }
        }
    }
}