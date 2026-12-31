using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace Cladophlebis.Utils
{
    /// <summary>
    /// ダイアログ表示用のインターフェース
    /// </summary>
    public interface IDialogService<Tvm, Tp>
    {
        (bool? Result, Tvm? ViewModel) ShowDialog(Tp parameters);
    }
}
