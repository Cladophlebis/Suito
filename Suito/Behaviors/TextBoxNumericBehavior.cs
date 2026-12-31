using Microsoft.Xaml.Behaviors;
using Suito.Models;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Suito.Behaviors
{
    /// <summary>
    /// TextBoxに数値だけを入力できるようにする。
    /// <para>入力や貼り付けの結果が数値にならない場合は、その操作を取り消す。</para>
    /// </summary>
    public class TextBoxNumericBehavior : Behavior<TextBox>
    {
        public static readonly DependencyProperty DecPlaceProperty =
            DependencyProperty.Register(nameof(DecPlace), typeof(int), typeof(TextBoxNumericBehavior), new PropertyMetadata(0));

        /// <summary>
        /// 小数桁数。0の場合は整数だけを入力できる。
        /// </summary>
        public int DecPlace
        {
            get => (int)GetValue(DecPlaceProperty);
            set => SetValue(DecPlaceProperty, value);
        }

        protected override void OnAttached()
        {
            base.OnAttached();
            InputMethod.SetIsInputMethodEnabled(AssociatedObject, false);
            AssociatedObject.ContextMenu = null;    // nullを設定すると標準のメニューも表示されない。
            AssociatedObject.PreviewKeyDown += RejectSpace;
            AssociatedObject.PreviewTextInput += CheckTyping;
            DataObject.AddPastingHandler(AssociatedObject, CheckPasting);
        }

        protected override void OnDetaching()
        {
            DataObject.RemovePastingHandler(AssociatedObject, CheckPasting);
            AssociatedObject.PreviewTextInput -= CheckTyping;
            AssociatedObject.PreviewKeyDown -= RejectSpace;
            AssociatedObject.ClearValue(FrameworkElement.ContextMenuProperty);
            AssociatedObject.ClearValue(InputMethod.IsInputMethodEnabledProperty);
            base.OnDetaching();
        }

        /// <summary>
        /// スペースはPreviewTextInputが発生しないため、キーの段階で取り消す。
        /// </summary>
        private void RejectSpace(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space) e.Handled = true;
        }

        private void CheckTyping(object sender, TextCompositionEventArgs e)
        {
            if (!CanInsert(e.Text)) e.Handled = true;
        }

        private void CheckPasting(object sender, DataObjectPastingEventArgs e)
        {
            var text = e.SourceDataObject.GetData(DataFormats.UnicodeText, true) as string;
            if (text == null || !CanInsert(text)) e.CancelCommand();
        }

        /// <summary>
        /// 選択範囲を指定の文字列で置き換えた結果が、数値として入力できるかどうかを返す。
        /// </summary>
        private bool CanInsert(string text)
        {
            var box = AssociatedObject;
            var result = box.Text.Remove(box.SelectionStart, box.SelectionLength).Insert(box.SelectionStart, text);
            return Money.CanInput(result, DecPlace);
        }
    }
}
