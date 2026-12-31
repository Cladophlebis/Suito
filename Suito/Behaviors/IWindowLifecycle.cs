using System.Windows;

namespace Suito.Behaviors
{
    /// <summary>
    /// ウィンドウの開始と終了の通知を受け取るViewModelが実装する。必要なメソッドだけを実装すればよい。
    /// <para>通知を受け取るには、ViewのWindowに WindowLifecycle.IsEnabled="True" を指定する。</para>
    /// </summary>
    public interface IWindowLifecycle
    {
        /// <summary>
        /// SourceInitializedイベント。ウィンドウを表示する直前に発生する。位置やサイズはここで設定する。
        /// </summary>
        void OnSourceInitialized(Window window) { }

        /// <summary>
        /// Loadedイベント。ウィンドウの内容を読み込んだときに発生する。
        /// </summary>
        void OnLoaded(Window window) { }

        /// <summary>
        /// Closingイベント。ウィンドウを閉じようとするときに発生する。
        /// </summary>
        /// <returns>true - 閉じる、 false - 閉じるのを取り消す。(CancelEventArgs.Cancelとは逆)</returns>
        bool OnClosing(Window window) => true;

        /// <summary>
        /// Closedイベント。ウィンドウを閉じた後に発生する。
        /// </summary>
        void OnClosed(Window window) { }
    }
}
