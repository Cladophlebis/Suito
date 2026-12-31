using Cladophlebis.Utils;
using ObservableCollections;
using R3;
using Suito.Models;
using WpfMessageBoxLibrary;

namespace Suito.ViewModels
{
    /// <summary>
    /// 帳簿の設定。変更は操作のたびにDBに反映する。
    /// </summary>
    public class BookMtnDialogViewModel : ViewModelBase
    {
        /// <summary>
        /// 帳簿のリスト。画面と連携。
        /// </summary>
        public ObservableList<BookVM> BookList { get; }

        /// <summary>
        /// 帳簿のリスト(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<BookVM> BookListView { get; }

        /// <summary>
        /// 選択された帳簿
        /// </summary>
        public BindableReactiveProperty<BookVM?> SelectedBook { get; }

        /// <summary>
        /// 帳簿の選択が変更されたとき
        /// </summary>
        private void SelectedBookChanged()
        {
            LoadItemRelChecked();
            ChangeCommandFlags();
        }

        /// <summary>
        /// 費目のリスト。画面と連携。
        /// </summary>
        public ObservableList<ContentVM> ItemRelList { get; }

        /// <summary>
        /// 費目のリスト(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<ContentVM> ItemRelListView { get; }

        /// <summary>
        /// 費目のチェックリストボックスが有効か。
        /// </summary>
        public BindableReactiveProperty<bool> ItemRelListEnabled { get; }

        /// <summary>
        /// 費目のチェック状態をDBから読み込んでいる間はtrue。
        /// 読み込みによるチェック状態の変化をDBに書き戻さないために使用する。
        /// </summary>
        private bool IsLoadingItemRel = false;

        /// <summary>
        /// メッセージボックスのサービス。コンストラクタの後にViewが設定する。
        /// </summary>
        public WpfMessageBoxService MessageBoxService { get; set; } = null!;

        /// <summary>
        /// 帳簿の追加と変更のダイアログサービス
        /// </summary>
        public IDialogService<BookEditDialogViewModel, BookEditDialogViewModel.InitParams> BookEditDialogService { get; set; } = null!;

        /// <summary>
        /// 選択されている帳簿に対する費目のチェック状態をDBから読み込む。
        /// </summary>
        private void LoadItemRelChecked()
        {
            var book = SelectedBook.Value;
            var checkedItems = (book != null) ? new DBOperation().ReadItemIdsOfBook(book.Id.Value) : new HashSet<int>();
            IsLoadingItemRel = true;
            try
            {
                foreach (var item in ItemRelList)
                {
                    item.IsChecked.Value = checkedItems.Contains(item.Id.Value);
                }
            }
            finally
            {
                IsLoadingItemRel = false;
            }
            ItemRelListEnabled.Value = (book != null);
        }

        /// <summary>
        /// 費目のチェック状態が変更されたとき
        /// </summary>
        /// <param name="item">費目</param>
        private void ItemRelCheckedChanged(ContentVM item)
        {
            if (IsLoadingItemRel) return;
            var book = SelectedBook.Value;
            if (book == null) return;
            new DBOperation().WriteBookItemRel(book.Id.Value, item.Id.Value, item.IsChecked.Value);
        }

        /// <summary>
        /// 追加ボタン
        /// </summary>
        public ReactiveCommand AddCommand { get; }

        public void Add()
        {
            var book = SelectedBook.Value;    // 帳簿が選択されていない場合でも追加できる。
            var text = "帳簿" + (BookList.Select(x => x.Id.Value).DefaultIfEmpty(0).Max() + 1);
            var message = "追加する帳簿の内容を入力してください。";
            if (book != null)
            {
                message += "\n[" + book.Name.Value + "]の後に追加します。";
            }
            var param = new BookEditDialogViewModel.InitParams("帳簿の追加", message, text, 0);
            (var ret, var vm) = BookEditDialogService.ShowDialog(param);
            if (ret != true || vm == null) return;

            var idx = (book != null) ? BookList.IndexOf(book) + 1 : BookList.Count;
            var name = vm.Name.Value;
            var decPlace = vm.DecPlace.Value;
            var id = new DBOperation().AddBook(name, decPlace, idx);
            var newBook = new BookVM(id, name, decPlace).AddTo(ref disposables);
            BookList.Insert(idx, newBook);
            SelectedBook.Value = newBook;
        }

        /// <summary>
        /// 編集ボタン
        /// </summary>
        public ReactiveCommand EditCommand { get; }
        public BindableReactiveProperty<bool> CanEditFlg { get; }

        public void Edit()
        {
            var book = SelectedBook.Value;
            if (book == null) return;

            var param = new BookEditDialogViewModel.InitParams("帳簿の変更", "帳簿の内容を変更します。", book.Name.Value, book.DecPlace.Value);
            (var ret, var vm) = BookEditDialogService.ShowDialog(param);
            if (ret != true || vm == null) return;

            var name = vm.Name.Value;
            var decPlace = vm.DecPlace.Value;
            new DBOperation().UpdateBook(book.Id.Value, name, decPlace);
            book.Name.Value = name;
            book.DecPlace.Value = decPlace;
        }

