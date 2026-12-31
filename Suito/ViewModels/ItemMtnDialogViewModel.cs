using Cladophlebis.Utils;
using ObservableCollections;
using R3;
using Suito.Models;
using WpfMessageBoxLibrary;

namespace Suito.ViewModels
{
    /// <summary>
    /// 費目の設定。変更は操作のたびにDBに反映する。
    /// </summary>
    public class ItemMtnDialogViewModel : ViewModelBase
    {
        /// <summary>
        /// ツリーの最上位(画面には表示しない)
        /// </summary>
        private readonly ContentTreeNodeVM TopNode;

        /// <summary>
        /// 収支-分類-費目のツリー(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<ContentTreeNodeVM> CategoryItemRootNodesView => TopNode.ChildrenView;

        /// <summary>
        /// 選択された項目(Viewから設定される)
        /// </summary>
        public BindableReactiveProperty<ContentTreeNodeVM?> SelectedNode { get; }

        /// <summary>
        /// メッセージボックスのサービス。コンストラクタの後にViewが設定する。
        /// </summary>
        public WpfMessageBoxService MessageBoxService { get; set; } = null!;

        /// <summary>
        /// テキスト入力ダイアログサービス
        /// </summary>
        public IDialogService<TextEditDialogViewModel, TextEditDialogViewModel.InitParams> TextEditDialogService { get; set; } = null!;

        /// <summary>
        /// 名称を入力する。
        /// </summary>
        /// <param name="message">説明のメッセージ</param>
        /// <param name="text">初期値</param>
        /// <returns>入力された名称。キャンセルされた場合はnull。</returns>
        private string? InputName(string message, string text)
        {
            var param = new TextEditDialogViewModel.InitParams(message, text);
            (var ret, var vm) = TextEditDialogService.ShowDialog(param);
            return (ret == true) ? vm?.Text.Value : null;
        }

        /// <summary>
        /// ノードを指定位置に置いて選択する。
        /// </summary>
        /// <param name="parent">親ノード</param>
        /// <param name="index">位置</param>
        /// <param name="node">ノード</param>
        private void InsertAndSelect(ContentTreeNodeVM parent, int index, ContentTreeNodeVM node)
        {
            parent.InsertChild(index, node);
            parent.IsExpanded.Value = true; // 閉じていると選択できない
            node.IsSelected.Value = true;
        }

        /// <summary>
        /// 分類追加ボタン
        /// </summary>
        public ReactiveCommand Add1Command { get; }
        public BindableReactiveProperty<bool> CanAdd1Flg { get; }

        /// <summary>
        /// 分類を追加する。
        /// </summary>
        public void Add1()
        {
            var sn = this.SelectedNode.Value;
            if (sn == null) return;

            // 費目が選択されている場合は、その費目が所属する分類を基準にする。
            if (sn.Level == CategoryItemTreeLevel.Item) sn = sn.Parent.Value;
            var isInEx = (sn.Level == CategoryItemTreeLevel.InEx);
            var parent = isInEx ? sn : sn.Parent.Value;
            var idx = isInEx ? parent.Children.Count : parent.Children.IndexOf(sn) + 1;
            var message = isInEx
                ? $"新しい分類を、{sn.Name.Value}下位の最後に追加します。"
                : $"新しい分類を、分類[{sn.Name.Value}]の次に追加します。";

            var name = InputName(message, "分類" + (TopNode.MaxId(2) + 1));
            if (name == null) return;
            var id = new DBOperation().AddCategory(parent.Id.Value, name, idx);
            InsertAndSelect(parent, idx, new ContentTreeNodeVM(id, name));
        }

        /// <summary>
        /// 費目追加ボタン
        /// </summary>
        public ReactiveCommand Add2Command { get; }
        public BindableReactiveProperty<bool> CanAdd2Flg { get; }

        /// <summary>
        /// 費目を追加する。
        /// </summary>
        public void Add2()
        {
            var sn = this.SelectedNode.Value;
            if (sn == null || sn.Level < CategoryItemTreeLevel.Category) return;

            var isCategory = (sn.Level == CategoryItemTreeLevel.Category);
            var parent = isCategory ? sn : sn.Parent.Value;
            var idx = isCategory ? parent.Children.Count : parent.Children.IndexOf(sn) + 1;
            var message = isCategory
                ? $"新しい費目を、分類[{sn.Name.Value}]下位の最後に追加します。"
                : $"新しい費目を、費目[{sn.Name.Value}]の次に追加します。";

            var name = InputName(message, "費目" + (TopNode.MaxId(3) + 1));
            if (name == null) return;
            var id = new DBOperation().AddItem(parent.Id.Value, name, idx);
            InsertAndSelect(parent, idx, new ContentTreeNodeVM(id, name));
        }

        /// <summary>
        /// 分類/費目の編集ボタン
        /// </summary>
        public ReactiveCommand EditCommand { get; }
        public BindableReactiveProperty<bool> CanEditFlg { get; }

        /// <summary>
        /// 分類/費目の名称を変更する。
        /// </summary>
        public void Edit()
        {
            var sn = this.SelectedNode.Value;
            if (sn == null || sn.Level < CategoryItemTreeLevel.Category) return;

            var isCategory = (sn.Level == CategoryItemTreeLevel.Category);
            var name = InputName((isCategory ? "分類" : "費目") + "の名称を変更します。", sn.Name.Value);
            if (name == null) return;
            var dbo = new DBOperation();
            if (isCategory)
            {
                dbo.RenameCategory(sn.Id.Value, name);
            }
            else
            {
                dbo.RenameItem(sn.Id.Value, name);
            }
            sn.Name.Value = name;
        }

