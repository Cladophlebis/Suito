using System.Windows;

namespace Suito.Behaviors
{
    /// <summary>
    /// ウィンドウの開始と終了を、DataContextのIWindowLifecycleに通知する添付プロパティ。
    /// </summary>
    public static class WindowLifecycle
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached("IsEnabled", typeof(bool), typeof(WindowLifecycle), new PropertyMetadata(false, OnIsEnabledChanged));

        public static bool GetIsEnabled(Window window) => (bool)window.GetValue(IsEnabledProperty);

        public static void SetIsEnabled(Window window, bool value) => window.SetValue(IsEnabledProperty, value);

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // XAMLで一度だけ指定する。Falseに戻す使い方はしない。
            if (d is not Window window || e.NewValue is not true) return;

            // DataContextは後から設定されることもあるため、通知するときに取得する。
            IWindowLifecycle? Target() => window.DataContext as IWindowLifecycle;

            window.SourceInitialized += (_, _) => Target()?.OnSourceInitialized(window);
            window.Loaded += (_, _) => Target()?.OnLoaded(window);
            window.Closing += (_, args) =>
            {
                if (Target()?.OnClosing(window) == false) args.Cancel = true;
            };
            window.Closed += (_, _) => Target()?.OnClosed(window);
        }
    }
}
