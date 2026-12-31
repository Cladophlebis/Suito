using Cladophlebis.Utils;
using R3;
using System.Text.RegularExpressions;

namespace Suito.ViewModels
{
    /// <summary>
    /// 汎用のテキスト入力ダイアログ（のViewModel）
    /// </summary>
    public class TextEditDialogViewModel : ViewModelBase, IInitializable<TextEditDialogViewModel.InitParams>
    {
        /// <summary>
        /// ダイアログのクローズ(ViewでSubscribe)
        /// </summary>
        public ReactiveCommand<bool> CloseCommand { get; }

        /// <summary>
        /// メッセージボックスのサービス。コンストラクタの後にViewが設定する。
        /// </summary>
        public WpfMessageBoxService MessageBoxService { get; set; } = null!;

        /// <summary>
        /// ダイアログの初期化パラメータ
        /// </summary>
        public class InitParams
        {
            /// <summary>
            /// ダイアログのタイトル
            /// </summary>
            public string Title { get; set; } = "";

            /// <summary>
            /// 説明のメッセージ
            /// </summary>
            public string Message { get; set; } = "";

            /// <summary>
            /// 入力項目の内容。
            /// <para>初期値はnull</para>
            /// </summary>
            public string Text { get; set; } = "";

            /// <summary>
            /// 空の値を許可するか(入力チェックオプション)。
            /// <para>true - 空の値を許可、 false - 空の値は不許可。</para>
            /// <para>初期値はfalse</para>
            /// </summary>
            public bool CanEmpty { get; set; } = false;

            /// <summary>
            /// 書式の正規表現(入力チェックオプション)。
            /// <para>nullの場合はチェックしない。</para>
            /// <para>Regex#IsMatch() メソッドでチェックするので、文字列全体をチェックするためには "^[a-z]+$" のように指定する必要があることに注意。</para>
            /// <para>初期値はnull</para>
            /// </summary>
            public Regex? ValidRegex { get; set; }

            /// <summary>
            /// コンストラクタ。
            /// その他の項目はプロパティで設定する。
            /// </summary>
            /// <param name="message">説明のメッセージ</param>
            /// <param name="text">入力項目の内容(初期値)</param>
            public InitParams(string message, string text)
            {
                this.Message = message;
                this.Text = text;
            }
        }

        /// <summary>
        /// ダイアログの初期化パラメータ。
        /// Viewと連携せず参照するだけの項目はInit()で渡されたものをそのまま使う。
        /// </summary>
        private InitParams Params;

        /// <summary>
        /// ダイアログの初期化
        /// </summary>
        /// <param name="parameters"></param>
        /// <exception cref="NotImplementedException"></exception>
        public void Init(InitParams parameters)
        {
            this.Title.Value = parameters.Title;
            this.Message.Value = parameters.Message;
            this.Text.Value = parameters.Text;
            // 残りの項目は渡されたものをそのまま使う
            this.Params = parameters;
        }

        /// <summary>
        /// ダイアログのタイトル
        /// </summary>
        public BindableReactiveProperty<string> Title { get; }

        /// <summary>
        /// 説明のメッセージ
        /// </summary>
        public BindableReactiveProperty<string> Message { get; }

        /// <summary>
        /// 入力項目の内容。
        /// <para>初期値はnull</para>
        /// </summary>
        public BindableReactiveProperty<string> Text { get; }

        /// <summary>
        /// 登録コマンド
        /// </summary>
        public ReactiveCommand EnterCommand { get; }


        public void Enter()
        {
            if (!Validate()) return;  //　入力チェックで何かエラーなら登録しない。(継続)
            CloseCommand.Execute(true);
        }

        /// <summary>
        /// 入力内容をチェックして、エラーならダイアログを表示する。
        /// </summary>
        /// <returns>true - 正常、false - エラー。</returns>
        private bool Validate()
        {
            var errmsg = CheckText(this.Text.Value);
            if (errmsg != null)
            {
                MessageBoxService.Show(errmsg);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 入力内容を確認する。
        /// エラーだったらエラーメッセージを返す。
        /// エラーがないときはnullを返す。
        /// </summary>
        /// <returns>正常時→null、エラー時→エラーメッセージ文字列。</returns>
        private string? CheckText(string text)
        {
            if (!Params.CanEmpty)
            {
                if (text == "")
                {
                    return "入力必須です。";
                }
            }
            if (Params.ValidRegex != null)
            {
                if (!Params.ValidRegex.IsMatch(text))
                {
                    return "書式が不正です。";
                }
            }
            return null;
        }

        /// <summary>
        /// キャンセルコマンド
        /// </summary>
        public ReactiveCommand CancelCommand { get; }

        public void Cancel()
        {
            CloseCommand.Execute(false);
        }

        public bool CanCloseDialog()
        {
            return true;
        }

        /// <summary>
        /// コンストラクタ。引数なしのコンストラクタだけを実装する。
        /// 表示内容等はOnDialogOpenedで設定する。
        /// </summary>
        public TextEditDialogViewModel()
        {
            this.Title = new BindableReactiveProperty<string>().AddTo(ref disposables);
            this.Message = new BindableReactiveProperty<string>().AddTo(ref disposables);
            this.Text = new BindableReactiveProperty<string>().AddTo(ref disposables);
            this.EnterCommand = new ReactiveCommand().AddTo(ref disposables);
            this.EnterCommand.Subscribe(x => Enter());
            this.CancelCommand = new ReactiveCommand().AddTo(ref disposables);
            this.CancelCommand.Subscribe(x => Cancel());
            this.CloseCommand = new ReactiveCommand<bool>().AddTo(ref disposables);
            this.Params = null!;    // ここではまだnull
        }

    }
}
