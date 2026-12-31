using System.Globalization;
using System.Text.RegularExpressions;

namespace Suito.Models
{
    /// <summary>
    /// 金額の変換。
    /// <para>金額は、帳簿の小数桁数に合わせた整数で記録、計算する。Ex. 小数桁数が2の場合、2.25は225。</para>
    /// <para>小数点のある形への変換は、画面の入力と表示、コピーのときだけ行う。</para>
    /// </summary>
    public static class Money
    {
        /// <summary>
        /// 小数桁数の最大値
        /// </summary>
        public const int MAX_DEC_PLACE = 4;

        /// <summary>
        /// 金額を文字列にする。
        /// </summary>
        /// <param name="amount">金額(整数)</param>
        /// <param name="decPlace">小数桁数</param>
        /// <param name="grouping">true - 3桁ごとにカンマで区切る、 false - 区切らない。</param>
        /// <returns>Ex. 小数桁数が2の場合、123456は"1,234.56"</returns>
        public static string Format(decimal amount, int decPlace, bool grouping = true)
        {
            return (amount / GetScale(decPlace)).ToString((grouping ? "N" : "F") + decPlace, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 入力された文字列を金額にする。
        /// </summary>
        /// <param name="text">入力された文字列</param>
        /// <param name="decPlace">小数桁数</param>
        /// <param name="amount">金額(整数)</param>
        /// <returns>true - 正常、 false - 数値でない、小数の桁が多い、または大きすぎる。</returns>
        public static bool TryParse(string? text, int decPlace, out long amount)
        {
            amount = 0;
            var style = NumberStyles.Integer;
            if (decPlace > 0) style |= NumberStyles.AllowDecimalPoint;
            if (!decimal.TryParse(text, style, CultureInfo.InvariantCulture, out var value)) return false;

            var scale = GetScale(decPlace);
            if (Math.Abs(value) > long.MaxValue / scale) return false;
            var scaled = value * scale;
            if (scaled != decimal.Truncate(scaled)) return false;
            amount = (long)scaled;
            return true;
        }

        /// <summary>
        /// 金額として入力できる文字列かどうかを返す。"12."のような入力の途中も認める。
        /// </summary>
        /// <param name="text">文字列</param>
        /// <param name="decPlace">小数桁数</param>
        /// <returns>true - 入力できる、 false - 入力できない。</returns>
        public static bool CanInput(string text, int decPlace)
        {
            if (decPlace <= 0) return long.TryParse(text, out _);
            return Regex.IsMatch(text, $@"^[-+]?([0-9]+(\.[0-9]{{0,{decPlace}}})?|\.[0-9]{{0,{decPlace}}})$");
        }

        /// <summary>
        /// 1に当たる整数を返す。Ex. 小数桁数が2の場合は100。
        /// </summary>
        private static decimal GetScale(int decPlace)
        {
            var scale = 1m;
            for (var i = 0; i < decPlace; i++) scale *= 10;
            return scale;
        }
    }
}
