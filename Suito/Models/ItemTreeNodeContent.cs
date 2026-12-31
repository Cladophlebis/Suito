using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Suito.Models
{
    /// <summary>
    /// <see cref="GenericTreeNode{T}"/>に指定するためのコンテナ。
    /// </summary>
    /// <example><code>
    /// // ジェネリッククラスの別名を指定しておく
    /// using ItemTreeNode = Suito.Models.ContentTreeNode<ItemTreeNodeContent>;
    /// //
    /// var node = new ItemTreeNode();
    /// node.C.IsVisible = false;
    /// </code></example>
    public class ItemTreeNodeContent
    {
        /// <summary>
        /// true - このノードは表示対象、 false - 表示対象でない。
        /// </summary>
        public bool IsVisible { get; set; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public ItemTreeNodeContent()
        {
            IsVisible = true;
        }

    }
}
