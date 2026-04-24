using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static TriedRoll_Core.Form1;

namespace TriedRoll_Core
{
    public class AppData
    {

        // 現在選択されているサイト名（Form1のコンボボックス変更時にここを更新する）
        public string CurrentSiteName { get; set; } = "";

        // サイト名から自動的にファイル名を計算するプロパティ
        public string SelectedLogFileName
        {
            get
            {
                if (string.IsNullOrEmpty(CurrentSiteName)) return "default_log.csv";

                // 先頭3文字を取得
                string prefix = CurrentSiteName.Length >= 3
                    ? CurrentSiteName.Substring(0, 3).ToLower()
                    : CurrentSiteName.ToLower();

                return $"{prefix}_log.csv";
            }
        }

        // --- 1. 稼働ステータス ---
        public bool IsRunning { get; set; } = false;
        public bool IsContinue { get; set; } = false;

        public bool isWin { get; set; }

        // --- 2. 資金管理 ---
        public decimal StartBalance { get; set; } = 0m;

        public decimal Balance { get; set; } = 0m;
        public decimal CurrentProfit { get; set; } = 0m;
        public decimal MinBetAmount { get; set; } = 0.0001m; // ← ここに追加しました！
        public bool IsWin { get; set; } = false;

        // --- 3. 計算・分析データ ---
        public decimal LastTotalVp { get; set; } = 0;
        public decimal CurrentMomentum { get; set; } = 0;

        public decimal CurrentDrawdown { get; set; } = 0m;
        public string ActiveBestKey { get; set; } = null;
        public Dictionary<string, double> LastParams { get; set; } = new Dictionary<string, double>();

        // --- 4. 履歴データ (Queueをカプセル化) ---
        public Queue<string> MaxEHistory { get; } = new Queue<string>();

        // --- 5. 統計マスタデータ (Dictionary) ---
        public Dictionary<string, double> EdgeLookup { get; set; } = new Dictionary<string, double>();
        public Dictionary<string, double> RiskLookup { get; set; } = new Dictionary<string, double>();
        public Dictionary<string, string> CategoryLookup { get; set; } = new Dictionary<string, string>();

        // --- 追加：実行カウント・判定フラグ ---
        public long TrialCount { get; set; } = 0;
        public bool IsFirstRead { get; set; } = true;

        // --- 追加：資金・ベット関連の動的データ ---
        public decimal BaseBalance { get; set; } = 0m;
        public decimal HighWaterMark { get; set; } = 0m;
        public decimal BetValue { get; set; } = 0m;
        public decimal BetMulti { get; set; } = 0m;

        public decimal BetLimit { get; set; } = 0m;

        public BetSetting CurrentSetting { get; set; }

        // --- 追加：動作モード・選択状態 ---
        public string LastSelectedArea { get; set; } = "Over";
        public long Mode { get; set; } = 0;

        // --- 追加：系統ごとのまとまり（IndexGroup） ---
        public IndexGroup Overall { get; set; } = new IndexGroup();
        public IndexGroup Idx11 { get; set; } = new IndexGroup();
        public IndexGroup Idx3 { get; set; } = new IndexGroup();

        // --- 追加：収支計算用 ---
        public decimal MinDd { get; set; } = 0;

        public EdgeAnalysisResult CurrentEdgeResult { get; set; } = new EdgeAnalysisResult();



        /// <summary>
        /// 履歴にキーを追加し、古いものを削除する（AppGlobalの定数を参照）
        /// </summary>
        /// 

        // --- 計算用の数列データと定義（これを追加） ---

        public readonly int[] Splits = { 2, 3, 5, 11, 12, 18, 21, 33 };
        public readonly int[] periods = { 11, 53, 311 };

        // 0/1の履歴（微分和用）
        public Dictionary<string, List<int>> AreaHistories { get; set; } = new Dictionary<string, List<int>>();

        // 生の出目履歴（VMA用）
        public List<decimal> RawValueHistory { get; set; } = new List<decimal>();
        public void AddHistory(string key)
        {
            MaxEHistory.Enqueue(key);
            // AppGlobal.MaxHistoryCount (25など) を超えたら古い順に捨てる
            while (MaxEHistory.Count > AppGlobal.MaxHistoryCount)
            {
                MaxEHistory.Dequeue();
            }
        }

