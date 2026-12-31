using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace Cladophlebis.Utils
{
    /// <summary>
    /// IdとName要素を持つ、ツリー構造の汎用クラス。
    /// </summary>
    public class GenericTreeNode<T> where T : new()
    {
        public int Id { get; }

        public string Name { get; }

        /// <summary>
        /// IDと名前以外の内容。
        /// <para>通常、ここには何らかのクラスを割り当てて、<c>node.C.Something</c>のように使用する。</para>
        /// </summary>
        public T C { get; set; }


        public GenericTreeNode<T>? Parent { get; private set; }


        /// <summary>
        /// 階層の深さ。最上位は0。
        /// </summary>
        public int Level
        {
            get
            {
                var par = Parent;
                if (par == null) return 0;
                return par.Level + 1;
            }
        }

        public List<GenericTreeNode<T>> Children { get; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="id">ノードID</param>
        /// <param name="name">ノード名</param>
        /// <param name="children">子ノード群</param>
        public GenericTreeNode(int id = 0, string name = "", List<GenericTreeNode<T>>? children = null)
        {
            this.Id = id;
            this.Name = name;
            this.Parent = null;
            this.Children = (children == null) ? new List<GenericTreeNode<T>>() : children;
            this.C = new T();
        }

        /// <summary>
        /// 子ノードを末尾に追加する。
        /// 追加する子ノードの親ノードを適切に設定する。
        /// </summary>
        /// <param name="node">追加する子ノード</param>
        public void AddChild(GenericTreeNode<T> node)
        {
            node.Parent = this;
            this.Children.Add(node);
        }

        /// <summary>
        /// 子ノードを指定位置に挿入する。
        /// 追加する子ノードの親ノードを適切に設定する。
        /// </summary>
        /// <param name="node">挿入する子ノード</param>
        public void InsertChild(int index, GenericTreeNode<T> node)
        {
            node.Parent = this;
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
            return this.Id;
        }

        /// <summary>
        /// 最上位ノードを得る。
        /// </summary>
        /// <returns>最上位ノード</returns>
        public GenericTreeNode<T> Top()
        {
            if (this.Parent == null) return this;
            return this.Parent.Top();
        }

    }

}
