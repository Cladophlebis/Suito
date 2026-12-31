using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Suito.Models
{
    /// <summary>
    /// 集計の1行分を表すクラス。
    /// </summary>
    public class SummaryItem
    {
        /// <summary>
        /// 項目レベル(収支/分類/費目)
        /// </summary>
        public CategoryItemTreeLevel Level { get; set; }

        /// <summary>
        /// 項目ID（項目レベルによって費目IDだったり分類IDだったり）
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 項目名
        /// </summary>
        public string Name { get; set; }

        public string NameView
        {
            get
            {
                var lvpfx = new string[] { "","","","   "};
                return lvpfx[(int)Level] + Name;
            }
        }

        /// <summary>
        /// 金額
        /// </summary>
        public decimal Money { get; set; }

        /// <summary>
        /// 帳簿の小数桁数。表示用の項目で使用する。
        /// </summary>
        public int DecPlace { get; set; }

        /// <summary>
        /// 金額(表示用)
        /// </summary>
        public string MoneyView => Models.Money.Format(Money, DecPlace);

        public SummaryItem(CategoryItemTreeLevel level, int id, string name, decimal money)
        {
            this.Level = level;
            this.Id = id;
            this.Name = name;
            this.Money = money;
        }
    }
}
