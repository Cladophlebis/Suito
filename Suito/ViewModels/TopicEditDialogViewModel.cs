using Cladophlebis.Utils;
using ObservableCollections;
using R3;
using Suito.Models;
using SimpleTreeNode = Cladophlebis.Utils.GenericTreeNode<object>;


namespace Suito.ViewModels
{
    public class TopicEditDialogViewModel : ViewModelBase, IInitializable<TopicEditDialogViewModel.InitParams>
    {
        /// <summary>
        /// ダイアログのクローズ(ViewでSubscribe)
        /// </summary>
        public ReactiveCommand<bool> CloseCommand { get; }

        /// <summary>
        /// メッセージボックスのサービス
        /// </summary>
        public WpfMessageBoxService MessageBoxService { get; set; }

        /// <summary>
        /// ダイアログの初期化パラメータ
        /// </summary>
        public class InitParams
        {
            /// <summary>
            /// true - 追加、 false - 編集。
            /// </summary>
            public bool IsAddMode;

            /// <summary>
            /// 追加時の帳簿ID
            /// </summary>
            public int BookId;

            /// <summary>
            /// 編集時の明細内容
            /// </summary>
            public TopicItem? Topic;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            /// <param name="isAddMode"></param>
            /// <param name="bookId"></param>
            /// <param name="topic"></param>
            public InitParams(bool isAddMode, int bookId, TopicItem? topic)
            {
                IsAddMode = isAddMode;
                BookId = bookId;
                Topic = topic;
            }
        }

        public void Init(InitParams initParams)
        {
            if (initParams.IsAddMode)
            {
                InitAddMode(initParams.BookId);
            }
            else
            {
                InitEditMode(initParams.Topic);
            }
        }

        /// <summary>
        /// 追加モードでの初期化
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        public void InitAddMode(int bookId)
        {
            this.TopicId = 0;
            this.Mode = TopicEditMode.AddMode;
            this.Message.Value = "明細を追加します。";
            InitBookId(bookId);
            // 収支は支出
            SelectedInEx.Value = InExList.Last();
            var inexId = SelectedInEx.Value.Id.Value;
            this.SelectedBookChanged(); // この時点では選択変更イベントが動かないみたいなので
            this.SelectedCategoryChanged(); // (同上)
            this.SelectedItemChanged(); // (同上)
            // 日付は本日
            TopicDate.Value = DateTime.Today;
        }

        public void InitEditMode(TopicItem topic)
        {
            this.TopicId = topic.TopicId;
            this.Mode = TopicEditMode.EditMode;
            this.Message.Value = "明細を編集します。";
            InitBookId(topic.BookId);
            var dbo = new DBOperation();
            (var catId, var inex) = dbo.ReadItemCategory(topic.ItemId);
            SelectedInEx.Value = InExList.First(x => x.Id.Value == inex);
            this.SelectedBookChanged(); // この時点では選択変更イベントが動かないみたいなので
            SelectedCategory.Value = CategoryList.First(x => x.Id.Value == catId);
            this.SelectedCategoryChanged(); // (同上)
            SelectedItem.Value = ItemList.First(x => x.Id.Value == topic.ItemId);
            this.SelectedItemChanged(); // (同上)
            this.Price.Value = Money.Format((inex == (int)TopicInEx.Income) ? topic.Income : topic.Expense, this.DecPlace.Value, false);
            // 特別会計(想定外の値の場合は通常とする)
            this.SelectedSpecial.Value = SpecialList.FirstOrDefault(x => x.Id.Value == topic.Special) ?? SpecialList[0];
            this.SelectedNote.Value = topic.Note;
            // 日付
            TopicDate.Value = topic.TopicDate;
        }

        /// <summary>
        /// 「登録して続ける」の初期化
        /// </summary>
        /// <param name="bookId"></param>
        public void InitAddContinueMode(int bookId)
        {
            this.TopicId = 0;
            this.Mode = TopicEditMode.AddMode;
            this.Message.Value = "続いて、明細を追加します。";
            InitBookId(bookId);
            // 日付や費目は変えない
            // 金額をクリア
            this.Price.Value = "";
            this.SelectedItemChanged(); // 履歴は更新しておきたい
            this.SelectedNote.Value = "";
        }

