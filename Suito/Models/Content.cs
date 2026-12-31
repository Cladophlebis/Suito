namespace Suito.Models
{
    /// <summary>
    /// IdとName要素を持つ汎用クラス。
    /// </summary>
    public class Content
    {
        public int Id { get; }
        public string Name { get; }

        public Content(int id, string name)
        {
            this.Id = id;
            this.Name = name;
        }

        public override string ToString()
        {
            var info = $"id={Id}, name={Name}";
            return info;
        }
    }

}
