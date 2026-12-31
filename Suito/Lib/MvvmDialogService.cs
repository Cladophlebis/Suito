using Suito.Behaviors;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows;

namespace Cladophlebis.Utils
{
    /// <summary>
    /// ダイアログ表示の実装
    /// </summary>
    public class MvvmDialogService<Tw, Tvm, Tp> :IDialogService<Tvm, Tp> where Tw: Window , new() where Tvm : class
    {
        private readonly Window Owner;

        public MvvmDialogService(Window owner)
        {
            Owner = owner;
        }

        public (bool? Result, Tvm? ViewModel) ShowDialog(Tp parameters)
        {
            // Viewの生成とOwnerの設定
            var dlg = new Tw { Owner = this.Owner };

            // ViewModelの初期化
            if (dlg.DataContext is Tvm vm)
            {
                if (vm is IInitializable<Tp> handler)
                {
                    handler?.Init(parameters);
                }
                // ダイアログを表示して結果を返す
                return (dlg.ShowDialog(), vm);
            }

            return (false, default(Tvm));

        }
    }
}