        /// <summary>
        /// 帳簿を選択する(初期化処理のパーツ)
        /// </summary>
        /// <param name="bookId"></param>
        private void InitBookId(int bookId)
        {
            // 帳簿の選択
            if (bookId > 0)
            {
                IsBookEnabled.Value = false;
                var book = BookList.FirstOrDefault(x => x.Id.Value == bookId);
                SelectedBook.Value = book;
            }
            else
            {
                IsBookEnabled.Value = true;
                var book = BookList.FirstOrDefault();
                SelectedBook.Value = book;
                bookId = book.Id.Value;
            }
        }

        /// <summary>
        /// 選択された帳簿・収支に対する分類以下の選択肢を作成する。
        /// </summary>
        /// <param name="bookId"></param>
        private void CreateCategoryCandidate(int bookId, int inexId)
        {
            CategoryList.Clear();
            var catTree = BookToItemTree.Children.FirstOrDefault(x => x.Id == bookId)?
                .Children.FirstOrDefault(x => x.Id == inexId);
            if (catTree == null || catTree.Children.Count == 0)
            {
                //　選択肢がない場合は分類の選択を空にする。
                SelectedCategory.Value = null;
                return;
            }
            CategoryList.Add(new ContentVM(0, "(すべて)"));
            foreach (var cat in catTree.Children)
            {
                CategoryList.Add(new ContentVM(cat.Id, cat.Name));
            }
            SelectedCategory.Value = CategoryList[0];
        }

        /// <summary>
        /// 費目の選択肢を作成する。
        /// </summary>
        /// <param name="bookId"></param>
        /// <param name="inexId"></param>
        /// <param name="catId"></param>
        private void CreateItemCandidate(int bookId, int inexId, int catId)
        {
            ItemList.Clear();
            // 現在選択されている分類における費目の選択肢を作成する。
            if (catId == 0)
            {
                //　分類：すべて
                var inex = BookToItemTree.Children.FirstOrDefault(x => x.Id == bookId)?
                    .Children.FirstOrDefault(x => x.Id == inexId);
                if (inex != null)
                {
                    foreach (var cat in inex.Children)
                    {
                        foreach (var item in cat.Children)
                        {
                            ItemList.Add(new ContentVM(item.Id, item.Name));
                        }
                    }
                }
            }
            else
            {
                var cat = BookToItemTree.Children.FirstOrDefault(x => x.Id == bookId)?
                    .Children.FirstOrDefault(x => x.Id == inexId)?
                    .Children.FirstOrDefault(x => x.Id == catId);
                if (cat != null)
                {
                    foreach (var item in cat.Children)
                    {
                        ItemList.Add(new ContentVM(item.Id, item.Name));
                    }
                }
            }
            SelectedItem.Value = (ItemList.Count > 0) ? ItemList.First() : null;
        }

        /// <summary>
        /// 編集モード(追加/編集)
        /// </summary>
        private TopicEditMode Mode = TopicEditMode.AddMode;

        /// <summary>
        /// 明細ID。編集対象の明細ID、または0(追加の場合)
        /// </summary>
        private int TopicId;

        /// <summary>
        /// メッセージ
        /// </summary>
        public BindableReactiveProperty<string> Message { get; }

        /// <summary>
        /// 帳簿から費目に至る選択肢のツリー。
        /// Viewに対応する情報は存在しない。
        /// </summary>
        private SimpleTreeNode BookToItemTree;

        /// <summary>
        /// 帳簿の選択肢
        /// </summary>
        public ObservableList<ContentVM> BookList { get; }

        /// <summary>
        /// 帳簿の選択肢(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<ContentVM> BookListView { get; }

        /// <summary>
        /// 選択された帳簿項目
        /// </summary>
        public BindableReactiveProperty<ContentVM> SelectedBook { get; }

        /// <summary>
        /// 帳簿選択変更イベント
        /// </summary>
        public ReactiveCommand SelectedBookChangedCommand { get; }
        public void SelectedBookChanged()
        {
            ChangeCategoryCandidate();
        }

        /// <summary>
        /// 帳簿選択の有効/無効
        /// </summary>
        public BindableReactiveProperty<bool> IsBookEnabled { get; }


        /// <summary>
        /// 日付
        /// </summary>
        public BindableReactiveProperty<DateTime> TopicDate { get; }

