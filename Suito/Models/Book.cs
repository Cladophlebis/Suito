namespace Suito.Models
{
    /// <summary>
    /// 帳簿
    /// </summary>
    public class Book : Content
    {
        /// <summary>
        /// 小数桁数。金額の小数点以下の桁数。Ex. 日本円は0、米ドルは2。
        /// </summary>
        public int DecPlace { get; }

        public Book(int id, string name, int decPlace) : base(id, name)
        {
            this.DecPlace = decPlace;
        }
    }
}
