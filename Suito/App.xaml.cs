using Suito.Models;
using System.Windows;
using System.Windows.Media;

namespace Suito
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// 起動時の処理。メインウィンドウの生成(StartupUri)より先に実行される。
        /// </summary>
        /// <param name="e"></param>
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                new DBOperation().Initialize();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"データベースを準備できませんでした。\n{ex.Message}", "Suito", MessageBoxButton.OK, MessageBoxImage.Error);
                // Shutdown()ではメインウィンドウの生成が止まらないので、ここで終了する。
                Environment.Exit(1);
            }
            ApplyDisplaySize(ConfMgr.Manager.Conf.DisplaySize);
            base.OnStartup(e);
        }

        /// <summary>
        /// 表示サイズに合わせて、メイン画面の文字の大きさ(AppFontSize)とダイアログの倍率(DialogScale)を切り替える。表示中の画面にもすぐに反映される。
        /// </summary>
        /// <param name="size">表示サイズ</param>
        public static void ApplyDisplaySize(DisplaySize size)
        {
            var res = Current.Resources;
            var suffix = size switch
            {
                DisplaySize.Medium => "Medium",
                DisplaySize.Large => "Large",
                _ => "Small"
            };
            res["AppFontSize"] = res["AppFontSize" + suffix];
            var scale = (double)res["DialogScale" + suffix];
            res["DialogScale"] = new ScaleTransform(scale, scale);
        }
    }

}
