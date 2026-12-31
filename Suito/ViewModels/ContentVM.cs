using R3;
using Suito.Models;

namespace Suito.ViewModels
{
    /// <summary>
    /// ListBox,ComboBox等の項目内容を格納するための汎用クラス。
    /// 通常、ViewModelの部品になる。
    /// </summary>
    public class ContentVM<T> : ViewModelBase
    {
        public BindableReactiveProperty<int> Id { get; }
        public BindableReactiveProperty<string> Name { get; }
        public BindableReactiveProperty<bool> IsChecked { get; }
        public BindableReactiveProperty<bool> IsSelected { get; }
        //public BindableReactiveProperty<T> Others { get; }

        public ContentVM(int Id, string Name)
        {
            this.Id = new BindableReactiveProperty<int>().AddTo(ref disposables);
            this.Name = new BindableReactiveProperty<string>().AddTo(ref disposables);
            this.IsChecked = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.IsSelected = new BindableReactiveProperty<bool>().AddTo(ref disposables);

            this.Id.Value = Id;
            this.Name.Value = Name;
        }
        
        public Content ToContent()
        {
            var o = new Content(this.Id.Value, this.Name.Value);
            return o;
        }

        public override string ToString()
        {
            var id = this.Id.Value;
            var name = this.Name.Value;
            var isChecked = this.IsChecked.Value;
            var isSelected = this.IsSelected.Value;
            //var o = this.Others.Value?.ToString();
            var info = $"id={id}, name={name}, checked={isChecked}, selected={isSelected}";
            return info;
        }
    }

    public class ContentVM : ContentVM<object>
    {
        public ContentVM(int Id, string Name): base(Id, Name)
        {
        }
    }

}