        /// <summary>
        /// 収支の選択肢
        /// </summary>
        public ObservableList<ContentVM> InExList { get; }

        /// <summary>
        /// 収支の選択肢(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<ContentVM> InExListView { get; }

        /// <summary>
        /// 選択された収支項目
        /// </summary>
        public BindableReactiveProperty<ContentVM> SelectedInEx { get; }

        /// <summary>
        /// 帳簿選択変更イベント
        /// </summary>
        public ReactiveCommand SelectedInExChangedCommand { get; }
        public void SelectedInExChanged()
        {
            ChangeCategoryCandidate();
        }

        /// <summary>
        /// 分類選択変更
        /// </summary>
        private void ChangeCategoryCandidate()
        {
            if (SelectedBook.Value == null || SelectedInEx.Value == null)
            {
                CreateCategoryCandidate(-1, -1);
                return;
            }
            var bookId = SelectedBook.Value.Id.Value;
            var inexId = SelectedInEx.Value.Id.Value;
            CreateCategoryCandidate(bookId, inexId);
        }

        /// <summary>
        /// 分類の選択肢
        /// </summary>
        public ObservableList<ContentVM> CategoryList { get; }

        /// <summary>
        /// 分類の選択肢(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<ContentVM> CategoryListView { get; }

        /// <summary>
        /// 選択された分類項目
        /// </summary>
        public BindableReactiveProperty<ContentVM> SelectedCategory { get; }

        /// <summary>
        /// 分類選択変更イベント
        /// </summary>
        public ReactiveCommand SelectedCategoryChangedCommand { get; }
        public void SelectedCategoryChanged()
        {
            if (SelectedBook.Value == null || SelectedInEx.Value == null || SelectedCategory.Value == null)
            {
                CreateItemCandidate(-1, -1, -1);
                return;
            }
            var bookId = SelectedBook.Value.Id.Value;
            var inexId = SelectedInEx.Value.Id.Value;
            var catId = SelectedCategory.Value.Id.Value;
            CreateItemCandidate(bookId, inexId, catId);
        }

        /// <summary>
        /// 費目の選択肢
        /// </summary>
        public ObservableList<ContentVM> ItemList { get; }

        /// <summary>
        /// 費目の選択肢(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<ContentVM> ItemListView { get; }

        /// <summary>
        /// 選択された費目項目
        /// </summary>
        public BindableReactiveProperty<ContentVM> SelectedItem { get; }

        /// <summary>
        /// 費目選択変更イベント
        /// </summary>
        public ReactiveCommand SelectedItemChangedCommand { get; }
        public void SelectedItemChanged()
        {
            if (SelectedItem.Value == null) return;
            var itemId = SelectedItem.Value.Id.Value;
            CreateRemarksCandidate(itemId);
        }

        /// <summary>
        /// 備考の入力補助選択肢を読み込む
        /// </summary>
        /// <param name="itemId">費目ID</param>
        private void CreateRemarksCandidate(int itemId)
        {
            // 選択肢を入れ替えるとテキストも消えるのでいったん退避しておく
            var selNote = SelectedNote.Value;
            var dbo = new DBOperation();
            var notelist = dbo.ReadNoteHistOfItem(itemId);
            NoteList.Clear();
            foreach(var note in notelist)
            {
                NoteList.Add(note);
            }
            SelectedNote.Value = selNote;
        }


        /// <summary>
        /// 金額
        /// </summary>
        public BindableReactiveProperty<string> Price { get; }

        /// <summary>
        /// 選択された帳簿の小数桁数
        /// </summary>
        public BindableReactiveProperty<int> DecPlace { get; }

        /// <summary>
        /// 特別会計の選択肢
        /// </summary>
        public ObservableList<ContentVM> SpecialList { get; }

        /// <summary>
        /// 特別会計の選択肢(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<ContentVM> SpecialListView { get; }

        /// <summary>
        /// 選択された特別会計項目
        /// </summary>
        public BindableReactiveProperty<ContentVM> SelectedSpecial { get; }

        /// <summary>
        /// 備考の選択肢
        /// </summary>
        public ObservableList<string> NoteList { get; }

        /// <summary>
        /// 備考の選択肢(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<string> NoteListView { get; }

