using Cladophlebis.Utils;
using R3;
using Suito.Behaviors;
using Suito.Models;
using System.Windows;

namespace Suito.ViewModels
{
    public class EnvMtnDialogViewModel : ViewModelBase, IWindowLifecycle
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
        /// 月初日(1～28)。
        /// </summary>
        public BindableReactiveProperty<string> MonthBeginDay { get; }

        /// <summary>
        /// 年度開始月(1～12)。
        /// </summary>
        public BindableReactiveProperty<string> YearBeginMonth { get; }

        /// <summary>
        /// 表示サイズの選択肢
        /// </summary>
        public KeyValuePair<DisplaySize, string>[] DisplaySizeList { get; } =
        [
            new(Models.DisplaySize.Large, "大"),
            new(Models.DisplaySize.Medium, "中"),
            new(Models.DisplaySize.Small, "小"),
        ];

        /// <summary>
        /// 表示サイズ
        /// </summary>
        public BindableReactiveProperty<DisplaySize> DisplaySize { get; }

        /// <summary>
        /// 登録コマンド
        /// </summary>
        public ReactiveCommand EnterCommand { get; }

        public void Enter()
        {
            try
            {
                var monthBegin = ParseIntRange(this.MonthBeginDay.Value, 1, 28);
                var yearBegin = ParseIntRange(this.YearBeginMonth.Value, 1, 12);
                // 登録
                var mgr = ConfMgr.Manager;
                var conf = mgr.Conf;
                conf.MonthBeginDay = monthBegin;
                conf.YearBeginMonth = yearBegin;
                conf.DisplaySize = this.DisplaySize.Value;
                mgr.Save();
                App.ApplyDisplaySize(conf.DisplaySize);
                CloseCommand.Execute(true);
            }
            catch (Exception e)
            {
                MessageBoxService.Show(e.Message);
            }
        }

        /// <summary>
        /// テキストをパースしてint値を得る。
        /// <para>取得できなかった場合や値が範囲外の場合は例外を発生する。</para>
        /// </summary>
        /// <param name="text">テキスト</param>
        ///<param name="min">有効最小値</param>
        /// <param name="max">有効最大値</param>
        /// <returns>取得した値</returns>
        private int ParseIntRange(string text, int min, int max)
        {
            var errmsg = $"{min}～{max}の値を入力してください。";
            if (text == null || text == "")
            {
                throw new ArgumentException(errmsg);
            }
            int val;
            if (!int.TryParse(text, out val))
            {
                throw new ArgumentException(errmsg);
            }
            if (val<min || val > max)
            {
                throw new ArgumentException(errmsg);
            }
            return val;
        }

        /// <summary>
        /// キャンセルコマンド
        /// </summary>
        public ReactiveCommand CancelCommand { get; }

        public void Cancel()
        {
            CloseCommand.Execute(false);
        }

        public void OnClosed(Window win)
        {
            this.Dispose();
        }

        public void OnLoaded(Window win)
        {
            var mgr = ConfMgr.Manager;
            var conf = mgr.Conf;
            this.MonthBeginDay.Value = conf.MonthBeginDay.ToString();
            this.YearBeginMonth.Value = conf.YearBeginMonth.ToString();
            this.DisplaySize.Value = conf.DisplaySize;
        }

        /// <summary>
        /// コンストラクタ。引数なしのコンストラクタだけを実装する。
        /// 表示内容等はOnDialogOpenedで設定する。
        /// </summary>
        public EnvMtnDialogViewModel()
        {
            this.CloseCommand = new ReactiveCommand<bool>().AddTo(ref disposables); // View 側でSubscribe

            this.MonthBeginDay = new BindableReactiveProperty<string>().AddTo(ref disposables);
            this.YearBeginMonth = new BindableReactiveProperty<string>().AddTo(ref disposables);
            this.DisplaySize = new BindableReactiveProperty<DisplaySize>(Models.DisplaySize.Small).AddTo(ref disposables);
            this.EnterCommand = new ReactiveCommand().AddTo(ref disposables);
            this.EnterCommand.Subscribe(x => Enter());
            this.CancelCommand = new ReactiveCommand().AddTo(ref disposables);
            this.CancelCommand.Subscribe(x => Cancel());
        }

    }
}
