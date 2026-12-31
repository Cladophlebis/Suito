using Cladophlebis.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
//using Newtonsoft.Json;
using static System.Environment;

namespace Suito.Models
{
    /// <summary>
    /// ConfigManagerのラッパークラス。
    /// <para>ConfigManager&lt;Config>を初期化して唯一のインスタンスとして使用する。</para>
    /// </summary>
    public static class ConfMgr
    {
        /// <summary>
        /// ConfigManager&lt;Config>のインスタンス
        /// </summary>
        public static ConfigManager<Config> Manager { get; }

        /// <summary>
        /// スタティックコンストラクタ
        /// </summary>
        static ConfMgr()
        {
            Manager = new ConfigManager<Config>(@"Cladophlebis\Suito\config.json");
            Manager.Conf.Adjust();
        }
    }
}
