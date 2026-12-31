using Cladophlebis.Utils;
using ObservableCollections;
using R3;
using Suito.Behaviors;
using Suito.Models;
using Suito.Views;
using System.Diagnostics;
using System.IO;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using WpfMessageBoxLibrary;


namespace Suito.ViewModels
{
    public class MainWindowViewModel : ViewModelBase, IWindowLifecycle
    {
        /// <summary>
        /// メッセージボックスのサービス
        /// </summary>
        public WpfMessageBoxService MessageBoxService { get; set; }


        public BindableReactiveProperty<string> StatusMessage { get; }

        /// <summary>
        /// 費目の設定
        /// </summary>
        public ReactiveCommand ItemMaintainCommand { get; }
        private void ItemMaintain()
        {
            (_, _) = ItemMtnDialogService.ShowDialog(null!);
            ReadBookItemsDictionary();
            ReadMonthlyTopics();
        }

        public IDialogService<ItemMtnDialogViewModel, object> ItemMtnDialogService { get; set; }

        /// <summary>
        /// 帳簿の設定
        /// </summary>
        public ReactiveCommand BookMaintainCommand { get; }
        private void BookMaintain()
        {
            (_, _) = BookMtnDialogService.ShowDialog(null!);
            ReadBookList();
            ReadBookItemsDictionary();
            ReadMonthlyTopics();
        }

        public IDialogService<BookMtnDialogViewModel, object> BookMtnDialogService { get; set; }

        /// <summary>
        /// 全体の設定
        /// </summary>
        public ReactiveCommand EnvMaintainCommand { get; }
        private void EnvMaintain()
        {
            (_, _) = EnvMtnDialogService.ShowDialog(null!);
            ReadMonthlyTopics();
        }

        public IDialogService<EnvMtnDialogViewModel, object> EnvMtnDialogService { get; set; }

        /// <summary>
        /// 年間集計表
        /// </summary>
        public ReactiveCommand AnnualSummaryCommand { get; }
        private void ShowAnnualSummary()
        {
            var book = this.SelectedBook.Value;
            if (book == null) return;
            var param = new AnnualSummaryWindowViewModel.InitParams(book.Id, this.TargetMonth.Value);
            (_, _) = AnnualSummaryDialogService.ShowDialog(param);
        }

        public IDialogService<AnnualSummaryWindowViewModel, AnnualSummaryWindowViewModel.InitParams> AnnualSummaryDialogService { get; set; }

        /// <summary>
        /// ヘルプの表示
        /// </summary>
        public ReactiveCommand HelpViewCommand { get; }
        private void HelpView()
        {
            // ヘルプファイルをブラウザで表示
            var helpFile = Path.Combine(AppContext.BaseDirectory, @"doc\index.html");
            if (!File.Exists(helpFile))
            {
                MessageBoxService.Show($"ヘルプファイルが見つかりません。\n{helpFile}");
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(helpFile) { UseShellExecute = true });
            }
            catch (Exception e)
            {
                MessageBoxService.Show($"ヘルプを表示できませんでした。\n{e.Message}");
            }
        }

        /// <summary>
        /// バージョン情報
        /// </summary>
        public ReactiveCommand AboutCommand { get; }
        private void About()
        {
            (_, _) = AboutDialogService.ShowDialog(null!);
        }

        public IDialogService<AboutWindowViewModel, object> AboutDialogService { get; set; }

        /// <summary>
        /// 帳簿のリスト
        /// </summary>
        public ObservableList<Book> BookList { get; }

        /// <summary>
        /// 帳簿のリスト(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<Book> BookListView { get; }

        /// <summary>
        /// 現在選択されている帳簿
        /// </summary>
        public BindableReactiveProperty<Book?> SelectedBook { get; } = new(null);

        /// <summary>
        /// 帳簿の選択が変更されたとき
        /// </summary>
        public ReactiveCommand SelectedBookChangedCommand { get; }

        private void SelectedBookChanged()
        {
            ReadMonthlyTopics();
        }