        /// <summary>
        /// 分類/費目の削除ボタン
        /// </summary>
        public ReactiveCommand DelCommand { get; }
        public BindableReactiveProperty<bool> CanDelFlg { get; }

        /// <summary>
        /// 分類/費目を削除する。明細が登録されている費目がある場合は削除しない。
        /// </summary>
        public void Del()
        {
            var sn = this.SelectedNode.Value;
            if (sn == null || sn.Level < CategoryItemTreeLevel.Category) return;

            var isCategory = (sn.Level == CategoryItemTreeLevel.Category);
            var target = (isCategory ? "分類" : "費目") + $"[{sn.Name.Value}]";
            var dbo = new DBOperation();

            var usedItemIds = dbo.ReadUsedItemIds();
            var items = isCategory ? sn.Children.ToList() : [sn];
            var usedNames = items.Where(x => usedItemIds.Contains(x.Id.Value)).Select(x => x.Name.Value).ToList();
            if (usedNames.Count > 0)
            {
                var reason = isCategory
                    ? $"{target}は、次の費目に明細が登録されているので削除できません。\n{string.Join("、", usedNames)}"
                    : $"{target}は明細が登録されているので削除できません。";
                MessageBoxService.Show(reason, "削除できません", WpfMessageBoxButton.OK, WpfMessageBoxImage.Exclamation);
                return;
            }

            var message = $"{target}を削除します。\n";
            if (items.Count > 0 && isCategory)
            {
                message += $"下位の費目 {items.Count} 件も削除されます。\n";
            }
            message += "この操作は元に戻せません。";
            var res = MessageBoxService.ShowDefaultCancel(message, "削除確認", WpfMessageBoxImage.Exclamation);
            if (res != WpfMessageBoxResult.OK) return;

            if (isCategory)
            {
                dbo.DeleteCategory(sn.Id.Value);
            }
            else
            {
                dbo.DeleteItem(sn.Id.Value);
            }

            // 次の項目を選択する。無ければ1つ前、それも無ければ親を選択する。
            var parent = sn.Parent.Value;
            var idx = parent.Children.IndexOf(sn);
            parent.Children.Remove(sn);
            var next = (parent.Children.Count > 0) ? parent.Children[Math.Min(idx, parent.Children.Count - 1)] : parent;
            next.IsSelected.Value = true;
        }

        /// <summary>
        /// ↑(上方移動)ボタン
        /// </summary>
        public ReactiveCommand UpCommand { get; }
        public BindableReactiveProperty<bool> CanUpFlg { get; }

        /// <summary>
        /// ↓(下方移動)ボタン
        /// </summary>
        public ReactiveCommand DownCommand { get; }
        public BindableReactiveProperty<bool> CanDownFlg { get; }

        /// <summary>
        /// 分類/費目を上下に移動する。
        /// 費目が分類の端にある場合は、同じ収支の隣の分類に移動する。
        /// </summary>
        /// <param name="offset">移動量(-1:上、1:下)</param>
        private void Move(int offset)
        {
            var sn = this.SelectedNode.Value;
            if (sn == null || sn.Level < CategoryItemTreeLevel.Category) return;

            var parent = sn.Parent.Value;
            var dstParent = parent;
            var dstIdx = parent.Children.IndexOf(sn) + offset;
            if (dstIdx < 0 || dstIdx >= parent.Children.Count)
            {
                if (sn.Level == CategoryItemTreeLevel.Category) return; // 分類は端なら何もしない。
                var gparent = parent.Parent.Value;
                var pidx = gparent.Children.IndexOf(parent) + offset;
                if (pidx < 0 || pidx >= gparent.Children.Count) return; // 分類も端なら何もしない。
                dstParent = gparent.Children[pidx];
                dstIdx = (offset < 0) ? dstParent.Children.Count : 0;
            }

            var dbo = new DBOperation();
            if (sn.Level == CategoryItemTreeLevel.Category)
            {
                dbo.MoveCategory(sn.Id.Value, dstIdx);
            }
            else
            {
                dbo.MoveItem(sn.Id.Value, dstParent.Id.Value, dstIdx);
            }
            parent.Children.Remove(sn);
            InsertAndSelect(dstParent, dstIdx, sn);
        }

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public ItemMtnDialogViewModel()
        {
            this.CanAdd1Flg = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.Add1Command = this.CanAdd1Flg.ToReactiveCommand().AddTo(ref disposables);
            this.Add1Command.Subscribe(x => Add1());
            this.CanAdd2Flg = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.Add2Command = this.CanAdd2Flg.ToReactiveCommand().AddTo(ref disposables);
            this.Add2Command.Subscribe(x => Add2());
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

            this.TopNode = new ContentTreeNodeVM(new DBOperation().ReadCategoryItemTree()).AddTo(ref disposables);
            this.TopNode.ExpandAll();

            this.SelectedNode = new BindableReactiveProperty<ContentTreeNodeVM?>().AddTo(ref disposables);
            this.SelectedNode.Subscribe(x => ChangeCommandFlags()).AddTo(ref disposables);
        }

        /// <summary>
        /// 現在の状態に合わせてコマンドの有効無効を切り替える。
        /// </summary>
        private void ChangeCommandFlags()
        {
            var sn = this.SelectedNode.Value;
            CanAdd1Flg.Value = (sn != null);
            // 分類の追加以外は、分類か費目が選択されている場合だけ可能
            var isEditable = (sn != null && sn.Level >= CategoryItemTreeLevel.Category);
            CanAdd2Flg.Value = isEditable;
            CanEditFlg.Value = isEditable;
            CanDelFlg.Value = isEditable;
            CanUpFlg.Value = isEditable;
            CanDownFlg.Value = isEditable;
        }
    }
}
