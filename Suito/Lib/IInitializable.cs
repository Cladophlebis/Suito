using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace Cladophlebis.Utils
{
    /// <summary>
    /// 初期化処理のインターフェース
    /// </summary>
    public interface IInitializable<Tp>
    {
        void Init(Tp parameters);
    }
}