        /// <summary>
        /// 表示する月の移動
        /// </summary>
        public ReactiveCommand<int> MoveMonthCommand { get; }
        private void MoveMonth(int months)
        {
            var tm = this.TargetMonth.Value;
            this.TargetMonth.Value = tm.AddMonths(months);
            ReadMonthlyTopics();
        }

        /// <summary>
        /// 表示する月を当月(今日が属する月度)に移動
        /// </summary>
        public ReactiveCommand MoveThisMonthCommand { get; }
        private void MoveThisMonth()
        {
            this.TargetMonth.Value = DBOperation.GetTargetMonth(DateTime.Today, ConfMgr.Manager.Conf.MonthBeginDay);
            ReadMonthlyTopics();
        }

        /// <summary>
        /// 表示する月をダイアログで設定
        /// </summary>
        public ReactiveCommand SelectMonthCommand { get; }
        private void SelectMonth()
        {
            var (result, vm) = MonthSelectDialogService.ShowDialog(this.TargetMonth.Value);
            if (result != true || vm == null) return;
            this.TargetMonth.Value = vm.SelectedMonth;
            ReadMonthlyTopics();
        }

        public IDialogService<MonthSelectDialogViewModel, DateTime> MonthSelectDialogService { get; set; }

        /// <summary>
        /// 明細の追加
        /// </summary>
        public ReactiveCommand AddTopicCommand { get; }
        private void AddTopic()
        {
            var book = this.SelectedBook.Value;
            if (book==null || book.Id==0)
            {
                MessageBoxService.Show($"帳簿がありません。");
                return;
            }
            if (!BookItemsDictionary.ContainsKey(book.Id))
            {
                MessageBoxService.Show($"有効な費目がないため追加できません。\n帳簿の設定で費目を有効にして下さい。");
                return;
            }
            var param = new TopicEditDialogViewModel.InitParams(true, book.Id, null);
            (_, _) = TopicEditDialogService.ShowDialog(param);
            ReadMonthlyTopics();
        }

        public IDialogService<TopicEditDialogViewModel, TopicEditDialogViewModel.InitParams> TopicEditDialogService { get; set; }

        /// <summary>
        /// 明細の編集
        /// </summary>
        public ReactiveCommand EditTopicCommand { get; }
        private void EditTopic()
        {
            var book = this.SelectedBook.Value;
            if (book == null || book.Id == 0)
            {
                MessageBoxService.Show($"帳簿がありません。");
                return;
            }
            var topic = this.SelectedTopic.Value;
            // 明細が選択されていない場合は無視
            if (topic == null||topic.ItemId==0) return;
            // この明細がこの帳簿で有効な費目でない場合はエラーメッセージ
            if (!BookItemsDictionary.ContainsKey(book.Id) ||
                !BookItemsDictionary[book.Id].Contains(topic.ItemId))
            {
                MessageBoxService.Show($"費目が有効ではないため編集できません。\n帳簿の設定で費目を有効にして下さい。");
                return;
            }

            var param = new TopicEditDialogViewModel.InitParams(false, 0, topic);
            (_, _) = TopicEditDialogService.ShowDialog(param);
            ReadMonthlyTopics();
        }

        /// <summary>
        /// 明細の削除
        /// </summary>
        public ReactiveCommand DelTopicCommand { get; }
        private void DelTopic()
        {
            var book = this.SelectedBook.Value;
            if (book == null || book.Id == 0)
            {
                MessageBoxService.Show($"帳簿がありません。");
                return;
            }
            var topic = this.SelectedTopic.Value;
            // 明細が選択されていない場合は無視
            // (編集と違って費目を選ぶ必要がないので、この帳簿で有効な費目でなくても削除できる)
            if (topic == null || topic.ItemId == 0) return;
            var r = MessageBoxService.Show($"選択された項目を削除します", "警告", WpfMessageBoxButton.OKCancel, WpfMessageBoxImage.Exclamation);
            if (!r.Equals(WpfMessageBoxResult.OK)) return;
            var dbo = new DBOperation();
            dbo.DeleteTopic(topic.TopicId);
            ReadMonthlyTopics();
        }

