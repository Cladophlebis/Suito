using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using static System.Environment;

namespace Cladophlebis.Utils
{
    /// <summary>
    /// 設定を読み書きするためのクラス。
    /// </summary>
    public class ConfigManager<T> where T : new()
    {
        /// <summary>
        /// 設定ファイルのフルパス
        /// </summary>
        public string ConfigFilePath { get; }

        /// <summary>
        /// 設定値
        /// </summary>
        public T Conf { get; private set; } = new();

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="configFilePath">設定ファイルのパス(%APPDATA%以下)</param>
        /// <param name="isRelative">true(デフォルト) - パスは%APPDATA%以下の相対パス、 false - 絶対パス。</param>
        public ConfigManager(string configFilePath, Boolean isRelative = true)
        {
            this.ConfigFilePath = isRelative ? GetAppDataPath(configFilePath) : configFilePath;
            this.Load();
        }

        /// <summary>
        /// 設定ファイルのフルパスを返す(設定ファイルは%APPDATA%以下に格納される)
        /// </summary>
        /// <param name="path">%APPDATA%以下の相対パス</param>
        /// <returns></returns>
        private string GetAppDataPath(string path)
        {
            var appdata = System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, SpecialFolderOption.Create);
            return Path.Combine(appdata, path);
        }

        /// <summary>
        /// 設定ファイルから設定を読み込む。
        /// 設定ファイルが読めない場合はデフォルトの値を設定する。
        /// 通常、コンストラクタから呼び出されているため明示的に呼び出す必要はない。
        /// 実行中に設定ファイルを再読み込みする場合、読み込んだ内容を各所に反映する必要があり、現実的ではない。
        /// </summary>
        /// <returns></returns>
        public void Load()
        {
            var path = ConfigFilePath;
            if (File.Exists(path))
            {
                try
                {
                    var text = File.ReadAllText(path, Encoding.UTF8);
                    var cnf = JsonSerializer.Deserialize<T>(text);
                    if (cnf != null) this.Conf = cnf;
                }
                catch (Exception)
                {
                    this.Conf = new T();
                }
            }
            else
            {
                this.Conf = new T();
            }
        }

        /// <summary>
        /// 設定ファイルに設定を保存する。
        /// <see cref="Conf"/>の値を保存する。
        /// </summary>
        public void Save()
        {
            var path = ConfigFilePath;
            try
            {
                if (!File.Exists(path))
                {
                    var dir = Path.GetDirectoryName(path);
                    if (dir != null && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                }
                var options = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true };
                var text = JsonSerializer.Serialize(this.Conf, options);
                File.WriteAllText(path, text);  // Encodingを指定しないとBOM無しUTF8になる
            }
            catch (Exception)
            {
                // 設定が保存できなくても無視
            }
        }
    }
}