        /// <summary>
        /// 選択/入力された備考項目
        /// </summary>
        public BindableReactiveProperty<string> SelectedNote { get; }


        /// <summary>
        /// 登録して続ける
        /// </summary>
        public ReactiveCommand EnterContinueCommand { get; }
        // フラグは登録して閉じる方と共用
        public void EnterContinue()
        {
            // 登録して入力を続ける
            if (!DoEnter()) return; // 登録できなければ入力内容を残す
            InitAddContinueMode(this.SelectedBook.Value.Id.Value);
        }


        /// <summary>
        /// 登録
        /// </summary>
        public ReactiveCommand EnterCommand { get; }
        public BindableReactiveProperty<bool> CanEnterFlg { get; }
        private void ChangeCanEnter()
        {
            CanEnterFlg.Value = true;
        }
        public void Enter()
        {
            // 登録して閉じる
            if (!DoEnter()) return; // 登録できなければそのまま続ける
            this.CloseCommand.Execute(true);
        }

        /// <summary>
        /// 明細を登録する
        /// </summary>
        /// <returns>true - 登録した、false - 入力エラーのため登録していない。</returns>
        private bool DoEnter()
        {
            var bookId = this.SelectedBook.Value.Id.Value;
            if (this.SelectedItem.Value == null)
            {
                MessageBoxService.Show($"費目が空です。");
                return false;
            }
            var itemId = this.SelectedItem.Value.Id.Value;
            var topicDate = this.TopicDate.Value;
            var income = 0L;
            var expense = 0L;
            var price = 0L;
            if (!Money.TryParse(this.Price.Value, this.DecPlace.Value, out price))
            {
                MessageBoxService.Show($"金額が未入力または不正です。");
                return false;
            }
            if (this.SelectedInEx.Value.Id.Value==(int)TopicInEx.Income)
            {
                income = price;
            }
            else
            {
                expense = price;
            }
            var special = this.SelectedSpecial.Value.Id.Value;
            var note = this.SelectedNote.Value;
            var topic = new TopicItem(this.TopicId, bookId, itemId, "", topicDate, income, expense, 0, special, note);

            // 明細を登録
            var dbo = new DBOperation();
            if (Mode == TopicEditMode.AddMode)
            {
                dbo.RegisterNewTopic(topic);
            }
            else
            {
                dbo.RegisterExistTopic(topic);
            }
            // 備考の履歴を登録
            if (note != "")
            {
                var notes = new List<string>();
                notes.Add(note);
                foreach (var x in NoteList)
                {
                    if (!notes.Contains(x))
                    {
                        notes.Add(x);
                    }
                    if (notes.Count >= 20) break;
                }
                dbo.WriteNoteHistOfItem(itemId, notes);
            }
            return true;
        }

