using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Suito.Models
{
    /// <summary>
    /// 明細１つ分の情報を格納するクラス。
    /// </summary>
    public class TopicItem
    {
        /// <summary>
        /// この明細のID。
        /// </summary>
        public int TopicId { get; set; }

        /// <summary>
        /// 帳簿ID。
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// 費目ID。
        /// </summary>
        public int ItemId { get; set; }


        /// <summary>
        /// 費目名。
        /// </summary>
        public string ItemName { get; set; }


        /// <summary>
        /// 日付。
        /// </summary>
        public DateTime TopicDate { get; set; }

        private static readonly CultureInfo culinf = CultureInfo.CreateSpecificCulture("ja-JP");
        private const string DATEFORMAT = "dd日(ddd)";
        /// <summary>
        /// 日付(表示用)
        /// </summary>
        public string TopicDateView
        {
            get
            {
                return TopicDate.ToString(DATEFORMAT, culinf);
            }
        }

        /// <summary>
        /// 収入。
        /// </summary>
        public long Income { get; set; }

        /// <summary>
        /// 支出。
        /// </summary>
        public long Expense { get; set; }

        /// <summary>
        /// 残高。
        /// </summary>
        public long Balance { get; set; }

        /// <summary>
        /// 帳簿の小数桁数。表示用の項目で使用する。
        /// </summary>
        public int DecPlace { get; set; }

        /// <summary>
        /// 収入(表示用)。0の場合は空欄。
        /// </summary>
        public string IncomeView => ToView(Income);

        /// <summary>
        /// 支出(表示用)。0の場合は空欄。
        /// </summary>
        public string ExpenseView => ToView(Expense);

        /// <summary>
        /// 残高(表示用)。0の場合は空欄。
        /// </summary>
        public string BalanceView => ToView(Balance);

        private string ToView(long amount) => (amount == 0) ? "" : Money.Format(amount, DecPlace);

        /// <summary>
        /// 特別会計ID。0:通常、1:月次特別、2:年次特別(月次でも特別)、3:前月からの繰越(DBには登録しない)
        /// </summary>
        public int Special { get; set; }

        public string SpecialView
        {
            get
            {
                return (Special == 1) ? "M" : (Special == 2) ? "Y" : "";
            }
        }

        /// <summary>
        /// 備考。
        /// </summary>
        public string Note { get; set; }


        /// <summary>
        /// この項目が選択状態かどうか。
        /// </summary>
        public bool IsSelected { get; set; }


        /// <summary>
        /// コンストラクタ。
        /// </summary>
        /// <param name="topicId"></param>
        /// <param name="bookId"></param>
        /// <param name="itemId"></param>
        /// <param name="itemName"></param>
        /// <param name="topicDate"></param>
        /// <param name="income"></param>
        /// <param name="expense"></param>
        /// <param name="balance"></param>
        /// <param name="special"></param>
        /// <param name="note"></param>
        public TopicItem(int topicId, int bookId, int itemId, string itemName, DateTime topicDate, long income, long expense, long balance, int special, string note)
        {
            this.TopicId = topicId;
            this.BookId = bookId;
            this.ItemId = itemId;
            this.ItemName = itemName;
            this.TopicDate = topicDate;
            this.Income = income;
            this.Expense = expense;
            this.Balance = balance;
            this.Special = special;
            this.Note = note;
            this.IsSelected = false;
        }
    }
}
