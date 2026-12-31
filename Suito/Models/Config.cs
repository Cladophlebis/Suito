using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;

namespace Suito.Models
{
    /// <summary>
    /// 設定内容を保持するクラス。JSONファイルの内容に対応する。
    /// </summary>
    public class Config
    {
        /// <summary>
        /// 説明
        /// </summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = "";

        public class MainWindowConfig
        {
            /// <summary>
            /// ウィンドウ位置(Left)(物理座標)
            /// </summary>
            [JsonPropertyName("left")]
            public int Left { get; set; }

            /// <summary>
            /// ウィンドウ位置(Top)(物理座標)
            /// </summary>
            [JsonPropertyName("top")]
            public int Top { get; set; }

            /// <summary>
            /// ウィンドウサイズ(Width)(論理サイズ)
            /// </summary>
            [JsonPropertyName("width")]
            public double Width { get; set; } = 940d;

            /// <summary>
            /// ウィンドウサイズ(Height)(論理サイズ)
            /// </summary>
            [JsonPropertyName("height")]
            public double Height { get; set; } = 600d;
        }

        public class TopicListListViewConfig
        {
            /// <summary>
            /// 日付(Width)
            /// </summary>
            [JsonPropertyName("date_width")]
            public double DateWidth { get; set; } = 70d;
            /// <summary>
            /// 特殊(Width)
            /// </summary>
            [JsonPropertyName("special_width")]
            public double SpecialWidth { get; set; } = 25d;
            /// <summary>
            /// 費目(Width)
            /// </summary>
            [JsonPropertyName("item_name_width")]
            public double ItemNameWidth { get; set; } = 135d;
            /// <summary>
            /// 収入(Width)
            /// </summary>
            [JsonPropertyName("income_width")]
            public double IncomeWidth { get; set; } = 75d;
            /// <summary>
            /// 支出(Width)
            /// </summary>
            [JsonPropertyName("expense_width")]
            public double ExpenseWidth { get; set; } = 75d;
            /// <summary>
            /// 残高(Width)
            /// </summary>
            [JsonPropertyName("balance_width")]
            public double BalanceWidth { get; set; } = 75d;
            /// <summary>
            /// 備考(Width)
            /// </summary>
            [JsonPropertyName("note_width")]
            public double NoteWidth { get; set; } = 180d;
        }

        public class SummaryListListViewConfig
        {
            /// <summary>
            /// 費目(Width)
            /// </summary>
            [JsonPropertyName("item_name_width")]
            public double ItemNameWidth { get; set; } = 135d;
            /// <summary>
            /// 金額(Width)
            /// </summary>
            [JsonPropertyName("money_width")]
            public double MoneyWidth { get; set; } = 75d;
        }

        public class MainGridConfig
        {
            [JsonPropertyName("topic_list_width")]
            public double TopicListWidth { get; set; } = 640d;
        }

        [JsonPropertyName("main_window")]
        public MainWindowConfig MainWindow { get; set; } = new();

        [JsonPropertyName("topic_list_view")]
        public TopicListListViewConfig TopicListView { get; set; } = new();

        [JsonPropertyName("summary_list_view")]
        public SummaryListListViewConfig SummaryListView { get; set; } = new();



        [JsonPropertyName("main_grid")]
        public MainGridConfig MainGrid { get; set; } = new();

        /// <summary>
        /// 月初日(1～28)。
        /// <para>月初日が1-14日→月度は当月始まり、15-28日→月度は前月始まりとなる。</para>
        /// <para>
        /// Ex. 1→3月1日～3月31日(4月1日の前日)が3月度。25→2月25日～3月24日(3月25日の前日)が3月度。
        /// </para>
        /// </summary>
        [JsonPropertyName("month_begin_day")]
        public int MonthBeginDay { get; set; } = 1;

        /// <summary>
        /// 年度開始月(1～12)。
        /// <para>
        /// Ex. (月初日が1の場合) 4→2001年4月1日～2002年3月(2002年4月1日の前日)が2001年度。
        /// </para>
        /// </summary>
        [JsonPropertyName("year_begin_month")]
        public int YearBeginMonth { get; set; } = 1;

        /// <summary>
        /// 表示サイズ(0:小、1:中、2:大)。「小」がWindows標準の文字の大きさにあたる。
        /// </summary>
        [JsonPropertyName("display_size")]
        public DisplaySize DisplaySize { get; set; } = DisplaySize.Small;


        /// <summary>
        /// 設定内容が無効な場合にデフォルトの値を設定する
        /// </summary>
        public void Adjust()
        {
            // 説明は常に上書き
            this.Description = "Suitoの設定ファイルです。プログラム以外での変更は想定されていません。";

            // ウィンドウ幅を調整
            if (this.MainWindow.Width < 200 || this.MainWindow.Width > 10000)
            {
                this.MainWindow.Width = 400;
            }

            // 表示サイズが未定義の値なら「小」にする
            if (!Enum.IsDefined(this.DisplaySize))
            {
                this.DisplaySize = DisplaySize.Small;
            }
        }

    }
}
