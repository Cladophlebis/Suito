using Cladophlebis.Utils;
using R3;
using Suito.Models;
using System.Runtime.InteropServices;
using System.Windows;

namespace Suito.ViewModels
{
    /// <summary>
    /// 年間集計表（のViewModel）
    /// </summary>
    public class AnnualSummaryWindowViewModel : ViewModelBase, IInitializable<AnnualSummaryWindowViewModel.InitParams>
    {
        /// <summary>
        /// 初期化パラメータ
        /// </summary>
        /// <param name="BookId">最初に表示する帳簿ID</param>
        /// <param name="TargetMonth">最初に表示する月度。この月を含む年度を表示する。</param>
        public record InitParams(int BookId, DateTime TargetMonth);

        /// <summary>
        /// メッセージボックスの表示。コンストラクタの後にViewが設定する。
        /// </summary>
        public WpfMessageBoxService MessageBoxService { get; set; } = null!;

        /// <summary>
        /// 表示する年度
        /// </summary>
        public BindableReactiveProperty<int> TargetYear { get; }

        /// <summary>
        /// 帳簿のリスト
        /// </summary>
        public List<Book> BookList { get; }

        /// <summary>
        /// 現在選択されている帳簿
        /// </summary>
        public BindableReactiveProperty<Book?> SelectedBook { get; }

        /// <summary>
        /// 月次特別の明細を集計に含めるかどうか
        /// </summary>
        public BindableReactiveProperty<bool> IncludesMonthlySpecial { get; }

        /// <summary>
        /// 年次特別の明細を集計に含めるかどうか
        /// </summary>
        public BindableReactiveProperty<bool> IncludesYearlySpecial { get; }

        /// <summary>
        /// 特別会計の明細だけを集計するかどうか
        /// </summary>
        public BindableReactiveProperty<bool> IsSpecialOnly { get; }

        /// <summary>
        /// 年間集計表の行
        /// </summary>
        public BindableReactiveProperty<List<AnnualSummaryRow>> Rows { get; }

        /// <summary>
        /// 各月の見出し。年度開始月から順に12か月分。
        /// </summary>
        public List<string> MonthHeaders { get; }

        /// <summary>
        /// 表示する年の移動
        /// </summary>
        public ReactiveCommand<int> MoveYearCommand { get; }

        private void MoveYear(int years)
        {
            this.TargetYear.Value += years;
        }

        /// <summary>
        /// 表示する年を今年に移動
        /// </summary>
        public ReactiveCommand MoveThisYearCommand { get; }

        private void MoveThisYear()
        {
            this.TargetYear.Value = GetFiscalYear(GetThisMonth());
        }

        /// <summary>
        /// 表示している集計表をタブ区切りのテキストでクリップボードにコピー
        /// </summary>
        public ReactiveCommand CopyCommand { get; }

        private void Copy()
        {
            try
            {
                Clipboard.SetText(AnnualSummary.ToTabSeparatedText(this.Rows.Value, this.MonthHeaders));
            }
            catch (ExternalException e) // 他のアプリがクリップボードを使用中の場合など
            {
                MessageBoxService.Show($"クリップボードにコピーできませんでした。\n{e.Message}");
            }
        }

        /// <summary>
        /// 当月(今日が属する月度)を返す。
        /// </summary>
        private static DateTime GetThisMonth()
        {
            return DBOperation.GetTargetMonth(DateTime.Today, ConfMgr.Manager.Conf.MonthBeginDay);
        }

        private static int GetFiscalYear(DateTime month)
        {
            return AnnualSummary.GetFiscalYear(month, ConfMgr.Manager.Conf.YearBeginMonth);
        }

        /// <summary>
        /// ウィンドウの初期化
        /// </summary>
        /// <param name="param">初期化パラメータ</param>
        public void Init(InitParams param)
        {
            this.TargetYear.Value = GetFiscalYear(param.TargetMonth);
            this.SelectedBook.Value = this.BookList.Find(x => x.Id == param.BookId) ?? this.BookList.FirstOrDefault();
            ReadRows();
            // 以後は、表示条件が変わるたびに集計し直す。
            this.TargetYear.Skip(1).Subscribe(_ => ReadRows()).AddTo(ref disposables);
            this.SelectedBook.Skip(1).Subscribe(_ => ReadRows()).AddTo(ref disposables);
            this.IncludesMonthlySpecial.Skip(1).Subscribe(_ => ReadRows()).AddTo(ref disposables);
            this.IncludesYearlySpecial.Skip(1).Subscribe(_ => ReadRows()).AddTo(ref disposables);
            this.IsSpecialOnly.Skip(1).Subscribe(_ => ReadRows()).AddTo(ref disposables);
        }

        /// <summary>
        /// 現在の表示条件で集計する。
        /// </summary>
        private void ReadRows()
        {
            if (this.SelectedBook.Value == null) return;
            var conf = ConfMgr.Manager.Conf;
            var filter = new SpecialFilter(this.IncludesMonthlySpecial.Value, this.IncludesYearlySpecial.Value, this.IsSpecialOnly.Value);
            this.Rows.Value = AnnualSummary.Create(this.SelectedBook.Value, this.TargetYear.Value, conf.YearBeginMonth, conf.MonthBeginDay, filter, GetThisMonth());
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public AnnualSummaryWindowViewModel()
        {
            var beginMonth = ConfMgr.Manager.Conf.YearBeginMonth;
            this.MonthHeaders = Enumerable.Range(0, AnnualSummary.MONTHS).Select(x => $"{(beginMonth - 1 + x) % AnnualSummary.MONTHS + 1}月").ToList();
            this.BookList = new DBOperation().ReadBookList();
            this.TargetYear = new BindableReactiveProperty<int>(DateTime.Today.Year).AddTo(ref disposables);
            this.SelectedBook = new BindableReactiveProperty<Book?>().AddTo(ref disposables);
            this.IncludesMonthlySpecial = new BindableReactiveProperty<bool>(true).AddTo(ref disposables);
            this.IncludesYearlySpecial = new BindableReactiveProperty<bool>(true).AddTo(ref disposables);
            this.IsSpecialOnly = new BindableReactiveProperty<bool>(false).AddTo(ref disposables);
            this.Rows = new BindableReactiveProperty<List<AnnualSummaryRow>>([]).AddTo(ref disposables);
            this.MoveYearCommand = new ReactiveCommand<int>().AddTo(ref disposables);
            this.MoveYearCommand.Subscribe(x => MoveYear(x));
            this.MoveThisYearCommand = new ReactiveCommand().AddTo(ref disposables);
            this.MoveThisYearCommand.Subscribe(x => MoveThisYear());
            this.CopyCommand = new ReactiveCommand().AddTo(ref disposables);
            this.CopyCommand.Subscribe(x => Copy());
        }
    }
}
