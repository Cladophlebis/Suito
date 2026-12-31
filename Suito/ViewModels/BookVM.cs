using R3;

namespace Suito.ViewModels
{
    /// <summary>
    /// 帳簿の設定で表示する帳簿
    /// </summary>
    public class BookVM : ContentVM
    {
        /// <summary>
        /// 小数桁数
        /// </summary>
        public BindableReactiveProperty<int> DecPlace { get; }

        public BookVM(int id, string name, int decPlace) : base(id, name)
        {
            this.DecPlace = new BindableReactiveProperty<int>(decPlace).AddTo(ref disposables);
        }
    }
}