        public void InitializeHistoryFromCsv(string filePath)
        {
            if (!System.IO.File.Exists(filePath)) return;

            var lines = System.IO.File.ReadAllLines(filePath);
            AreaHistories.Clear();
            RawValueHistory.Clear();

            foreach (var line in lines)
            {
                var cols = line.Split(',');
                if (cols.Length > 0 && decimal.TryParse(cols[0], out decimal val))
                {
                    RawValueHistory.Add(val);

                    // 各分割数ごとに当たり判定を行い、0/1数列を作る
                    foreach (int div in Splits)
                    {
                        decimal areaSize = 100m / div;
                        int hitPos = (int)Math.Floor(val / areaSize);
                        if (hitPos >= div) hitPos = div - 1;

                        for (int p = 0; p < div; p++)
                        {
                            string key = $"Idx{div}_{p}";
                            if (!AreaHistories.ContainsKey(key)) AreaHistories[key] = new List<int>();

                            AreaHistories[key].Add(p == hitPos ? 1 : 0);

                            // 直近1000件に制限
                            if (AreaHistories[key].Count > 1000) AreaHistories[key].RemoveAt(0);
                        }
                    }
                }
            }
        }
    }

    public class BetResult
    {
        public decimal ResultValue { get; set; }
        public decimal Profit { get; set; }
        public bool isWin { get; set; }

        public string Zone2 { get; set; }
        public string Zone3 { get; set; }
        public string Zone5 { get; set; }
    }

    public class BetSetting
    {
        public long Number { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string RawBalance { get; set; } = "0";
        public string RawMultiplier { get; set; } = "0";
        public string RawBetAmount { get; set; } = "0";
        public string RawRollTarget { get; set; } = "0";
        public string WinMode { get; set; } = "Over";

        public decimal Balance => Parse(RawBalance);
        public decimal Multiplier => Parse(RawMultiplier);
        public decimal BetAmount => Parse(RawBetAmount);
        public decimal RollTarget => Parse(RawRollTarget);

        private decimal Parse(string val) =>
            decimal.TryParse(System.Text.RegularExpressions.Regex.Replace(val ?? "0", @"[^0-9.]", ""), out decimal res) ? res : 0;
        // ★★★ これを追加！ ★★★
        // 保存時や解析時に「どの設定か」を識別するためのキー
        public string Key => $"{WinMode}_{RawMultiplier}";
        // ★ これを追加
        public decimal RiskRate => Balance > 0 ? (BetAmount / Balance) * 100 : 0;

        // 指定した分割数(div)に対して、現在のターゲットがどこにあるか記号で返す
        public string GetTargetZone(int div, decimal resultValue)
        {
            // 出目が 0 以下の場合は未実行とみなして白枠
            if (resultValue <= 0) return new string('□', div);

            decimal areaSize = 100m / div;
            var icons = new string[div];

            // 出目がどのインデックスに落ちたか計算 (0 ～ div-1)
            int hitPos = (int)Math.Floor(resultValue / areaSize);
            if (hitPos >= div) hitPos = div - 1;

            for (int i = 0; i < div; i++)
            {
                // 今回の出目が落ちた場所だけを「■」にする（または「▲」）
                icons[i] = (i == hitPos) ? "■" : "□";
            }

            return string.Join(" ", icons);
        }
    }

    // --- データ構造の定義（AppData.cs 内に配置） ---

    public struct RiskInfo
    {
        public long Hamari;
        public decimal Drawdown;
    }

    public struct RankDetail
    {
        public decimal Edge;
        public decimal Risk;

        public RankDetail(decimal val) { Edge = val; Risk = val; }

        public void Update(decimal newEdge, decimal newRisk)
        {
            if (newEdge != 0) Edge = (Edge * 2m + newEdge) / 3m;
            if (newRisk != 0) Risk = (Risk * 2m + newRisk) / 3m;
        }
        public override string ToString() => $"{Edge:F3}/{Risk:F3}";
    }

    public class IndexGroup
    {
        public RankDetail High = new RankDetail(1m);
        public RankDetail Mid = new RankDetail(1m);
        public RankDetail Low = new RankDetail(1m);

        public void UpdateFromGroupResult(GroupResult res)
        {
            High.Update(res.High.Edge, res.High.Risk);
            Mid.Update(res.Mid.Edge, res.Mid.Risk);
            Low.Update(res.Low.Edge, res.Low.Risk);
        }

        public decimal Hamari;
        public decimal Drawdown;
    }

    // --- 解析結果の全体をまとめる箱 ---
    public class EdgeAnalysisResult
    {
        public GroupResult Overall { get; set; } = new GroupResult();
        public GroupResult Idx11 { get; set; } = new GroupResult();
        public GroupResult Idx3 { get; set; } = new GroupResult();
    }

    // --- 各モード（Overall/Idx11など）ごとの中身 ---
    public class GroupResult
    {
        public EdgeRiskPair High { get; set; } = new EdgeRiskPair();
        public EdgeRiskPair Mid { get; set; } = new EdgeRiskPair();
        public EdgeRiskPair Low { get; set; } = new EdgeRiskPair();
    }

    // --- エッジとリスクのペア ---
    public class EdgeRiskPair
    {
        public decimal Edge { get; set; }
        public decimal Risk { get; set; }
    }




}