        /// <summary>
        /// 削除ボタン
        /// </summary>
        public ReactiveCommand DelCommand { get; }
        public BindableReactiveProperty<bool> CanDelFlg { get; }

        public void Del()
        {
            var book = SelectedBook.Value;
            if (book == null || BookList.Count <= 1) return;    // 帳簿は最低1つ必要

            var dbo = new DBOperation();
            var count = dbo.CountTopicsOfBook(book.Id.Value);
            var message = "帳簿[" + book.Name.Value + "]を削除します。\n";
            if (count > 0)
            {
                message += $"この帳簿に属する明細 {count} 件も削除されます。\n";
            }
            message += "この操作は元に戻せません。";
            var res = MessageBoxService.ShowDefaultCancel(message, "削除確認", WpfMessageBoxImage.Exclamation);
            if (res != WpfMessageBoxResult.OK) return;

            dbo.DeleteBook(book.Id.Value);
            var idx = BookList.IndexOf(book);
            BookList.Remove(book);
            SelectedBook.Value = BookList[Math.Min(idx, BookList.Count - 1)];
        }

        /// <summary>
        /// ↑ボタン
        /// </summary>
        public ReactiveCommand UpCommand { get; }
        public BindableReactiveProperty<bool> CanUpFlg { get; }

        /// <summary>
        /// ↓ボタン
        /// </summary>
        public ReactiveCommand DownCommand { get; }
        public BindableReactiveProperty<bool> CanDownFlg { get; }

        /// <summary>
        /// 選択されている帳簿の表示順を移動する。
        /// </summary>
        /// <param name="offset">移動量(-1:上、1:下)</param>
        private void Move(int offset)
        {
            var book = SelectedBook.Value;
            if (book == null) return;
            var idx = BookList.IndexOf(book);
            var newIdx = idx + offset;
            if (newIdx < 0 || newIdx >= BookList.Count) return;   // 端なら何もしない。

            var bookIds = BookList.Select(x => x.Id.Value).ToList();
            bookIds.RemoveAt(idx);
            bookIds.Insert(newIdx, book.Id.Value);
            new DBOperation().WriteBookOrder(bookIds);
            BookList.Remove(book);
            BookList.Insert(newIdx, book);
            SelectedBook.Value = book;  // リストから外したときに選択が解除されるので選択し直す。
        }

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public BookMtnDialogViewModel()
        {
            this.AddCommand = new ReactiveCommand().AddTo(ref disposables);
            this.AddCommand.Subscribe(x => Add());
            this.CanEditFlg = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.EditCommand = this.CanEditFlg.ToReactiveCommand().AddTo(ref disposables);
            this.EditCommand.Subscribe(x => Edit());
            this.CanDelFlg = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.DelCommand = this.CanDelFlg.ToReactiveCommand().AddTo(ref disposables);
            this.DelCommand.Subscribe(x => Del());
            this.CanUpFlg = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.UpCommand = this.CanUpFlg.ToReactiveCommand().AddTo(ref disposables);
            this.UpCommand.Subscribe(x => Move(-1));
            this.CanDownFlg = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.DownCommand = this.CanDownFlg.ToReactiveCommand().AddTo(ref disposables);
            this.DownCommand.Subscribe(x => Move(1));

            var dbo = new DBOperation();
            BookList = new ObservableList<BookVM>();
            BookListView = BookList.ToNotifyCollectionChanged().AddTo(ref disposables);
            foreach (var book in dbo.ReadBookList())
            {
                BookList.Add(new BookVM(book.Id, book.Name, book.DecPlace).AddTo(ref disposables));
            }

            ItemRelList = new ObservableList<ContentVM>();
            ItemRelListView = ItemRelList.ToNotifyCollectionChanged().AddTo(ref disposables);
            foreach (var (itemId, itemName, _) in dbo.ReadItemList())
            {
                var item = new ContentVM(itemId, itemName).AddTo(ref disposables);
                item.IsChecked.Skip(1).Subscribe(x => ItemRelCheckedChanged(item)).AddTo(ref disposables);
                ItemRelList.Add(item);
            }
            this.ItemRelListEnabled = new BindableReactiveProperty<bool>().AddTo(ref disposables);

            // 最初の帳簿を選択。Subscribeした時点で現在の値が通知されるので、費目のチェック状態もここで読み込まれる。
            this.SelectedBook = new BindableReactiveProperty<BookVM?>(BookList.FirstOrDefault()).AddTo(ref disposables);
            this.SelectedBook.Subscribe(x => SelectedBookChanged()).AddTo(ref disposables);
        }

        /// <summary>
        /// 現在の状態に合わせてコマンドの有効無効を切り替える。
        /// </summary>
        private void ChangeCommandFlags()
        {
            var isSelected = (SelectedBook.Value != null);
            CanEditFlg.Value = isSelected;
            CanDelFlg.Value = isSelected && BookList.Count > 1; // 帳簿は最低1つ必要
            CanUpFlg.Value = isSelected;
            CanDownFlg.Value = isSelected;
        }

    }
}