        /// <summary>
        /// 明細表示を行う月度。2001年4月度の場合は月初日の設定に関わらず2001/04/01とする。
        /// </summary>
        public BindableReactiveProperty<DateTime> TargetMonth { get; }

        /// <summary>
        /// 明細データ
        /// </summary>
        public ObservableList<TopicItem> TopicList { get; }

        /// <summary>
        /// 明細データ(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<TopicItem> TopicListView { get; }

        /// <summary>
        /// 選択された明細
        /// </summary>
        public BindableReactiveProperty<TopicItem> SelectedTopic { get; }

        /// <summary>
        /// 月間集計データ
        /// </summary>
        public ObservableList<SummaryItem> SummaryList { get; }

        /// <summary>
        /// 月間集計データ(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<SummaryItem> SummaryListView { get; }

        /// <summary>
        /// 月間集計データの選択された行
        /// </summary>
        public BindableReactiveProperty<SummaryItem> SelectedSummary { get; }


        public ReactiveCommand<Window> SelectedSummaryChangedCommand { get; }

        private void SelectedSummaryChanged()
        {

        }

        /// <summary>
        /// &lt;帳簿ID, [有効な費目ID群]>の関連付け。
        /// Viewに対応する情報は存在しない。
        /// </summary>
        private Dictionary<int, HashSet<int>> BookItemsDictionary;

        /// <summary>
        /// DBから月間明細データを読み込む。
        /// 現在選択されている帳簿・月の月間明細データを読み込む。
        /// </summary>
        private void ReadMonthlyTopics()
        {
            var dbo = new DBOperation();
            var bookList = dbo.ReadBookList();
            if (bookList.Count == 0) {
                //return;
                // 帳簿が全く登録されていない
                throw new NotImplementedException();
            }
            if (SelectedBook.Value == null) return; // 帳簿が選択されていない場合は読まずに帰る（明細クリアとか必要かも）

            var conf = ConfMgr.Manager.Conf;
            var targetMonth = this.TargetMonth.Value;
            var bookId = SelectedBook.Value.Id;
            var lastTopicId = this.SelectedTopic.Value?.ItemId;
            var topicList = dbo.ReadTopicList(bookId, targetMonth.Year, targetMonth.Month, conf.MonthBeginDay);
            this.TopicList.Clear();
            topicList.ForEach(x => x.DecPlace = SelectedBook.Value.DecPlace);
            topicList.ForEach(x => TopicList.Add(x));
            if (lastTopicId!=null)
            {
                SelectedTopic.Value = topicList.Find(x => x.TopicId == lastTopicId);
            }
            MakeSummaryList(bookId, SelectedBook.Value.DecPlace);
        }