        /// <summary>
        /// キャンセル
        /// </summary>
        public ReactiveCommand CancelCommand { get; }
        public BindableReactiveProperty<bool> CanCancelFlg { get; }
        private void ChangeCanCancel()
        {
            CanCancelFlg.Value = true;
        }
        public void Cancel()
        {
            // 登録せずに閉じる
            // キャンセルで終わってもその前に「続けて入力」で登録しているかもしれない。
            // メイン画面は必ず更新することになるけど一応ボタン通りの値を返す。
            this.CloseCommand.Execute(false);
        }

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public TopicEditDialogViewModel()
        {
            // 初期値の設定はInit()で行うのでここでは行わない。

            this.CloseCommand = new ReactiveCommand<bool>().AddTo(ref disposables); // View 側でSubscribe

            this.Message = new BindableReactiveProperty<string>();

            var dbo = new DBOperation();
            BookToItemTree = dbo.ReadBookToItemTree();
            // 帳簿のリスト
            BookList = new ObservableList<ContentVM>();
            BookListView = BookList.ToNotifyCollectionChanged().AddTo(ref disposables);
            foreach (var book in BookToItemTree.Children)
            {
                BookList.Add(new ContentVM(book.Id, book.Name));
            }
            this.SelectedBook = new BindableReactiveProperty<ContentVM>().AddTo(ref disposables);
            var decPlaces = dbo.ReadBookList().ToDictionary(x => x.Id, x => x.DecPlace);
            this.DecPlace = new BindableReactiveProperty<int>().AddTo(ref disposables);
            this.SelectedBook.Subscribe(x => this.DecPlace.Value = (x != null) ? decPlaces.GetValueOrDefault(x.Id.Value) : 0).AddTo(ref disposables);
            this.SelectedBookChangedCommand = new ReactiveCommand().AddTo(ref disposables);
            this.SelectedBookChangedCommand.Subscribe(x => SelectedBookChanged());
            this.IsBookEnabled = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.TopicDate = new BindableReactiveProperty<DateTime>().AddTo(ref disposables);

            // 収支のリスト
            this.InExList = new ObservableList<ContentVM>();
            this.InExListView = InExList.ToNotifyCollectionChanged().AddTo(ref disposables);
            this.InExList.Add(new ContentVM((int)TopicInEx.Income, "収入").AddTo(ref disposables));
            this.InExList.Add(new ContentVM((int)TopicInEx.Expense, "支出").AddTo(ref disposables));
            this.SelectedInEx = new BindableReactiveProperty<ContentVM>().AddTo(ref disposables);
            this.SelectedInExChangedCommand = new ReactiveCommand().AddTo(ref disposables);
            this.SelectedInExChangedCommand.Subscribe(x => SelectedInExChanged());
            //this.SelectedInEx.Value = InExList.Last();

            //　分類のリスト
            this.CategoryList = new ObservableList<ContentVM>();
            this.CategoryListView=CategoryList.ToNotifyCollectionChanged().AddTo(ref disposables);
            this.SelectedCategory = new BindableReactiveProperty<ContentVM>().AddTo(ref disposables);
            this.SelectedCategoryChangedCommand = new ReactiveCommand().AddTo(ref disposables);
            this.SelectedCategoryChangedCommand.Subscribe(x => SelectedCategoryChanged());

            //　費目のリスト
            this.ItemList = new ObservableList<ContentVM>();
            this.ItemListView = ItemList.ToNotifyCollectionChanged().AddTo(ref disposables);
            this.SelectedItem = new BindableReactiveProperty<ContentVM>().AddTo(ref disposables);
            this.SelectedItemChangedCommand = new ReactiveCommand().AddTo(ref disposables);
            this.SelectedItemChangedCommand.Subscribe(x=>SelectedItemChanged());

            this.Price = new BindableReactiveProperty<string>().AddTo(ref disposables);
            // 特別会計のリスト
            this.SpecialList = new ObservableList<ContentVM>();
            this.SpecialListView = SpecialList.ToNotifyCollectionChanged().AddTo(ref disposables);
            this.SpecialList.Add(new ContentVM(0, "通常").AddTo(ref disposables));
            this.SpecialList.Add(new ContentVM(1, "月次特別").AddTo(ref disposables));
            this.SpecialList.Add(new ContentVM(2, "年次特別").AddTo(ref disposables));
            this.SelectedSpecial = new BindableReactiveProperty<ContentVM>().AddTo(ref disposables);
            this.SelectedSpecial.Value = SpecialList[0];

            this.NoteList = new ObservableList<string>();
            this.NoteListView = NoteList.ToNotifyCollectionChanged().AddTo(ref disposables);
            this.SelectedNote = new BindableReactiveProperty<string>().AddTo(ref disposables);

            this.CanEnterFlg = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.EnterContinueCommand = this.CanEnterFlg.ToReactiveCommand().AddTo(ref disposables);
            this.EnterContinueCommand.Subscribe(x => EnterContinue());
            this.EnterCommand = this.CanEnterFlg.ToReactiveCommand().AddTo(ref disposables);
            this.EnterCommand.Subscribe(x => Enter());
            this.CanCancelFlg = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.CancelCommand = this.CanCancelFlg.ToReactiveCommand().AddTo(ref disposables);
            this.CancelCommand.Subscribe(x => Cancel());

            ChangeCommandFlags();
        }

        /// <summary>
        /// 現在の状態に合わせてコマンドの有効無効を切り替える。
        /// </summary>
        private void ChangeCommandFlags()
        {
            ChangeCanEnter();
            ChangeCanCancel();
        }

        public bool CanCloseDialog()
        {
            return true;
        }

        public void OnDialogClosed()
        {
            this.Dispose();
        }

    }


}
