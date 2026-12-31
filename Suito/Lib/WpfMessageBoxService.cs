using Suito.Behaviors;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using WpfMessageBoxLibrary;

namespace Cladophlebis.Utils
{
    /// <summary>
    /// WpfMessageBoxをViewModel側から呼ぶためのサービス。
    /// </summary>
    public class WpfMessageBoxService
    {
        private readonly Window Owner;

        public WpfMessageBoxService(Window owner)
        {
            Owner = owner;
        }

        public WpfMessageBoxResult Show(string text)
        {
            return WpfMessageBox.Show(this.Owner, text);
        }
        public WpfMessageBoxResult Show(string text, string title)
        {
            return WpfMessageBox.Show(this.Owner, text, title);
        }
        public WpfMessageBoxResult Show(string text, string title, WpfMessageBoxButton button)
        {
            return WpfMessageBox.Show(this.Owner, text, title, button);
        }
        public WpfMessageBoxResult Show(string text, string title, WpfMessageBoxButton button, WpfMessageBoxImage image)
        {
            return WpfMessageBox.Show(this.Owner, text, title, button, image);
        }

        /// <summary>
        /// OKとキャンセルのメッセージを、キャンセルを既定のボタンにして表示する。元に戻せない操作の確認に使用する。
        /// </summary>
        /// <param name="text">メッセージ</param>
        /// <param name="title">タイトル</param>
        /// <param name="image">アイコン</param>
        /// <returns>押されたボタン。×で閉じた場合はNone。</returns>
        public WpfMessageBoxResult ShowDefaultCancel(string text, string title, WpfMessageBoxImage image)
        {
            // WpfMessageBoxには既定のボタンを指定する機能がないので、表示された直後(キー入力を受け付ける前)に変更する。
            this.Owner.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, SetDefaultCancel);
            return WpfMessageBox.Show(this.Owner, text, title, WpfMessageBoxButton.OKCancel, image);
        }

        /// <summary>
        /// 表示中のメッセージボックスの既定のボタンをキャンセルにする。
        /// </summary>
        private void SetDefaultCancel()
        {
            var box = this.Owner.OwnedWindows.OfType<Window>().FirstOrDefault(x => x.GetType().Assembly == typeof(WpfMessageBox).Assembly);
            if (box == null) return;
            var buttons = FindButtons(box).Where(x => x.IsVisible).ToList();
            var cancel = buttons.Find(x => x.IsCancel);
            if (cancel == null) return;
            buttons.ForEach(x => x.IsDefault = (x == cancel));
            cancel.Focus();
        }

        private static IEnumerable<Button> FindButtons(DependencyObject parent)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is Button button) yield return button;
                foreach (var x in FindButtons(child)) yield return x;
            }
        }

        public WpfMessageBoxResult Show(ref WpfMessageBoxProperties properties)
        {
            return WpfMessageBox.Show(this.Owner, ref properties);
        }
    }
}