        /// <summary>
        /// 月間集計データを作成する。
        /// 月間明細データは読み込まれているものとする。
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        /// <param name="decPlace">帳簿の小数桁数</param>
        private void MakeSummaryList(int bookId, int decPlace)
        {
            SummaryList.Clear();
            if (!BookItemsDictionary.ContainsKey(bookId)) return;
            var summary = new SummaryRows(new DBOperation().ReadCategoryItemTree(), BookItemsDictionary[bookId]);
            foreach (var topic in TopicList)
            {
                if (topic.ItemId == 0) continue;  // 繰越はスキップ
                foreach (var si in summary.Items)
                {
                    si.Money += summary.GetAmount(si, topic);
                }
            }
            summary.Items.ForEach(x => x.DecPlace = decPlace);
            summary.Items.ForEach(x => SummaryList.Add(x));
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public MainWindowViewModel()
        {
            this.StatusMessage = new BindableReactiveProperty<string>().AddTo(ref disposables);
            this.ItemMaintainCommand = new ReactiveCommand().AddTo(ref disposables);
            this.ItemMaintainCommand.Subscribe(x => ItemMaintain());
            this.BookMaintainCommand = new ReactiveCommand().AddTo(ref disposables);
            this.BookMaintainCommand.Subscribe(x => BookMaintain());
            this.EnvMaintainCommand = new ReactiveCommand().AddTo(ref disposables);
            this.EnvMaintainCommand.Subscribe(x => EnvMaintain());
            this.AnnualSummaryCommand = new ReactiveCommand().AddTo(ref disposables);
            this.AnnualSummaryCommand.Subscribe(_ => ShowAnnualSummary());
            this.HelpViewCommand = new ReactiveCommand().AddTo(ref disposables);
            this.HelpViewCommand.Subscribe(_ => HelpView());
            this.AboutCommand = new ReactiveCommand().AddTo(ref disposables);
            this.AboutCommand.Subscribe(x => About());
            this.BookList = new ObservableList<Book>();
            this.BookListView = BookList.ToNotifyCollectionChanged().AddTo(ref disposables);
            this.SelectedBook = new BindableReactiveProperty<Book?>().AddTo(ref disposables);
            ReadBookList();
            ReadBookItemsDictionary();
            this.SelectedBookChangedCommand = new ReactiveCommand().AddTo(ref disposables);
            this.SelectedBookChangedCommand.Subscribe(x => SelectedBookChanged());
            this.MoveMonthCommand = new ReactiveCommand<int>().AddTo(ref disposables);
            this.MoveMonthCommand.Subscribe((x) => MoveMonth(x));
            this.AddTopicCommand = new ReactiveCommand().AddTo(ref disposables);
            this.AddTopicCommand.Subscribe(x => AddTopic());
            this.EditTopicCommand = new ReactiveCommand().AddTo(ref disposables);
            this.EditTopicCommand.Subscribe(x => EditTopic());
            this.DelTopicCommand = new ReactiveCommand().AddTo(ref disposables);
            this.DelTopicCommand.Subscribe(x => DelTopic());
            this.TargetMonth = new BindableReactiveProperty<DateTime>().AddTo(ref disposables);
            this.MoveThisMonthCommand = new ReactiveCommand().AddTo(ref disposables);
            this.MoveThisMonthCommand.Subscribe(x => MoveThisMonth());
            this.SelectMonthCommand = new ReactiveCommand().AddTo(ref disposables);
            this.SelectMonthCommand.Subscribe(x => SelectMonth());
            this.TopicList = new ObservableList<TopicItem>();
            this.TopicListView = TopicList.ToNotifyCollectionChanged().AddTo(ref disposables);
            this.SelectedTopic = new BindableReactiveProperty<TopicItem>().AddTo(ref disposables);
            this.SummaryList = new ObservableList<SummaryItem>();
            this.SummaryListView = SummaryList.ToNotifyCollectionChanged().AddTo(ref disposables);
            this.SelectedSummary = new BindableReactiveProperty<SummaryItem>().AddTo(ref disposables);
            this.SelectedSummaryChangedCommand = new ReactiveCommand<Window>().AddTo(ref disposables);
            this.SelectedSummaryChangedCommand.Subscribe(x => SelectedSummaryChanged());
            MoveThisMonth();
        }

        /// <summary>
        /// DBから帳簿のリストを読み込む。
        /// 選択していた帳簿が残っていれば選択を維持し、無ければ先頭の帳簿を選択する。
        /// </summary>
        private void ReadBookList()
        {
            var lastBookId = this.SelectedBook.Value?.Id;   // リストをクリアすると選択も外れるので先に控える
            var dbo = new DBOperation();
            var bookList = dbo.ReadBookList();
            BookList.Clear();
            bookList.ForEach(x => BookList.Add(x));
            this.SelectedBook.Value = bookList.Find(x => x.Id == lastBookId) ?? bookList.FirstOrDefault();
        }

        private void ReadBookItemsDictionary()
        {
            var dbo = new DBOperation();
            BookItemsDictionary = dbo.ReadBookItemsDictionary();
        }

        /// <summary>
        /// ウィンドウを閉じた後の処理
        /// </summary>
        /// <param name="win"></param>
        public void OnClosed(Window win)
        {
            Dispose();
        }

        /// <summary>
        /// ウィンドウを閉じるときに、位置や列の幅などを保存する。
        /// </summary>
        /// <param name="win"></param>
        /// <returns>true - 閉じる、 false - 閉じるのを取り消す。</returns>
        public bool OnClosing(Window win)
        {
            var wsh = new WindowSettingsHelper();
            var ws = wsh.Get(win);
            // 現在の設定を保存する
            var mgr = ConfMgr.Manager;
            var conf = mgr.Conf;
            conf.MainWindow.Left = ws.Left;
            conf.MainWindow.Top = ws.Top;
            conf.MainWindow.Width = ws.Width;
            conf.MainWindow.Height = ws.Height;
            if (win is MainWindow mwin)
            {
                if (mwin.TopicListListView.View is GridView gview)
                {
                    var clv = conf.TopicListView;
                    clv.DateWidth = gview.Columns[0].ActualWidth;
                    clv.SpecialWidth= gview.Columns[1].ActualWidth;
                    clv.ItemNameWidth= gview.Columns[2].ActualWidth;
                    var moneyWidth = Math.Max(gview.Columns[3].ActualWidth, Math.Max(gview.Columns[4].ActualWidth, gview.Columns[5].ActualWidth));
                    clv.IncomeWidth= moneyWidth;
                    clv.ExpenseWidth= moneyWidth;
                    clv.BalanceWidth= moneyWidth;
                    clv.NoteWidth= gview.Columns[6].ActualWidth;
                }
                if (mwin.SummaryListListView.View is GridView sview)
                {
                    var clv = conf.SummaryListView;
                    clv.ItemNameWidth= sview.Columns[0].ActualWidth;
                    clv.MoneyWidth= sview.Columns[1].ActualWidth;
                }

                {
                    var cgr = conf.MainGrid;
                    var grid = mwin.MainGrid;
                    cgr.TopicListWidth = grid.ColumnDefinitions[0].Width.Value;
                }
            }
            mgr.Save();

            return true;    // 閉じる
        }

        /// <summary>
        /// ウィンドウを表示する直前に、保存した位置や列の幅などを復元する。
        /// </summary>
        /// <param name="win"></param>
        public void OnSourceInitialized(Window win)
        {
            var conf = ConfMgr.Manager.Conf;

            // ウィンドウ位置とサイズの再現
            var wsh = new WindowSettingsHelper();
            var ws = new WindowSettings();
            ws.Left = conf.MainWindow.Left;
            ws.Top = conf.MainWindow.Top;
            ws.Width= conf.MainWindow.Width;
            ws.Height= conf.MainWindow.Height;
            wsh.Set(win, ws);   // 保存していた値で復元
            if (win is MainWindow mwin)
            {
                if (mwin.TopicListListView.View is GridView gview)
                {
                    var clv = conf.TopicListView;
                    gview.Columns[0].Width = clv.DateWidth;
                    gview.Columns[1].Width = clv.SpecialWidth;
                    gview.Columns[2].Width = clv.ItemNameWidth;
                    gview.Columns[3].Width = clv.IncomeWidth;
                    gview.Columns[4].Width = clv.ExpenseWidth;
                    gview.Columns[5].Width = clv.BalanceWidth;
                    gview.Columns[6].Width = clv.NoteWidth;
                }
                if (mwin.SummaryListListView.View is GridView sview)
                {
                    var clv = conf.SummaryListView;
                    sview.Columns[0].Width = clv.ItemNameWidth;
                    sview.Columns[1].Width = clv.MoneyWidth;
                }

                {
                    var cgr = conf.MainGrid;
                    var grid = mwin.MainGrid;
                    grid.ColumnDefinitions[0].Width = new GridLength(cgr.TopicListWidth);
                }
            }
        }


    }
}
;