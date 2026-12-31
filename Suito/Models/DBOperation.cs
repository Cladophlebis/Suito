using System.Data;
using System.Data.SQLite;
using System.IO;
using System.Text;
using static System.Environment;
using ItemTreeNode = Cladophlebis.Utils.GenericTreeNode<Suito.Models.ItemTreeNodeContent>;
using SimpleTreeNode = Cladophlebis.Utils.GenericTreeNode<object>;

namespace Suito.Models
{
    /// <summary>
    /// DB操作関連
    /// </summary>
    class DBOperation
    {
        private const string DATABASE_FILE = @"Cladophlebis\Suito\suito.db";

        private const string DATETIME_FORMAT = "yyyy-MM-dd HH:mm:ss";

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public DBOperation()
        {

        }

        /// <summary>
        /// DBファイルのフルパスを返す(DBファイルは%APPDATA%以下に格納される)
        /// </summary>
        /// <param name="path">%APPDATA%以下の相対パス</param>
        /// <returns></returns>
        private string GetDbFilePath()
        {
            var appdata = System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, SpecialFolderOption.Create);
            return Path.Combine(appdata, DATABASE_FILE);
        }

        /// <summary>
        /// DBに接続する。
        /// </summary>
        public SQLiteConnection Open()
        {
            var connstr = new SQLiteConnectionStringBuilder { DataSource = GetDbFilePath() };
            var conn = new SQLiteConnection(connstr.ToString());
            conn.Open();
            return conn;
        }

        /// <summary>
        /// DBの使用準備をする。DBファイルが存在しない(または空の)場合は、テーブルと初期データを作成する。
        /// </summary>
        public void Initialize()
        {
            var dir = Path.GetDirectoryName(GetDbFilePath());
            if (dir != null) Directory.CreateDirectory(dir);  // 既に存在する場合は何も起きない
            using (var conn = this.Open())
            {
                DBInitializer.Initialize(conn);
            }
        }

        public void CheckConnection()
        {
            using (var conn = this.Open())
            {
                // do nothing;
            }
        }

