using Cladophlebis.Utils;
using R3;

namespace Suito.ViewModels
{
    /// <summary>
    /// 年月を設定するダイアログ（のViewModel）
    /// </summary>
    public class MonthSelectDialogViewModel : ViewModelBase, IInitializable<DateTime>
    {
        /// <summary>
        /// 指定できる年の最小値
        /// </summary>
        private const int MIN_YEAR = 1900;

        /// <summary>
        /// 指定できる年の最大値
        /// </summary>
        private const int MAX_YEAR = 2100;

        /// <summary>
        /// ダイアログのクローズ(ViewでSubscribe)
        /// </summary>
        public ReactiveCommand<bool> CloseCommand { get; }

        /// <summary>
        /// メッセージボックスのサービス。コンストラクタの後にViewが設定する。
        /// </summary>
        public WpfMessageBoxService MessageBoxService { get; set; } = null!;

        /// <summary>
        /// 年
        /// </summary>
        public BindableReactiveProperty<string> Year { get; }

        /// <summary>
        /// 月
        /// </summary>
        public BindableReactiveProperty<int> Month { get; }

        /// <summary>
        /// 月の選択肢
        /// </summary>
        public List<int> MonthList { get; } = Enumerable.Range(1, 12).ToList();

        /// <summary>
        /// 設定された年月(月初日)。OKで閉じたときだけ有効。
        /// </summary>
        public DateTime SelectedMonth { get; private set; }

        /// <summary>
        /// ダイアログの初期化
        /// </summary>
        /// <param name="targetMonth">最初に表示する年月</param>
        public void Init(DateTime targetMonth)
        {
            this.Year.Value = targetMonth.Year.ToString();
            this.Month.Value = targetMonth.Month;
        }

        /// <summary>
        /// OKコマンド
        /// </summary>
        public ReactiveCommand EnterCommand { get; }

        private void Enter()
        {
            if (!int.TryParse(this.Year.Value, out var year) || year < MIN_YEAR || year > MAX_YEAR)
            {
                MessageBoxService.Show($"年は{MIN_YEAR}～{MAX_YEAR}の値を入力してください。");
                return;
            }
            this.SelectedMonth = new DateTime(year, this.Month.Value, 1);
            CloseCommand.Execute(true);
        }

        /// <summary>
        /// キャンセルコマンド
        /// </summary>
        public ReactiveCommand CancelCommand { get; }

        private void Cancel()
        {
            CloseCommand.Execute(false);
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public MonthSelectDialogViewModel()
        {
            this.CloseCommand = new ReactiveCommand<bool>().AddTo(ref disposables); // View 側でSubscribe
            this.Year = new BindableReactiveProperty<string>("").AddTo(ref disposables);
            this.Month = new BindableReactiveProperty<int>(1).AddTo(ref disposables);
            this.EnterCommand = new ReactiveCommand().AddTo(ref disposables);
            this.EnterCommand.Subscribe(x => Enter());
            this.CancelCommand = new ReactiveCommand().AddTo(ref disposables);
            this.CancelCommand.Subscribe(x => Cancel());
        }
    }
}
