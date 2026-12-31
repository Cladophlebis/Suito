namespace Suito.Models
{
    // 定数定義のクラス群

    /// <summary>
    /// 分類と費目のツリーの階層
    /// </summary>
    public enum CategoryItemTreeLevel
    {
        Top,
        InEx,       // 収入/支出
        Category,   // 分類
        Item        // 費目
    }

    /// <summary>
    /// 明細の特別会計項目のID
    /// </summary>
    public class SpecialTopic
    {
        public const int Normal = 0;    //　通常
        public const int Month = 1; // 月次特別
        public const int Year = 2; // 年次特別
        public const int BroughtForward = 3;    // 前月からの繰越
    }

    /// <summary>
    /// 明細編集モード
    /// </summary>
    public enum TopicEditMode
    {
        AddMode,    // 追加モード
        EditMode    // 編集モード
    }

    /// <summary>
    /// 収入/支出
    /// </summary>
    public enum TopicInEx
    {
        Income, // 収入
        Expense // 支出
    }

    /// <summary>
    /// 表示サイズ。値は設定ファイルに保存されるので変更しないこと。
    /// </summary>
    public enum DisplaySize
    {
        Small = 0,  // 小
        Medium = 1, // 中
        Large = 2   // 大
    }

}
