namespace Suito.Models
{
    /// <summary>
    /// 年間集計表の1行分を表すクラス。
    /// </summary>
    public class AnnualSummaryRow
    {
        /// <summary>
        /// 項目レベル(収支/分類/費目)
        /// </summary>
        public CategoryItemTreeLevel Level { get; }

        /// <summary>
        /// 項目名(表示用)
        /// </summary>
        public string NameView { get; }

        /// <summary>
        /// 各月の金額。年度開始月から順に12か月分。
        /// </summary>
        public long[] Months { get; } = new long[AnnualSummary.MONTHS];

        /// <summary>
        /// 平均と合計を表示するかどうか
        /// </summary>
        private readonly bool hasTotal;

        /// <summary>
        /// 平均の対象にする月数(先頭の月から数える)
        /// </summary>
        private readonly int averageMonths;

        /// <summary>
        /// 前月までの平均。最小の単位(円、セントなど)未満は四捨五入。集計しない行や、対象の月がない場合はnull。
        /// </summary>
        public decimal? Average => hasTotal && averageMonths > 0
            ? Math.Round((decimal)Months.Take(averageMonths).Sum() / averageMonths, MidpointRounding.AwayFromZero)
            : null;

        /// <summary>
        /// 12か月分の合計。集計しない行の場合はnull。
        /// </summary>
        public long? Total => hasTotal ? Months.Sum() : null;

        /// <summary>
        /// 帳簿の小数桁数
        /// </summary>
        public int DecPlace { get; }

        /// <summary>
        /// 各月の金額(表示用)
        /// </summary>
        public IReadOnlyList<string> MonthsView => Months.Select(x => Money.Format(x, DecPlace)).ToList();

        /// <summary>
        /// 平均(表示用)
        /// </summary>
        public string AverageView => Average is decimal x ? Money.Format(x, DecPlace) : "";

        /// <summary>
        /// 合計(表示用)
        /// </summary>
        public string TotalView => Total is long x ? Money.Format(x, DecPlace) : "";

        public AnnualSummaryRow(CategoryItemTreeLevel level, string nameView, int decPlace, int averageMonths, bool hasTotal = true)
        {
            this.Level = level;
            this.NameView = nameView;
            this.DecPlace = decPlace;
            this.averageMonths = averageMonths;
            this.hasTotal = hasTotal;
        }
    }

    /// <summary>
    /// 特別会計の明細を集計に含めるかどうかの条件
    /// </summary>
    /// <param name="Monthly">月次特別を含める</param>
    /// <param name="Yearly">年次特別を含める</param>
    /// <param name="SpecialOnly">通常の明細を除いて、特別会計だけを集計する</param>
    public record SpecialFilter(bool Monthly, bool Yearly, bool SpecialOnly)
    {
        /// <summary>
        /// 指定の特別会計IDの明細を集計に含めるかどうかを返す。
        /// </summary>
        /// <param name="special">特別会計ID</param>
        /// <returns>true - 含める、 false - 含めない。</returns>
        public bool Includes(int special)
        {
            return special switch
            {
                SpecialTopic.Month => Monthly,
                SpecialTopic.Year => Yearly,
                _ => !SpecialOnly
            };
        }
    }

    /// <summary>
    /// 年間集計表を作成する。
    /// </summary>
    public static class AnnualSummary
    {
        /// <summary>
        /// 1年の月数
        /// </summary>
        public const int MONTHS = 12;

        /// <summary>
        /// 指定の月が属する年度を返す。
        /// <para>Ex. 年度開始月が4の場合、2027年1月は2026年度。</para>
        /// </summary>
        /// <param name="month">月度</param>
        /// <param name="yearBeginMonth">年度開始月(1～12)</param>
        /// <returns>年度</returns>
        public static int GetFiscalYear(DateTime month, int yearBeginMonth)
        {
            return month.Month >= yearBeginMonth ? month.Year : month.Year - 1;
        }

