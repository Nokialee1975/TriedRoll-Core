using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TriedRoll_Core
{
    /// <summary>
    /// 各インデックスの解析データ（期待値、リスク、カテゴリ等）を保持する構造体
    /// </summary>
    public class SignalInfo
    {
        // インデックス名 (例: "Idx_11_1")
        public string Key { get; set; }

        public string BaseKey { get; set; }

        // カテゴリ (High / Low / Mid)
        public string Category { get; set; }

        // スクレイピングされた生の数値
        public decimal Value { get; set; }

        // 統計データから取得した期待値
        public decimal Edge { get; set; }

        // 統計データから取得したリスク値
        public decimal Risk { get; set; }

        public decimal Sharpe { get; set; }

        public int MaxL3 { get; set; }

        public int Div { get; set; }

        public int Cell { get; set; }

        public int Span { get; set; }

    }
}
