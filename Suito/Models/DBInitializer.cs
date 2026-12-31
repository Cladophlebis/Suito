using System.Data.SQLite;

namespace Suito.Models
{
    /// <summary>
    /// DBの初期作成。
    /// <para>テーブルが1つも存在しないDBに対して、テーブルと初期データを作成する。</para>
    /// </summary>
    static class DBInitializer
    {
        /// <summary>
        /// テーブル名と列の定義
        /// <para>SQLiteでは複合主キーの列にNULLを登録できてしまうので、主キーの列には全てnot nullを指定する。</para>
        /// </summary>
        private static readonly (string Name, string Columns)[] Tables =
        [
            ("book", @"
    book_id integer not null primary key,
    book_name text,
    sort_no integer,
    dec_place integer
"),
            ("category", @"
    category_id integer not null primary key,
    category_name text,
    inex integer,
    sort_no integer
"),
            ("item", @"
    item_id integer not null primary key,
    item_name text,
    category_id integer,
    sort_no integer
"),
            ("book_item_r", @"
    book_id integer not null,
    item_id integer not null,
    primary key (book_id, item_id)
"),
            ("topic", @"
    topic_id integer not null primary key,
    book_id integer,
    item_id integer,
    topic_date text,
    income integer,
    expense integer,
    special integer,
    note text
"),
            ("note_hist", @"
    item_id integer not null,
    hist_order integer not null,
    note text,
    primary key (item_id, hist_order)
"),
        ];

        /// <summary>
        /// 帳簿の初期データ
        /// </summary>
        private static readonly string[] Books = ["財布", "銀行口座", "カード"];

        /// <summary>
        /// 分類と費目の初期データ。並び順がそのまま表示順になる。
        /// </summary>
        private static readonly (TopicInEx InEx, string Category, string[] Items)[] Categories =
        [
            (TopicInEx.Income, "収入", ["給与", "賞与", "その他収入"]),
            (TopicInEx.Income, "特殊", ["初期残高", "移動(入金)"]),
            (TopicInEx.Expense, "食費", ["食料品", "外食"]),
            (TopicInEx.Expense, "生活費", ["日用品", "衣服", "医療費", "交通費"]),
            (TopicInEx.Expense, "住居費", ["家賃", "電気", "ガス", "水道", "通信費"]),
            (TopicInEx.Expense, "娯楽・交際費", ["趣味", "書籍", "交際費"]),
            (TopicInEx.Expense, "その他", ["税金", "保険", "手数料", "雑費", "使途不明"]),
            (TopicInEx.Expense, "特殊", ["初期負債", "移動(出金)"]),
        ];

        /// <summary>
        /// テーブルが1つも存在しない場合に、テーブルと初期データを作成する。
        /// 既にテーブルが存在するDBには何もしない。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        /// <returns>true - 作成した、 false - 既に存在するので何もしなかった。</returns>
        public static bool Initialize(SQLiteConnection conn)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "select count(*) from sqlite_master where type='table'";
                if (Convert.ToInt64(cmd.ExecuteScalar()) > 0) return false;
            }

            // 途中で失敗した場合に中途半端なDBを残さないよう、全体を1つのトランザクションにする。
            using (var trans = conn.BeginTransaction())
            {
                foreach (var (name, columns) in Tables)
                {
                    CreateTable(conn, name, columns);
                }
                InsertInitialData(conn);
                trans.Commit();
            }
            return true;
        }

        /// <summary>
        /// テーブルを作成する。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        /// <param name="name">テーブル名</param>
        /// <param name="columns">列の定義</param>
        private static void CreateTable(SQLiteConnection conn, string name, string columns)
        {
            Execute(conn, $"create table {name} ({columns})");
        }

        /// <summary>
        /// 初期データを登録する。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        private static void InsertInitialData(SQLiteConnection conn)
        {
            for (var i = 0; i < Books.Length; i++)
            {
                Execute(conn, "insert into book (book_id, book_name, sort_no, dec_place) values (@id, @name, @id, 0)",
                    ("id", i + 1), ("name", Books[i]));
            }

            var categoryId = 0;
            var itemId = 0;
            foreach (var (inex, category, items) in Categories)
            {
                categoryId++;
                Execute(conn, "insert into category (category_id, category_name, inex, sort_no) values (@id, @name, @inex, @id)",
                    ("id", categoryId), ("name", category), ("inex", (int)inex));
                foreach (var item in items)
                {
                    itemId++;
                    Execute(conn, "insert into item (item_id, item_name, category_id, sort_no) values (@id, @name, @catid, @id)",
                        ("id", itemId), ("name", item), ("catid", categoryId));
                }
            }

            // 初期状態では全ての帳簿で全ての費目を使用できるようにする。
            Execute(conn, "insert into book_item_r (book_id, item_id) select b.book_id, i.item_id from book b, item i");
        }

        /// <summary>
        /// 結果を返さないSQLを実行する。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        /// <param name="sql">SQL</param>
        /// <param name="parameters">パラメータ(名前と値)</param>
        private static void Execute(SQLiteConnection conn, string sql, params (string Name, object Value)[] parameters)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                foreach (var (name, value) in parameters)
                {
                    cmd.Parameters.AddWithValue(name, value);
                }
                cmd.ExecuteNonQuery();
            }
        }
    }
}
