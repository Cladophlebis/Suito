using Cladophlebis.Utils;
using Suito.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Suito.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            if (this.DataContext is MainWindowViewModel vm)
            {
                vm.AboutDialogService = new MvvmDialogService<AboutWindow, AboutWindowViewModel, object>(this);
                vm.TopicEditDialogService = new MvvmDialogService<TopicEditDialog, TopicEditDialogViewModel, TopicEditDialogViewModel.InitParams>(this);
                vm.ItemMtnDialogService = new MvvmDialogService<ItemMtnDialog, ItemMtnDialogViewModel, object>(this);
                vm.BookMtnDialogService = new MvvmDialogService<BookMtnDialog, BookMtnDialogViewModel, object>(this);
                vm.EnvMtnDialogService = new MvvmDialogService<EnvMtnDialog, EnvMtnDialogViewModel, object>(this);
                vm.AnnualSummaryDialogService = new MvvmDialogService<AnnualSummaryWindow, AnnualSummaryWindowViewModel, AnnualSummaryWindowViewModel.InitParams>(this);
                vm.MonthSelectDialogService = new MvvmDialogService<MonthSelectDialog, MonthSelectDialogViewModel, DateTime>(this);
                vm.MessageBoxService = new WpfMessageBoxService(this);
            }

            var openSettings = new RoutedCommand();
            CommandBindings.Add(new CommandBinding(openSettings, (s, e) => OpenSettingsMenu()));
            InputBindings.Add(new KeyBinding(openSettings, Key.O, ModifierKeys.Alt));

            // 実行時に App.xaml のリソースが正しく取れているか出力してみる
            var family = Application.Current.Resources["AppFontFamily"];
            var size = Application.Current.Resources["AppFontSize"];

            System.Diagnostics.Debug.WriteLine($"FontFamily: {family}");
            System.Diagnostics.Debug.WriteLine($"FontSize: {size}");
        }

        /// <summary>
        /// 「設定」の選択肢を開き、続けてキーボードで選択できるように最初の項目を選択する。
        /// </summary>
        private void OpenSettingsMenu()
        {
            SettingsMenuItem.Focus();
            SettingsMenuItem.IsSubmenuOpen = true;
            // 選択肢が表示されてからでないとフォーカスを移せない
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () => (SettingsMenuItem.Items[0] as MenuItem)?.Focus());
        }
    }
}