        /// <summary>
        /// 平均の対象にする月数を返す。当月以降はまだ途中なので含めない。
        /// <para>Ex. 年度開始月が4で当月が2026年12月の場合、2026年度は8(4月～11月)、2025年度は12、2027年度は0。</para>
        /// </summary>
        /// <param name="year">年度</param>
        /// <param name="yearBeginMonth">年度開始月(1～12)</param>
        /// <param name="thisMonth">当月(今日が属する月度)</param>
        /// <returns>年度の最初の月から前月までの月数(0～12)</returns>
        public static int GetAverageMonths(int year, int yearBeginMonth, DateTime thisMonth)
        {
            var months = (thisMonth.Year - year) * MONTHS + thisMonth.Month - yearBeginMonth;
            return Math.Clamp(months, 0, MONTHS);
        }

        /// <summary>
        /// 年間集計表を作成する。
        /// </summary>
        /// <param name="book">帳簿</param>
        /// <param name="year">年度</param>
        /// <param name="yearBeginMonth">年度開始月(1～12)</param>
        /// <param name="monthBeginDay">月初日(1～28)</param>
        /// <param name="filter">特別会計の明細を集計に含めるかどうかの条件</param>
        /// <param name="thisMonth">当月(今日が属する月度)。平均はこの前月までで計算する。</param>
        /// <returns>年間集計表の行</returns>
        public static List<AnnualSummaryRow> Create(Book book, int year, int yearBeginMonth, int monthBeginDay, SpecialFilter filter, DateTime thisMonth)
        {
            var dbo = new DBOperation();
            var visibleItems = dbo.ReadBookItemsDictionary().GetValueOrDefault(book.Id) ?? [];
            var summary = new SummaryRows(dbo.ReadCategoryItemTree(), visibleItems);
            var averageMonths = GetAverageMonths(year, yearBeginMonth, thisMonth);
            var rows = summary.Items.Select(x => new AnnualSummaryRow(x.Level, x.NameView, book.DecPlace, averageMonths)).ToList();
            var balanceRow = new AnnualSummaryRow(CategoryItemTreeLevel.Top, "残高", book.DecPlace, averageMonths, false);

            // 各月の開始日。最後の要素は翌年度の開始日。
            var firstMonth = new DateTime(year, yearBeginMonth, 1);
            var beginDates = Enumerable.Range(0, MONTHS + 1)
                .Select(x => firstMonth.AddMonths(x))
                .Select(x => DBOperation.GetMonthBeginDate(x.Year, x.Month, monthBeginDay))
                .ToList();
            var topics = dbo.ReadTopicList(book.Id, beginDates[0], beginDates[MONTHS]);

            var balance = 0L;
            var index = 0;
            for (var m = 0; m < MONTHS; m++)
            {
                // 明細は日付順なので、翌月の開始日より前のものを順に取り出す。先頭は前年度からの繰越。
                for (; index < topics.Count && topics[index].TopicDate < beginDates[m + 1]; index++)
                {
                    var topic = topics[index];
                    // 残高は実際の金額なので、集計から除外する明細も反映する。
                    balance = topic.Balance;
                    if (topic.Special == SpecialTopic.BroughtForward) continue;
                    if (!filter.Includes(topic.Special)) continue;
                    for (var i = 0; i < rows.Count; i++)
                    {
                        rows[i].Months[m] += summary.GetAmount(summary.Items[i], topic);
                    }
                }
                balanceRow.Months[m] = balance;
            }
            rows.Insert(0, balanceRow); // 一番上
            return rows;
        }

        /// <summary>
        /// 年間集計表をタブ区切りのテキストにする。1行目は見出し。
        /// <para>Excel等に数値として貼り付けられるように、金額は桁区切りなしにする。</para>
        /// </summary>
        /// <param name="rows">年間集計表の行</param>
        /// <param name="monthHeaders">各月の見出し</param>
        /// <returns>タブ区切りのテキスト</returns>
        public static string ToTabSeparatedText(IEnumerable<AnnualSummaryRow> rows, IEnumerable<string> monthHeaders)
        {
            var lines = rows
                .Select(x => (string[])[
                    x.NameView.Replace('\t', ' '), // 列がずれないようにする
                    .. x.Months.Select(m => Money.Format(m, x.DecPlace, false)),
                    x.Average is decimal average ? Money.Format(average, x.DecPlace, false) : "",
                    x.Total is long total ? Money.Format(total, x.DecPlace, false) : ""])
                .Prepend(["費目", .. monthHeaders, "平均", "合計"]);
            return string.Concat(lines.Select(x => string.Join('\t', x) + "\r\n"));
        }
    }
}
