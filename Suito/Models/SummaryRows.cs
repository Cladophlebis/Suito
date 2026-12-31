using ItemTreeNode = Cladophlebis.Utils.GenericTreeNode<Suito.Models.ItemTreeNodeContent>;

namespace Suito.Models
{
    /// <summary>
    /// 集計の行の作成と、明細の金額をどの行に加えるかの判定。月間集計と年間集計表で共通に使用する。
    /// </summary>
    public class SummaryRows
    {
        /// <summary>
        /// 費目に対する分類、収支のディクショナリ
        /// </summary>
        private readonly Dictionary<int, (int catId, int inexId)> belongings = new();

        /// <summary>
        /// 集計の行。金額は0で作成する。
        /// </summary>
        public List<SummaryItem> Items { get; } = new();

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="itemTree">分類と費目のツリー</param>
        /// <param name="visibleItems">表示する費目ID。費目を1つも表示しない分類は、分類の行も作成しない。</param>
        public SummaryRows(ItemTreeNode itemTree, HashSet<int> visibleItems)
        {
            Items.Add(new SummaryItem(CategoryItemTreeLevel.Top, 0, "差引損益", 0));
            foreach (var inex in itemTree.Children)
            {
                Items.Add(new SummaryItem(CategoryItemTreeLevel.InEx, inex.Id, inex.Name, 0));
                foreach (var cat in inex.Children)
                {
                    foreach (var item in cat.Children)
                    {
                        belongings[item.Id] = (cat.Id, inex.Id);
                    }
                    var visibles = cat.Children.Where(x => visibleItems.Contains(x.Id)).ToList();
                    if (visibles.Count == 0) continue;
                    Items.Add(new SummaryItem(CategoryItemTreeLevel.Category, cat.Id, cat.Name, 0));
                    foreach (var item in visibles)
                    {
                        Items.Add(new SummaryItem(CategoryItemTreeLevel.Item, item.Id, item.Name, 0));
                    }
                }
            }
        }

        /// <summary>
        /// 明細の金額のうち、指定の行に加える金額を返す。
        /// </summary>
        /// <param name="row">集計の行</param>
        /// <param name="topic">明細(前月からの繰越は対象外)</param>
        /// <returns>加える金額。この行の対象でない明細の場合は0。</returns>
        public long GetAmount(SummaryItem row, TopicItem topic)
        {
            var (catId, inexId) = belongings[topic.ItemId];
            var amount = topic.Income + topic.Expense; // 値は片方しか入っていないはず。差引損益以外は単純に積み上げる
            return row.Level switch
            {
                CategoryItemTreeLevel.Top => topic.Income - topic.Expense,    // 差引だけは±あり
                CategoryItemTreeLevel.InEx => row.Id == inexId ? amount : 0,
                CategoryItemTreeLevel.Category => row.Id == catId ? amount : 0,
                CategoryItemTreeLevel.Item => row.Id == topic.ItemId ? amount : 0,
                _ => 0
            };
        }
    }
}