        /// <summary>
        /// 分類と費目のツリーを取得する。
        /// </summary>
        /// <returns>分類と費目のツリー</returns>
        public ItemTreeNode ReadCategoryItemTree()
        {
            using (var conn = this.Open())
            {
                var topNode = new ItemTreeNode();
                var catIn = new ItemTreeNode(0, "収入");
                var catEx = new ItemTreeNode(1, "支出");
                topNode.AddChild(catIn);
                topNode.AddChild(catEx);
                using (var cmd = conn.CreateCommand())
                {
                    //　分類を検索
                    cmd.CommandText = "select category_id, category_name, inex from category order by sort_no";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var cid = int.Parse(reader["category_id"].ToString());
                            var cname = reader["category_name"].ToString();
                            var inex = int.Parse(reader["inex"].ToString());
                            var item = new ItemTreeNode(cid, cname);
                            switch (inex)
                            {
                                case 0: // 収入
                                    catIn.AddChild(item);
                                    break;
                                case 1: // 支出
                                    catEx.AddChild(item);
                                    break;
                                default: // その他は無視
                                    break;
                            }
                        }
                    }
                    //　費目を検索
                    cmd.CommandText = "select item_id, item_name, category_id from item order by sort_no";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var iid = int.Parse(reader["item_id"].ToString());
                            var iname = reader["item_name"].ToString();
                            var cid = int.Parse(reader["category_id"].ToString());
                            var item = new ItemTreeNode(iid, iname);
                            // まず収入側で分類を探す
                            var parent = catIn.Children.FirstOrDefault(x => x.Id == cid);
                            if (parent == null)
                            {
                                // なければ支出側で分類を探す
                                parent = catEx.Children.FirstOrDefault(x => x.Id == cid);
                            }
                            if (parent != null)
                            {
                                //　見つかった親の分類に費目を登録
                                parent.AddChild(item);
                            }
                        }
                    }

                }
                return topNode;
            }
        }

        /// <summary>
        /// 帳簿から費目に至る選択肢のツリーを作成する。
        /// <para>(トップ)-帳簿-収支-分類-費目 のツリーを返す。</para>
        /// </summary>
        /// <returns>帳簿から費目に至る選択肢のツリー</returns>
        public SimpleTreeNode ReadBookToItemTree()
        {
            var bookList = ReadBookList();
            var bookItemsDictionary = ReadBookItemsDictionary();
            var categoryItemTree = ReadCategoryItemTree();
            var topNode = new SimpleTreeNode();
            foreach (var book in bookList)
            {
                var bookNode = new SimpleTreeNode(book.Id, book.Name);
                topNode.AddChild(bookNode); // 帳簿自体は下位が無くても登録する
                if (!bookItemsDictionary.ContainsKey(bookNode.Id)) continue;    // 帳簿に関連付けられた費目が存在しない場合は以下をスキップ
                var relItems = bookItemsDictionary[bookNode.Id];
                foreach (var inex in categoryItemTree.Children)    // 収入/支出でループ
                {
                    var inexNode = new SimpleTreeNode(inex.Id, inex.Name);
                    bookNode.AddChild(inexNode);    // 収支も必ず登録する。
                    foreach (var cat in inex.Children) // 分類でループ
                    {
                        var catNode = new SimpleTreeNode(cat.Id, cat.Name);
                        foreach (var item in cat.Children) //　費目でループ
                        {
                            // この費目が帳簿に関連付けられていたらツリーに登録
                            if (relItems.Contains(item.Id))
                            {
                                var itemNode = new SimpleTreeNode(item.Id, item.Name);
                                catNode.AddChild(itemNode);
                            }
                        }
                        if (catNode.Children.Count > 0)
                        {
                            inexNode.AddChild(catNode);
                        }
                    }
                }
            }
            return topNode;
        }

        /// <summary>
        /// 分類を追加する。分類IDは新規発行する。
        /// </summary>
        /// <param name="inex">収支(0:収入、1:支出)</param>
        /// <param name="name">分類名</param>
        /// <param name="index">収支の中での位置(0～)</param>
        /// <returns>追加した分類の分類ID</returns>
        public int AddCategory(int inex, string name, int index)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    int categoryId;
                    using (var cmd = conn.CreateCommand())
                    {
                        // 現在の分類ID最大値+1を新しい分類IDとする。
                        cmd.CommandText = "select ifnull(max(category_id),0)+1 from category";
                        categoryId = Convert.ToInt32(cmd.ExecuteScalar());

                        // 表示順はこの後で振り直す。
                        cmd.CommandText = "insert into category (category_id, category_name, inex, sort_no) values (@id, @name, @inex, 0)";
                        cmd.Parameters.Add("id", DbType.Int64).Value = categoryId;
                        cmd.Parameters.Add("name", DbType.String).Value = name;
                        cmd.Parameters.Add("inex", DbType.Int64).Value = inex;
                        cmd.ExecuteNonQuery();
                    }
                    PlaceCategory(conn, categoryId, index);
                    trans.Commit();
                    return categoryId;
                }
            }
        }

        /// <summary>
        /// 費目を追加する。費目IDは新規発行する。
        /// </summary>
        /// <param name="categoryId">所属する分類の分類ID</param>
        /// <param name="name">費目名</param>
        /// <param name="index">分類の中での位置(0～)</param>
        /// <returns>追加した費目の費目ID</returns>
        public int AddItem(int categoryId, string name, int index)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    int itemId;
                    using (var cmd = conn.CreateCommand())
                    {
                        // 現在の費目ID最大値+1を新しい費目IDとする。
                        cmd.CommandText = "select ifnull(max(item_id),0)+1 from item";
                        itemId = Convert.ToInt32(cmd.ExecuteScalar());

                        cmd.Parameters.Add("id", DbType.Int64).Value = itemId;
                        // IDは再利用されることがあるので、以前の費目の関連データが残っていたら削除する。
                        cmd.CommandText = "delete from book_item_r where item_id=@id";
                        cmd.ExecuteNonQuery();
                        cmd.CommandText = "delete from note_hist where item_id=@id";
                        cmd.ExecuteNonQuery();

                        // 所属する分類と表示順はこの後で設定する。
                        cmd.CommandText = "insert into item (item_id, item_name, category_id, sort_no) values (@id, @name, 0, 0)";
                        cmd.Parameters.Add("name", DbType.String).Value = name;
                        cmd.ExecuteNonQuery();
                    }
                    PlaceItem(conn, itemId, categoryId, index);
                    trans.Commit();
                    return itemId;
                }
            }
        }

        /// <summary>
        /// 分類の名称を変更する。
        /// </summary>
        /// <param name="categoryId">分類ID</param>
        /// <param name="name">分類名</param>
        public void RenameCategory(int categoryId, string name)
        {
            Rename("update category set category_name=@name where category_id=@id", categoryId, name);
        }

        /// <summary>
        /// 費目の名称を変更する。
        /// </summary>
        /// <param name="itemId">費目ID</param>
        /// <param name="name">費目名</param>
        public void RenameItem(int itemId, string name)
        {
            Rename("update item set item_name=@name where item_id=@id", itemId, name);
        }

        /// <summary>
        /// 分類の表示順を変更する。
        /// </summary>
        /// <param name="categoryId">分類ID</param>
        /// <param name="index">収支の中での位置(0～)</param>
        public void MoveCategory(int categoryId, int index)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    PlaceCategory(conn, categoryId, index);
                    trans.Commit();
                }
            }
        }

        /// <summary>
        /// 費目の所属する分類と表示順を変更する。
        /// </summary>
        /// <param name="itemId">費目ID</param>
        /// <param name="categoryId">所属する分類の分類ID</param>
        /// <param name="index">分類の中での位置(0～)</param>
        public void MoveItem(int itemId, int categoryId, int index)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    PlaceItem(conn, itemId, categoryId, index);
                    trans.Commit();
                }
            }
        }

        /// <summary>
        /// 分類を収支の中の指定位置に置く。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        /// <param name="categoryId">分類ID</param>
        /// <param name="index">収支の中での位置(0～)</param>
        private void PlaceCategory(SQLiteConnection conn, int categoryId, int index)
        {
            WriteSiblingOrder(conn, categoryId, index,
                "select category_id from category where inex=(select inex from category where category_id=@id) and category_id<>@id order by sort_no",
                "update category set sort_no=@sno where category_id=@id");
            RenumberCategoryItem(conn);
        }

        /// <summary>
        /// 費目を分類の中の指定位置に置く。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        /// <param name="itemId">費目ID</param>
        /// <param name="categoryId">所属する分類の分類ID</param>
        /// <param name="index">分類の中での位置(0～)</param>
        private void PlaceItem(SQLiteConnection conn, int itemId, int categoryId, int index)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "update item set category_id=@catid where item_id=@id";
                cmd.Parameters.Add("id", DbType.Int64).Value = itemId;
                cmd.Parameters.Add("catid", DbType.Int64).Value = categoryId;
                cmd.ExecuteNonQuery();
            }
            WriteSiblingOrder(conn, itemId, index,
                "select item_id from item where category_id=(select category_id from item where item_id=@id) and item_id<>@id order by sort_no",
                "update item set sort_no=@sno where item_id=@id");
            RenumberCategoryItem(conn);
        }

        /// <summary>
        /// 同じ親を持つ分類/費目の中での順番を登録する。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        /// <param name="id">位置を変更する分類/費目のID</param>
        /// <param name="index">位置(0～)</param>
        /// <param name="selectSql">自分以外のIDを順番に取得するSQL</param>
        /// <param name="updateSql">順番を登録するSQL</param>
        private void WriteSiblingOrder(SQLiteConnection conn, int id, int index, string selectSql, string updateSql)
        {
            using (var cmd = conn.CreateCommand())
            {
                var ids = new List<int>();
                cmd.CommandText = selectSql;
                cmd.Parameters.Add("id", DbType.Int64).Value = id;
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read()) ids.Add(reader.GetInt32(0));
                }
                ids.Insert(index, id);

                cmd.CommandText = updateSql;
                cmd.Parameters.Add("sno", DbType.Int64);
                for (var i = 0; i < ids.Count; i++)
                {
                    cmd.Parameters["id"].Value = ids[i];
                    cmd.Parameters["sno"].Value = i + 1;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 分類と費目の表示順を、それぞれツリーの上から順に1からの連番に振り直す。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        private void RenumberCategoryItem(SQLiteConnection conn)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "update category set sort_no=o.sno from " +
                    "(select category_id, row_number() over (order by inex, sort_no) sno from category) o " +
                    "where category.category_id=o.category_id";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "update item set sort_no=o.sno from " +
                    "(select i.item_id, row_number() over (order by c.sort_no, i.sort_no) sno from item i, category c where i.category_id=c.category_id) o " +
                    "where item.item_id=o.item_id";
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 明細が登録されている費目を得る。
        /// </summary>
        /// <returns>費目IDの集合</returns>
        public HashSet<int> ReadUsedItemIds()
        {
            using (var conn = this.Open())
            {
                var itemIds = new HashSet<int>();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "select distinct item_id from topic where item_id is not null";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read()) itemIds.Add(reader.GetInt32(0));
                    }
                }
                return itemIds;
            }
        }

        /// <summary>
        /// 分類を下位の費目とともに削除する。費目の関連データ(帳簿-費目関係、備考ヒストリ)も削除する。
        /// 明細が登録されている費目が無いことは、あらかじめ確認しておくこと。
        /// </summary>
        /// <param name="categoryId">分類ID</param>
        public void DeleteCategory(int categoryId)
        {
            DeleteInOrder(categoryId,
                "delete from book_item_r where item_id in (select item_id from item where category_id=@id)",
                "delete from note_hist where item_id in (select item_id from item where category_id=@id)",
                "delete from item where category_id=@id",
                "delete from category where category_id=@id");
        }

        /// <summary>
        /// 費目を削除する。費目の関連データ(帳簿-費目関係、備考ヒストリ)も削除する。
        /// 明細が登録されていないことは、あらかじめ確認しておくこと。
        /// </summary>
        /// <param name="itemId">費目ID</param>
        public void DeleteItem(int itemId)
        {
            DeleteInOrder(itemId,
                "delete from book_item_r where item_id=@id",
                "delete from note_hist where item_id=@id",
                "delete from item where item_id=@id");
        }

        /// <summary>
        /// 名称を変更する。
        /// </summary>
        /// <param name="sql">変更するSQL(パラメータは@idと@name)</param>
        /// <param name="id">変更対象のID</param>
        /// <param name="name">名称</param>
        private void Rename(string sql, int id, string name)
        {
            using (var conn = this.Open())
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    cmd.Parameters.Add("id", DbType.Int64).Value = id;
                    cmd.Parameters.Add("name", DbType.String).Value = name;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 複数の削除を1つのトランザクションで順に実行する。
        /// </summary>
        /// <param name="id">削除対象のID</param>
        /// <param name="sqls">削除するSQL(パラメータは@id)</param>
        private void DeleteInOrder(int id, params string[] sqls)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Parameters.Add("id", DbType.Int64).Value = id;
                        foreach (var sql in sqls)
                        {
                            cmd.CommandText = sql;
                            cmd.ExecuteNonQuery();
                        }
                    }
                    trans.Commit();
                }
            }
        }

        /// <summary>
        /// 指定の費目が所属する分類、収支を得る。
        /// </summary>
        /// <param name="itemId">費目ID</param>
        /// <returns>&lt;分類ID,収支ID&gt; 指定の費目が存在しない場合は(0,0)</returns>
        public (int catId, int inex) ReadItemCategory(int itemId)
        {
            using (var conn = this.Open())
            {
                using (var cmd = conn.CreateCommand())
                {
                    //　帳簿を検索
                    cmd.CommandText = "select i.item_id, c.category_id, c.inex from item i, category c "+
                        "where i.item_id=@id and i.category_id = c.category_id";
                    cmd.Parameters.Clear();
                    cmd.Parameters.Add("id", System.Data.DbType.Int64).Value = itemId;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var cid = reader.GetInt32("category_id");
                            var inex = reader.GetInt32("inex");
                            var info = (cid, inex);
                            return info;
                        }
                    }
                }
                return (0, 0);
            }
        }

        /// <summary>
        /// 帳簿のリストを得る。
        /// </summary>
        /// <returns>&lt;帳簿ID,帳簿名&gt;のリスト</returns>
        public List<Book> ReadBookList()
        {
            using (var conn = this.Open())
            {
                var list = new List<Book>();
                using (var cmd = conn.CreateCommand())
                {
                    //　帳簿を検索
                    cmd.CommandText = "select book_id, book_name, dec_place from book order by sort_no";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var bid = int.Parse(reader["book_id"].ToString());
                            var bname = reader["book_name"].ToString();
                            // 小数桁数を登録していない頃のDBではNULLなので、0とする。
                            var decPlace = (reader["dec_place"] is DBNull) ? 0 : Convert.ToInt32(reader["dec_place"]);
                            var item = new Book(bid, bname, Math.Clamp(decPlace, 0, Money.MAX_DEC_PLACE));
                            list.Add(item);
                        }
                    }
                }
                return list;
            }
        }

        /// <summary>
        /// 帳簿-費目関係のディクショナリを得る。
        /// </summary>
        /// <returns>Dictionary&lt;帳簿ID,HashSet&lt;費目ID&gt;&gt;</returns>
        public Dictionary<int, HashSet<int>> ReadBookItemsDictionary()
        {
            using (var conn = this.Open())
            {
                var dic = new Dictionary<int, HashSet<int>>();
                using (var cmd = conn.CreateCommand())
                {
                    //　帳簿を検索
                    // 削除済みの帳簿や費目の関連付けが残っていても読み込まない。
                    cmd.CommandText = "select book_id, item_id from book_item_r " +
                        "where book_id in (select book_id from book) and item_id in (select item_id from item) " +
                        "order by book_id, item_id";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var bid = int.Parse(reader["book_id"].ToString());
                            var iid = int.Parse(reader["item_id"].ToString());
                            if (dic.ContainsKey(bid))
                            {
                                // 既に存在する場合はsetに追加
                                var iidset = dic[bid];
                                iidset.Add(iid);
                            }
                            else
                            {
                                // 存在しない場合は新しくsetを追加
                                var iidset = new HashSet<int>();
                                iidset.Add(iid);
                                dic.Add(bid, iidset);
                            }
                        }
                    }
                }
                return dic;
            }
        }

        /// <summary>
        /// 分類のリストを得る。
        /// </summary>
        /// <returns>&lt;分類ID,分類名,収支&gt;のリスト。</returns>
        public List<Tuple<int, string, int>> ReadCategoryList()
        {
            using (var conn = this.Open())
            {
                var list = new List<Tuple<int, string, int>>();
                using (var cmd = conn.CreateCommand())
                {
                    //　帳簿を検索
                    cmd.CommandText = "select category_id, category_name, inex from category order by inex, sort_no";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var cid = int.Parse(reader["category_id"].ToString());
                            var cname = reader["category_name"].ToString();
                            var inex = int.Parse(reader["inex"].ToString());
                            var item = new Tuple<int, string, int>(cid, cname, inex);
                            list.Add(item);
                        }
                    }
                }
                return list;
            }
        }

        /// <summary>
        /// 費目のリストを得る。
        /// </summary>
        /// <returns>&lt;費目ID,費目名,分類ID&gt;のリスト。</returns>
        public List<Tuple<int, string, int>> ReadItemList()
        {
            using (var conn = this.Open())
            {
                var list = new List<Tuple<int, string, int>>();
                using (var cmd = conn.CreateCommand())
                {
                    //　帳簿を検索
                    cmd.CommandText = "select item_id, item_name, category_id from item order by sort_no";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var iid = int.Parse(reader["item_id"].ToString());
                            var iname = reader["item_name"].ToString();
                            var cid = int.Parse(reader["category_id"].ToString());
                            var item = new Tuple<int, string, int>(iid, iname, cid);
                            list.Add(item);
                        }
                    }
                }
                return list;
            }
        }

        /// <summary>
        /// 帳簿を追加する。帳簿IDは新規発行する。
        /// </summary>
        /// <param name="name">帳簿名</param>
        /// <param name="decPlace">小数桁数</param>
        /// <param name="index">追加する位置(0～)</param>
        /// <returns>追加した帳簿の帳簿ID</returns>
        public int AddBook(string name, int decPlace, int index)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    int bookId;
                    var bookIds = new List<int>();
                    using (var cmd = conn.CreateCommand())
                    {
                        // 現在の帳簿ID最大値+1を新しい帳簿IDとする。
                        cmd.CommandText = "select ifnull(max(book_id),0)+1 from book";
                        bookId = Convert.ToInt32(cmd.ExecuteScalar());

                        cmd.CommandText = "select book_id from book order by sort_no";
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read()) bookIds.Add(reader.GetInt32(0));
                        }

                        cmd.Parameters.Add("id", DbType.Int64).Value = bookId;
                        // IDは再利用されることがあるので、以前の帳簿の関連付けが残っていたら削除する。(念のため。帳簿削除の時に削除しているはず)
                        cmd.CommandText = "delete from book_item_r where book_id=@id";
                        cmd.ExecuteNonQuery();

                        // 表示順はこの後で振り直す。
                        cmd.CommandText = "insert into book (book_id, book_name, sort_no, dec_place) values (@id, @name, 0, @dec)";
                        cmd.Parameters.Add("name", DbType.String).Value = name;
                        cmd.Parameters.Add("dec", DbType.Int64).Value = decPlace;
                        cmd.ExecuteNonQuery();
                    }
                    bookIds.Insert(index, bookId);
                    WriteBookOrder(conn, bookIds);
                    trans.Commit();
                    return bookId;
                }
            }
        }

        /// <summary>
        /// 帳簿の名称と小数桁数を変更する。登録済みの明細の値は変更しない。
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        /// <param name="name">帳簿名</param>
        /// <param name="decPlace">小数桁数</param>
        public void UpdateBook(int bookId, string name, int decPlace)
        {
            using (var conn = this.Open())
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "update book set book_name=@name, dec_place=@dec where book_id=@id";
                    cmd.Parameters.Add("id", DbType.Int64).Value = bookId;
                    cmd.Parameters.Add("name", DbType.String).Value = name;
                    cmd.Parameters.Add("dec", DbType.Int64).Value = decPlace;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 帳簿の表示順を変更する。
        /// </summary>
        /// <param name="bookIds">全ての帳簿の帳簿ID(表示順)</param>
        public void WriteBookOrder(List<int> bookIds)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    WriteBookOrder(conn, bookIds);
                    trans.Commit();
                }
            }
        }

        /// <summary>
        /// 帳簿の表示順を1からの連番で登録する。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        /// <param name="bookIds">全ての帳簿の帳簿ID(表示順)</param>
        private void WriteBookOrder(SQLiteConnection conn, List<int> bookIds)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "update book set sort_no=@sno where book_id=@id";
                cmd.Parameters.Add("id", DbType.Int64);
                cmd.Parameters.Add("sno", DbType.Int64);
                for (var i = 0; i < bookIds.Count; i++)
                {
                    cmd.Parameters["id"].Value = bookIds[i];
                    cmd.Parameters["sno"].Value = i + 1;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 帳簿に属する明細の件数を得る。
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        /// <returns>明細の件数</returns>
        public int CountTopicsOfBook(int bookId)
        {
            using (var conn = this.Open())
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "select count(*) from topic where book_id=@id";
                    cmd.Parameters.Add("id", DbType.Int64).Value = bookId;
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        /// <summary>
        /// 帳簿を削除する。帳簿に属する明細と帳簿-費目関係も削除する。
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        public void DeleteBook(int bookId)
        {
            DeleteInOrder(bookId,
                "delete from topic where book_id=@id",
                "delete from book_item_r where book_id=@id",
                "delete from book where book_id=@id");
        }

        /// <summary>
        /// 帳簿に関連付けられた費目を得る。
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        /// <returns>費目IDの集合</returns>
        public HashSet<int> ReadItemIdsOfBook(int bookId)
        {
            using (var conn = this.Open())
            {
                var itemIds = new HashSet<int>();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "select item_id from book_item_r where book_id=@id";
                    cmd.Parameters.Add("id", DbType.Int64).Value = bookId;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read()) itemIds.Add(reader.GetInt32(0));
                    }
                }
                return itemIds;
            }
        }

        /// <summary>
        /// 帳簿と費目の関連付けを1件変更する。
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        /// <param name="itemId">費目ID</param>
        /// <param name="isRelated">true - 関連付ける、 false - 関連付けを解除する。</param>
        public void WriteBookItemRel(int bookId, int itemId, bool isRelated)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        // 重複しないよう、関連付ける場合もいったん削除する。
                        cmd.CommandText = "delete from book_item_r where book_id=@bid and item_id=@iid";
                        cmd.Parameters.Add("bid", DbType.Int64).Value = bookId;
                        cmd.Parameters.Add("iid", DbType.Int64).Value = itemId;
                        cmd.ExecuteNonQuery();
                        if (isRelated)
                        {
                            cmd.CommandText = "insert into book_item_r (book_id, item_id) values (@bid, @iid)";
                            cmd.ExecuteNonQuery();
                        }
                    }
                    trans.Commit();
                }
            }
        }

        /// <summary>
        /// 明細を1件新規登録する。明細IDは新規発行する。
        /// </summary>
        /// <param name="topic">明細</param>
        public void RegisterNewTopic(TopicItem topic)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    // 新しい明細IDを発行する。
                    using (var cmd = conn.CreateCommand())
                    {
                        // 現在の明細ID最大値+1を新しい明細IDとする。明細が1件もない場合は1とする。
                        cmd.CommandText = "select ifnull(max(topic_id),0) from topic";
                        using (var reader = cmd.ExecuteReader())
                        {
                            var topic_id = 0;
                            if (reader.Read()) topic_id = reader.GetInt32(0);
                            topic.TopicId = topic_id + 1;
                        }
                    }
                    Register1Topic(conn, topic);
                    trans.Commit();
                }
            }
        }

        /// <summary>
        /// 既存の明細を再登録する。ここではupdateではなくdelete/insertしている。
        /// </summary>
        /// <param name="topic">明細</param>
        public void RegisterExistTopic(TopicItem topic)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    DeleteTopic(conn, topic.TopicId);
                    Register1Topic(conn, topic);
                    trans.Commit();
                }
            }
        }

        /// <summary>
        /// 明細を1件削除する。
        /// </summary>
        /// <param name="topicId">明細ID</param>
        /// <returns>削除した件数</returns>
        public int DeleteTopic(int topicId)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    var r = DeleteTopic(conn, topicId);
                    trans.Commit();
                    return r;
                }
            }
        }

        /// <summary>
        /// 明細を1件削除する。
        /// </summary>
        /// <param name="conn">DBコネクション</param>
        /// <param name="topicId">明細ID</param>
        /// <returns>削除した件数</returns>
        private int DeleteTopic(SQLiteConnection conn, int topicId)
        {
            // 既存の明細を削除する。
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "delete from topic where topic_id=?";
                cmd.Parameters.Clear();
                cmd.Parameters.Add(new SQLiteParameter(DbType.Int32) { Value = topicId });
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 明細を1件登録する。ここでは単純にレコード内容をinsertするだけなので、新規登録する場合はあらかじめ未発行の明細IDを取得しておくこと。
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="topic"></param>
        private void Register1Topic(SQLiteConnection conn, TopicItem topic)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "insert into topic (topic_id, book_id, item_id, topic_date, income, expense, special, note) "+
                    "values (@topic_id, @book_id, @item_id, @topic_date, @income, @expense, @special, @note)";
                cmd.Parameters.Clear();
                cmd.Parameters.Add("topic_id", DbType.Int32);
                cmd.Parameters.Add("book_id", DbType.Int32);
                cmd.Parameters.Add("item_id", DbType.Int32);
                cmd.Parameters.Add("topic_date", DbType.DateTime);
                cmd.Parameters.Add("income", DbType.Int64);
                cmd.Parameters.Add("expense", DbType.Int64);
                cmd.Parameters.Add("special", DbType.Int32);
                cmd.Parameters.Add("note", DbType.String);
                cmd.Parameters["topic_id"].Value = topic.TopicId;
                cmd.Parameters["book_id"].Value = topic.BookId;
                cmd.Parameters["item_id"].Value = topic.ItemId;
                cmd.Parameters["topic_date"].Value = topic.TopicDate;
                cmd.Parameters["income"].Value = topic.Income;
                cmd.Parameters["expense"].Value = topic.Expense;
                cmd.Parameters["special"].Value = topic.Special;
                cmd.Parameters["note"].Value = topic.Note;
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 指定月度の明細のリストを得る。
        /// <para>月初日が1-14日の場合は指定月から始める(月初日が2日で2001年4月を指定→期間は2001年4月2日～5月1日)。</para>
        /// <para>月初日が15-28日の場合は指定月の前月から始める(月初日が25日で2001年4月を指定→期間は2001年3月25日～4月25日)。</para>
        /// <para>月初日を29-31日にすることは想定しない。</para>
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        /// <param name="year">年</param>
        /// <param name="month">月</param>
        /// <param name="day">月初日の設定(1-28)</param>
        /// <returns>明細のリスト。</returns>
        public List<TopicItem> ReadTopicList(int bookId, int year, int month, int day)
        {
            var beginDate = GetMonthBeginDate(year, month, day);
            return ReadTopicList(bookId, beginDate, beginDate.AddMonths(1));
        }

        /// <summary>
        /// 月度の開始日を返す。月初日が15日以降の場合は指定月の前月から始まる。
        /// </summary>
        /// <param name="year">年</param>
        /// <param name="month">月</param>
        /// <param name="day">月初日の設定(1-28)</param>
        /// <returns>月度の開始日</returns>
        public static DateTime GetMonthBeginDate(int year, int month, int day)
        {
            var beginDate = new DateTime(year, month, day);
            return (day >= 15) ? beginDate.AddMonths(-1) : beginDate;
        }

        /// <summary>
        /// 指定の日付が属する月度を返す。
        /// <para>Ex. 月初日が25日の場合、2026年12月29日は2027年1月度。月初日が10日の場合、2026年12月5日は2026年11月度。</para>
        /// </summary>
        /// <param name="date">日付</param>
        /// <param name="day">月初日の設定(1-28)</param>
        /// <returns>月度(その月の1日)</returns>
        public static DateTime GetTargetMonth(DateTime date, int day)
        {
            var month = new DateTime(date.Year, date.Month, 1);
            if (day >= 15)
            {
                // 前月から始まるので、月初日以降は翌月度
                return (date.Day >= day) ? month.AddMonths(1) : month;
            }
            // 当月から始まるので、月初日より前は前月度
            return (date.Day >= day) ? month : month.AddMonths(-1);
        }

        /// <summary>
        /// 指定の期間の明細をDBから検索する。先頭には開始日より前の明細を合計した繰越残高が入る。
        /// </summary>
        /// <param name="bookId">帳簿ID</param>
        /// <param name="beginDate">開始日</param>
        /// <param name="endDate">終了日の翌日</param>
        /// <returns>明細のリスト。</returns>
        public List<TopicItem> ReadTopicList(int bookId, DateTime beginDate, DateTime endDate)
        {
            var beginDateStr = beginDate.ToString(DATETIME_FORMAT);
            var endDateStr = endDate.ToString(DATETIME_FORMAT);

            using (var conn = this.Open())
            {
                var list = new List<TopicItem>();
                using (var cmd = conn.CreateCommand())
                {
                    var bookCond = (bookId > 0) ? " t.book_id=@book_id and " : "";
                    // 前月からの繰越を検索
                    cmd.CommandText = "select ifnull(sum(income),0), ifnull(sum(expense),0) from topic t where " + bookCond + " topic_date < @begin_date";
                    cmd.Parameters.Clear();
                    if (bookId > 0)
                    {
                        cmd.Parameters.Add("book_id", DbType.Int32).Value = bookId;
                    }
                    cmd.Parameters.Add("begin_date", DbType.String).Value = beginDateStr;

                    var balance = 0L;
                    using (var reader = cmd.ExecuteReader())
                    {
                        // 必ず1行取得できるはず
                        while (reader.Read())
                        {
                            var income = reader.GetInt64(0);
                            var expense = reader.GetInt64(1);
                            balance = income - expense;
                            var dummy = 0;
                            var item = new TopicItem(dummy, dummy, dummy, "繰越残高", beginDate, 0, 0, balance, SpecialTopic.BroughtForward, "");
                            list.Add(item);
                        }
                    }

                    //　対象月の明細を検索
                    cmd.CommandText = "select t.topic_id, t.book_id, t.item_id, t.topic_date, t.income, t.expense, t.special, t.note, i.item_name " +
                        "from topic t, item i " +
                        "where " + bookCond + " t.topic_date >= @begin_date and t.topic_date < @end_date and t.item_id=i.item_id " +
                        "order by t.topic_date, i.sort_no, t.topic_id";
                    cmd.Parameters.Clear();
                    if (bookId > 0)
                    {
                        cmd.Parameters.Add("book_id", DbType.Int32).Value = bookId;
                    }
                    cmd.Parameters.Add("begin_date", DbType.String).Value = beginDateStr;
                    cmd.Parameters.Add("end_date", DbType.String).Value = endDateStr;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var col = 0;
                            var topic_id = reader.GetInt32(col++);
                            var book_id = reader.GetInt32(col++);
                            var item_id = reader.GetInt32(col++);
                            var topic_date = reader.GetDateTime(col++);
                            var income = reader.GetInt64(col++);
                            var expense = reader.GetInt64(col++);
                            balance += income - expense;
                            var special = reader.GetInt32(col++);
                            string note = (!reader.IsDBNull(col)) ? reader.GetString(col) : ""; col++;
                            var item_name = reader.GetString(col++);
                            var topic = new TopicItem(topic_id, book_id, item_id, item_name, topic_date, income, expense, balance, special, note);
                            list.Add(topic);
                        }
                    }
                }
                return list;
            }
        }

        /// <summary>
        /// 備考ヒストリをDBから検索して費目別のディクショナリを作成する。
        /// </summary>
        /// <returns>費目別の備考ヒストリ&lt;費目ID,List&lt;備考>></returns>
        public Dictionary<int, List<string>> ReadNoteHist()
        {
            using (var conn = this.Open())
            {
                var dic = new Dictionary<int, List<string>>();
                using (var cmd = conn.CreateCommand())
                {
                    //　備考ヒストリを検索
                    cmd.CommandText = "select item_id, note from note_hist order by item_id, hist_order";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var item_id = reader.GetInt32(0);
                            var note = reader.GetString(1);
                            if (dic.ContainsKey(item_id))
                            {
                                // 既に存在する場合はlistに追加
                                var notelist = dic[item_id];
                                notelist.Add(note);
                            }
                            else
                            {
                                // 存在しない場合は新しくlistを追加
                                var notelist = new List<string>();
                                notelist.Add(note);
                                dic.Add(item_id, notelist);
                            }
                        }
                    }
                }
                return dic;
            }
        }

        /// <summary>
        /// 指定の費目の備考ヒストリをDBから検索してリストを作成する。
        /// </summary>
        /// <returns>備考ヒストリ(List&lt;備考>)</returns>
        public List<string> ReadNoteHistOfItem(int itemId)
        {
            using (var conn = this.Open())
            {
                var notes = new List<string>();
                using (var cmd = conn.CreateCommand())
                {
                    //　備考ヒストリを検索
                    cmd.CommandText = "select note from note_hist where item_id=@item_id order by hist_order";
                    cmd.Parameters.Clear();
                    cmd.Parameters.Add("item_id", DbType.Int32).Value = itemId;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var note = reader[0].ToString();
                            if (!string.IsNullOrEmpty(note))
                            {
                                notes.Add(note);
                            }
                        }
                    }
                }
                return notes;
            }
        }

        /// <summary>
        /// 指定の費目の備考ヒストリをDBに登録する。
        /// </summary>
        /// <returns>備考ヒストリ(List&lt;備考>)</returns>
        public void WriteNoteHistOfItem(int itemId, List<string> notes)
        {
            using (var conn = this.Open())
            {
                using (var trans = conn.BeginTransaction())
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        // 既存の備考ヒストリを削除
                        cmd.CommandText = "delete from note_hist where item_id=@item_id";
                        cmd.Parameters.Clear();
                        cmd.Parameters.Add("item_id", DbType.Int32).Value = itemId;
                        cmd.ExecuteNonQuery();
                        //　新しい備考ヒストリを登録
                        cmd.CommandText = "insert into note_hist (item_id, hist_order, note) " +
                            "values (@item_id, @hist_order, @note)";
                        cmd.Parameters.Clear();
                        cmd.Parameters.Add("item_id", DbType.Int32);
                        cmd.Parameters.Add("hist_order", DbType.Int32);
                        cmd.Parameters.Add("note", DbType.String);
                        int ord = 1;
                        foreach (var note in notes)
                        {
                            cmd.Parameters["item_id"].Value = itemId;
                            cmd.Parameters["hist_order"].Value = ord++;
                            cmd.Parameters["note"].Value = note;
                            cmd.ExecuteNonQuery();
                        }
                    }
                    trans.Commit();
                }
            }
        }
    }
}
