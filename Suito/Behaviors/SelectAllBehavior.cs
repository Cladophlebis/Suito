namespace Suito.Behaviors
{
    using Microsoft.Xaml.Behaviors;
    using System.Windows;
    using System.Windows.Controls;

    public class SelectAllBehavior : Behavior<TextBox>
    {
        public static readonly DependencyProperty TriggerProperty =
            DependencyProperty.Register(nameof(Trigger), typeof(int), typeof(SelectAllBehavior),
            new PropertyMetadata(0, (d, e) =>
            {
                // 値がセットされたら（中身が何であれ）実行
                var behavior = (SelectAllBehavior)d;
                behavior.AssociatedObject?.Focus();
                behavior.AssociatedObject?.SelectAll();
            }));

        public int Trigger
        {
            get => (int)GetValue(TriggerProperty);
            set => SetValue(TriggerProperty, value);
        }
    }
}
