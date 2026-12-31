using ObservableCollections;
using R3;
using Suito.Models;

using ItemTreeNode = Cladophlebis.Utils.GenericTreeNode<Suito.Models.ItemTreeNodeContent>;

namespace Suito.ViewModels
{
    /// <summary>
    /// 主にTreeView用の項目内容を格納する汎用クラス。
    /// </summary>
    public class ContentTreeNodeVM : ViewModelBase
    {
        public BindableReactiveProperty<int> Id { get; }

        public BindableReactiveProperty<string> Name { get; }


        public BindableReactiveProperty<bool> IsExpanded { get; }


        public BindableReactiveProperty<bool> IsSelected { get; }

        /// <summary>
        /// 親ノード
        /// </summary>
        public BindableReactiveProperty<ContentTreeNodeVM> Parent { get; }


        /// <summary>
        /// 階層の深さ。最上位は0。
        /// </summary>
        public CategoryItemTreeLevel Level
        {
            get
            {
                var par = Parent.Value;
                if (par == null) return CategoryItemTreeLevel.Top;
                return par.Level + 1;
            }
        }

        /// <summary>
        /// 子ノード
        /// </summary>
        public ObservableList<ContentTreeNodeVM>? Children { get; }

        /// <summary>
        /// 子ノード(Viewに紐づけるもの)
        /// </summary>
        public INotifyCollectionChangedSynchronizedViewList<ContentTreeNodeVM> ChildrenView { get; }

        /// <summary>
        /// 選択されたノード。
        /// このノード以下で選択されたものがある場合はそのノードを返す。
        /// 無い場合はnullを返す。
        /// </summary>
        public ContentTreeNodeVM? SelectedNode
        {
            get 
            {
                if (this.IsSelected.Value) return this;
                return this.Children.Select(x => x.SelectedNode).FirstOrDefault(x => x != null);
            }
        }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="id">ノードID</param>
        /// <param name="name">ノード名</param>
        /// <param name="children">子ノード群</param>
        public ContentTreeNodeVM(int id = 0, string name = "", ObservableList<ContentTreeNodeVM> children = null)
        {
            this.Id = new BindableReactiveProperty<int>(id).AddTo(ref disposables);
            this.Name = new BindableReactiveProperty<string>(name).AddTo(ref disposables);
            this.Parent = new BindableReactiveProperty<ContentTreeNodeVM>().AddTo(ref disposables);
            this.IsExpanded = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.IsSelected = new BindableReactiveProperty<bool>().AddTo(ref disposables);
            this.Children = (children == null) ? new ObservableList<ContentTreeNodeVM>() : children;
            this.ChildrenView=Children.ToNotifyCollectionChanged().AddTo(ref disposables);
        }

        public ContentTreeNodeVM(ItemTreeNode ctn):this(ctn.Id,ctn.Name)
        {
            foreach(var child in ctn.Children)
            {
                this.AddChild(new ContentTreeNodeVM(child).AddTo(ref disposables));
            }
        }

        /// <summary>
        /// 子ノードを末尾に追加する。
        /// 追加する子ノードの親ノードを適切に設定する。
        /// </summary>
        /// <param name="node">追加する子ノード</param>
        public void AddChild(ContentTreeNodeVM node)
        {
            node.Parent.Value = this;
            this.Children.Add(node);
        }

        /// <summary>
        /// 子ノードを指定位置に挿入する。
        /// 追加する子ノードの親ノードを適切に設定する。
        /// </summary>
        /// <param name="node">挿入する子ノード</param>
        public void InsertChild(int index, ContentTreeNodeVM node)
        {
            node.Parent.Value = this;
            this.Children.Insert(index, node);
        }

        /// <summary>
        /// このノードから指定階層だけ下位ノードのIDの最大値を得る。
        /// 最上位ノードから呼び出されることを想定している。
        /// </summary>
        /// <param name="lv">階層深さ</param>
        /// <returns></returns>
        public int MaxId(int lv)
        {
            // 下位から取得する場合(下位が無ければ0)
            if (lv>0)
            {
                return this.Children.Any() ? this.Children.Max(x => x.MaxId(lv-1)) : 0;
            }
            //　自分自身の階層の場合は自身のIDを返す。
            return this.Id.Value;
        }

        /// <summary>
        /// 最上位ノードを得る。
        /// </summary>
        /// <returns>最上位ノード</returns>
        public ContentTreeNodeVM Top()
        {
            if (this.Parent.Value == null) return this;
            return this.Parent.Value.Top();
        }

        /// <summary>
        /// すべての子ノードを展開する
        /// </summary>
        public void ExpandAll()
        {
            // 子ノードが無い場合は何もしない
            if (Children == null) return;

            this.IsExpanded.Value = true;
            foreach (var item in Children)
            {
                item.ExpandAll();
            }
        }
    }
}
