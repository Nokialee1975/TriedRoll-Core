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

        public int CurrentDiv { get; set; } = 11; // デフォルト値を11に設定

        public int Bestdiv;
        public int BestCell;
        public int BestCellMax3L;
        public int BestCellScoreBefore;
        public int BestCellScore;

        // --- 1. 基本設定（ここがエラーの原因である可能性が高いです） ---
        // この定義が抜けているか、名前が異なると「存在しません」エラーになります
        public string CurrentSiteName { get; set; } = "";

        public AppGlobal.SiteSettings CurrentSiteSettings { get; set; } = AppGlobal.AvailableSites[0];
        // シリーズとゲーム種別の保持
        public AppGlobal.SiteSeries CurrentSeries { get; set; } = AppGlobal.SiteSeries.PickSeries;
        public AppGlobal.GameType CurrentGame { get; set; } = AppGlobal.GameType.Dice;

        // サイト名とゲーム種別から自動的にファイル名を計算
        public string SelectedLogFileName
        {
            get
            {
                // CurrentSiteName が正しく定義されていればここでエラーは消えます
                if (string.IsNullOrEmpty(CurrentSiteName)) return "default_log.csv";

                // 先頭3文字を取得（例：pol）
                string prefix = CurrentSiteName.ToLower();

                // 最終的なファイル名（例：pol_pick_ult_log.csv）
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

        public decimal CurrentTotalVp { get; set; } = 0;
        public decimal CurrentMomentum { get; set; } = 0;

        public string CurrentMomentumSuffix { get; set; } = "";

        public string CurrentMomentumSuffixBefore { get; set; } = "";

        public decimal CurrentDrawdown { get; set; } = 0m;
        public string ActiveBestKey { get; set; } = null;
        public Dictionary<string, double> LastParams { get; set; } = new Dictionary<string, double>();

        public long WLcount { get; set; } = 0;

        public long Mode1count { get; set; } = 0;

        public long Mode2count { get; set; } = 0;

        // AppDataクラス内に配置
        public decimal RiskRate => (CurrentDrawdown / Balance) * 20
              + StreakLose*0.5m  // 連敗ごとに10%リスク評価を上乗せ
              + Bestdiv*0.5m * (BestCellMax3L /( Bestdiv+1)) * 0.1m;

        // --- 4. 履歴データ (Queueをカプセル化) ---
        public Queue<string> MaxEHistory { get; } = new Queue<string>();

        // --- 5. 統計マスタデータ (Dictionary) ---
        public Dictionary<string, decimal> EdgeLookup { get; set; } = new Dictionary<string, decimal>();
        public Dictionary<string, decimal> RiskLookup { get; set; } = new Dictionary<string, decimal>();
        public Dictionary<string, string> CategoryLookup { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, int> MaxL3Lookup { get; set; } = new Dictionary<string, int>();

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
        public IndexGroup Overall { get; set; } = new IndexGroup(0);
        public IndexGroup Idx11 { get; set; } = new IndexGroup(11);
        public IndexGroup Idx7 { get; set; } = new IndexGroup(7);
        public IndexGroup Idx5 { get; set; } = new IndexGroup(5);
        public IndexGroup Idx3 { get; set; } = new IndexGroup(3);
        public IndexGroup Idx2 { get; set; } = new IndexGroup(2);

        public IndexGroup GetIndexGroupByIndex(int i)
        {
            return i switch
            {
                2 => Idx2,
                3 => Idx3,
                5 => Idx5, 
                7 => Idx7,
                11 => Idx11,
                _ => Overall // 該当しない場合は全体統計
            };
        }

        // 各枠の現在のハマリ回数を保持する辞書
        // Key: "Idx3_0" など, Value: 現在の連敗数
        public Dictionary<string, int> CurrentHamariCounts = new Dictionary<string, int>();

        // --- 追加：収支計算用 ---
        public decimal MinDd { get; set; } = 0;

        public int StreakWin { get; set; } = 0;

        public int StreakLose { get; set; } = 0;

        public EdgeAnalysisResult CurrentEdgeResult { get; set; } = new EdgeAnalysisResult();



        /// <summary>
        /// 履歴にキーを追加し、古いものを削除する（AppGlobalの定数を参照）
        /// </summary>
        /// 

        // --- 計算用の数列データと定義（これを追加） ---

        public readonly int[] Splits = { 2, 3, 5,7, 11 };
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

                            //ハマり管理

                            // 辞書の初期化（キーがなければ作成）
                            if (!CurrentHamariCounts.ContainsKey(key)) CurrentHamariCounts[key] = 0;

                            if (p == hitPos)
                            {
                                // 当たったのでハマリ数をリセット
                                CurrentHamariCounts[key] = 0;
                            }
                            else
                            {
                                // ハズレなのでハマリ数をインクリメント
                                CurrentHamariCounts[key]++;
                            }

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
        public decimal BalanceAfter { get; set; }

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
        public int Max3L;

        public RankDetail(decimal val) { Edge = val; Risk = val; Max3L = 0; }

        public void Update(decimal newEdge, decimal newRisk,int new3L)
        {
            if (newEdge != 0) Edge = (Edge * 2m + newEdge) / 3m;
            if (newRisk != 0) Risk = (Risk * 2m + newRisk) / 3m;
            if (new3L != 0) Max3L = (Max3L * 2 + new3L) / 3;
        }
        public override string ToString() => $"{Edge:F4}/{Risk:F1}/{Max3L:F0}";
    }

    public class CellDetail
    {
        public decimal Edge;
        public decimal Risk;
        public decimal MaxL3;
        public decimal Sharpe; // 選択木のキーとなる安定度

        public CellDetail(decimal initialValue) { /* ... */ }

        public void Update(decimal e, decimal r, decimal m, decimal s)
        {
            this.Edge = e;
            this.Risk = r;
            this.MaxL3 = m;
            this.Sharpe = s;
        }
    }

    public class IndexGroup
    {
        
        public int bestCell;
        public StatsData Peak { get; set; }


        // --- 既存の固定枠（互換性のために残す） ---
        public RankDetail High = new RankDetail(1m);
        public RankDetail Mid = new RankDetail(1m);
        public RankDetail Low = new RankDetail(1m);

        // --- 新規：動的なセル管理 ---
        // セル番号をキーにして、詳細データを保持する
        public Dictionary<int, CellDetail> CellDetails = new Dictionary<int, CellDetail>();

        public int Division { get; private set; }
        public decimal Hamari;
        public decimal Drawdown;

        public IndexGroup(int div)
        {
            this.Division = div;
            // Divの数だけ CellDetail を生成
            for (int i = 0; i < div; i++)
            {
                CellDetails[i] = new CellDetail(1m);
            }
        }

        // 既存の更新メソッド（High/Mid/Low用）
        public void UpdateFromGroupResult(GroupResult res)
        {
            High.Update(res.High.Edge, res.High.Risk, res.High.Max3L);
            Mid.Update(res.Mid.Edge, res.Mid.Risk, res.Mid.Max3L);
            Low.Update(res.Low.Edge, res.Low.Risk, res.Low.Max3L);
        }

        // 新規：セルごとの更新メソッド
        public void UpdateCells(IEnumerable<CellResult> results)
        {
            foreach (var res in results)
            {
                if (CellDetails.ContainsKey(res.CellIndex))
                {
                    CellDetails[res.CellIndex].Update(res.Edge, res.Risk, res.MaxL3, res.Sharpe);
                }
            }
        }
    }

    public class StatsData
    {
        public decimal Edge { get; set; }
        public decimal Risk { get; set; }
        public int Max3L { get; set; }
    }

    public class CellResult
    {
        public int CellIndex { get; set; } // どのセルか（0, 1, 2...）
        public decimal Edge { get; set; }
        public decimal Risk { get; set; }
        public decimal MaxL3 { get; set; }
        public decimal Sharpe { get; set; } // 選択木に必須のシャープレシオ
    }

    // --- 解析結果の全体をまとめる箱 ---
    public class EdgeAnalysisResult
    {
        public GroupResult Overall { get; set; } = new GroupResult();
        public GroupResult Idx2 { get; set; } = new GroupResult();
        public GroupResult Idx3 { get; set; } = new GroupResult();
        public GroupResult Idx5 { get; set; } = new GroupResult();
        public GroupResult Idx7 { get; set; } = new GroupResult();
        public GroupResult Idx11 { get; set; } = new GroupResult();
    }

  
    // --- 各モード（Overall/Idx11など）ごとの中身 ---
    public class GroupResult
    {
        public EdgeRiskPair High { get; set; } = new EdgeRiskPair();
        public EdgeRiskPair Mid { get; set; } = new EdgeRiskPair();
        public EdgeRiskPair Low { get; set; } = new EdgeRiskPair();

        // ★★★ 追加: 動的セルデータ ★★★
        /// <summary>
        /// セル番号をキーにして、詳細データを保持する
        /// 例: CellDetails[0] = セル0の詳細情報、CellDetails[1] = セル1の詳細情報
        /// </summary>
        public Dictionary<int, CellDetail> CellDetails { get; set; } = new Dictionary<int, CellDetail>();

        /// <summary>
        /// 分割数（2, 3, 5, 11など）
        /// </summary>
        public int Division { get; set; }

        // ★ セル情報を初期化するメソッド
        /// <summary>
        /// 指定された分割数(div)でセルを初期化
        /// 例: InitializeCells(11) → セル0～10を生成
        /// </summary>
        public void InitializeCells(int div)
        {
            Division = div;
            CellDetails.Clear();
            for (int i = 0; i < div; i++)
            {
                CellDetails[i] = new CellDetail(1m);
            }
        }

        // ★ セル更新メソッド
        /// <summary>
        /// 複数のセル結果を一括更新
        /// </summary>
        public void UpdateCells(IEnumerable<CellResult> results)
        {
            foreach (var res in results)
            {
                if (CellDetails.ContainsKey(res.CellIndex))
                {
                    CellDetails[res.CellIndex].Update(res.Edge, res.Risk, res.MaxL3, res.Sharpe);
                }
            }
        }

        // ★ 最良セルを取得するメソッド
        /// <summary>
        /// Sharpe値が最も高いセルを取得
        /// </summary>
        public CellDetail GetBestCell()
        {
            return CellDetails.Values.OrderByDescending(c => c.Sharpe).FirstOrDefault();
        }
    }

    // --- エッジとリスクのペア ---
    public class EdgeRiskPair
    {
        public decimal Edge { get; set; }
        public decimal Risk { get; set; }
        public int Max3L { get; set; }
    }

    // 各セルの評価結果を保持するクラス
    public class CellEvaluation
    {
        public int Div { get; set; }
        public int CellIndex { get; set; }
        public decimal Sharpe { get; set; }
        public decimal Max3L { get; set; }
        public decimal Score { get; set; }

        public decimal HamariBonus { get; set; }
    }



    // 最終的に「一番良いセル」をまとめる結果クラス
    public class BestCellResult
    {
        public CellEvaluation Best { get; set; } = new CellEvaluation();
        public CellEvaluation RunnerUp { get; set; } = new CellEvaluation();

        // 1位と2位のスコア差を計算するプロパティ（おまけ）
        public decimal ScoreGap => Best.Score - RunnerUp.Score;
    }






}
