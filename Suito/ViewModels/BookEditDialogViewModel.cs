using Cladophlebis.Utils;
using R3;
using Suito.Models;

namespace Suito.ViewModels
{
    /// <summary>
    /// 帳簿の追加と変更のダイアログ（のViewModel）
    /// </summary>
    public class BookEditDialogViewModel : ViewModelBase, IInitializable<BookEditDialogViewModel.InitParams>
    {
        /// <summary>
        /// ダイアログの初期化パラメータ
        /// </summary>
        /// <param name="Title">ダイアログのタイトル</param>
        /// <param name="Message">説明のメッセージ</param>
        /// <param name="Name">帳簿名の初期値</param>
        /// <param name="DecPlace">小数桁数の初期値</param>
        public record InitParams(string Title, string Message, string Name, int DecPlace);

        /// <summary>
        /// ダイアログのクローズ(ViewでSubscribe)
        /// </summary>
        public ReactiveCommand<bool> CloseCommand { get; }

        /// <summary>
        /// メッセージボックスのサービス。コンストラクタの後にViewが設定する。
        /// </summary>
        public WpfMessageBoxService MessageBoxService { get; set; } = null!;

        /// <summary>
        /// ダイアログのタイトル
        /// </summary>
        public BindableReactiveProperty<string> Title { get; }

        /// <summary>
        /// 説明のメッセージ
        /// </summary>
        public BindableReactiveProperty<string> Message { get; }

        /// <summary>
        /// 帳簿名
        /// </summary>
        public BindableReactiveProperty<string> Name { get; }

        /// <summary>
        /// 小数桁数の選択肢
        /// </summary>
        public List<int> DecPlaceList { get; } = Enumerable.Range(0, Money.MAX_DEC_PLACE + 1).ToList();

        /// <summary>
        /// 小数桁数
        /// </summary>
        public BindableReactiveProperty<int> DecPlace { get; }

        /// <summary>
        /// ダイアログの初期化
        /// </summary>
        /// <param name="param">初期化パラメータ</param>
        public void Init(InitParams param)
        {
            this.Title.Value = param.Title;
            this.Message.Value = param.Message;
            this.Name.Value = param.Name;
            this.DecPlace.Value = param.DecPlace;
        }

        /// <summary>
        /// OKボタン
        /// </summary>
        public ReactiveCommand EnterCommand { get; }

        private void Enter()
        {
            if (string.IsNullOrEmpty(this.Name.Value))
            {
                MessageBoxService.Show("帳簿名が空です。");
                return;
            }
            CloseCommand.Execute(true);
        }

        /// <summary>
        /// キャンセルボタン
        /// </summary>
        public ReactiveCommand CancelCommand { get; }

        /// <summary>
        /// コンストラクタ。初期値の設定はInit()で行う。
        /// </summary>
        public BookEditDialogViewModel()
        {
            this.Title = new BindableReactiveProperty<string>("").AddTo(ref disposables);
            this.Message = new BindableReactiveProperty<string>("").AddTo(ref disposables);
            this.Name = new BindableReactiveProperty<string>("").AddTo(ref disposables);
            this.DecPlace = new BindableReactiveProperty<int>().AddTo(ref disposables);
            this.CloseCommand = new ReactiveCommand<bool>().AddTo(ref disposables); // View 側でSubscribe
            this.EnterCommand = new ReactiveCommand().AddTo(ref disposables);
            this.EnterCommand.Subscribe(_ => Enter());
            this.CancelCommand = new ReactiveCommand().AddTo(ref disposables);
            this.CancelCommand.Subscribe(_ => CloseCommand.Execute(false));
        }
    }
}
