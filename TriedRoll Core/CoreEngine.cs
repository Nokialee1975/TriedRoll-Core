using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using static TriedRoll_Core.Form1;

namespace TriedRoll_Core
{
    public class CoreEngine
    {
        private AppData _data;
        private Dictionary<string, List<decimal>> _areaHistories = new Dictionary<string, List<decimal>>();
        private readonly int[] _splits = { 2, 3, 5, 7, 11 };
        private readonly int[] _periods = { 11, 53, 311 };

        public CoreEngine(AppData data) => _data = data;

        // --- 1. 計算コアロジック ---

        private double GetRoutineValue(List<double> seq, int div, int period)
        {
            if (seq.Count < period) return 0;
            var sub = seq.Skip(seq.Count - period).ToList();

            int tv = 0;
            for (int j = 1; j < sub.Count; j++)
            {
                if (sub[j - 1] != sub[j]) tv++;
            }

            int count = sub.Count(val => val == 1.0);
            double sign = (count >= (double)period / div) ? 1.0 : -1.0;
            return tv * sign;
        }

        public decimal CalculateVariance(List<decimal> history, int period, int div)
        {
            if (history == null || history.Count < period) return 0m;

            var idealSeq = Enumerable.Range(0, period).Select(i => (i % div == 0) ? 1.0 : 0.0).ToList();
            double refVal = Math.Abs(GetRoutineValue(idealSeq, div, period));
            if (refVal == 0) refVal = 1.0;

            var currentRange = history.Select(d => (double)d).ToList();
            double rawVal = GetRoutineValue(currentRange, div, period);

            return (decimal)(rawVal / refVal);
        }

        // --- 2. 解析・同期メイン処理 ---

        // 小数点第2位以下を物理的に切り捨てる関数
        string Fix1(decimal val) => (Math.Truncate(val * 10.0m) / 10.0m).ToString("F1");

        // --- 2. 解析・同期メイン処理 ---

        // 引数に GenerateVmaParams で作ったリストを受け取るように変更
        // --- 2. 解析・同期メイン処理 ---

        // 引数の順番を (リスト, 数値) に変更し、数値を double 型で受けるように修正
        // 引数を整理：現在のVP（計算済み）と最新の出目を受け取る
        public EdgeAnalysisResult GetEdgeAnalysis(decimal currentTotalVp, decimal lastRollValue)
        {
            var result = new EdgeAnalysisResult();
            var currentSignals = new List<SignalInfo>();

            string vpStr = Fix1(currentTotalVp);

            // 1. モメンタムの判定 (Python 144行目相当)
            decimal momentum = CalculateMomentum(currentTotalVp);
            string suffix = "_MS";
            if (Math.Abs(momentum) >= 0.001m)
            {
                suffix = momentum > 0 ? "_MP" : "_MM";
            }

            // 2. 「同じ動き」にするため、全ての分割数と全インデックスを走査
            foreach (int div in _splits)
            {
                for (int i = 0; i < div; i++)
                {
                    string baseIdx = $"Idx{div}_{i}";

                    // 履歴がないエリアはスキップ
                    if (!_areaHistories.ContainsKey(baseIdx)) continue;

                    foreach (int p in _periods)
                    {
                        // VMAを計算
                        decimal vma = CalculateVariance(_areaHistories[baseIdx], p, div);
                        string vStr = Fix1(vma);

                        // Python 143行目と100%一致するキー文字列
                        // 例: Idx11_0_V11_1.2_VP_15.2_MS
                        string lookupKey = $"{baseIdx}_V{p}_{vStr}_VP_{vpStr}{suffix}";

                        // 3. 辞書から期待値(Edge)とリスク(Risk)を引く
                        if (_data.EdgeLookup.TryGetValue(lookupKey, out double edgeVal))
                        {
                            _data.RiskLookup.TryGetValue(lookupKey, out double riskVal);

                            var info = new SignalInfo
                            {
                                Key = lookupKey,
                                Edge = (decimal)edgeVal,
                                Risk = (decimal)riskVal,
                                Value = vma,
                                Category = GetCategory(baseIdx) // 正確なHigh/Low判定
                            };

                            currentSignals.Add(info);
                            // UI用プロパティへ分配
                            MapSignalToResult(result, info);
                        }
                    }
                }
            }

            // 前回VPを保存
            _data.LastTotalVp = currentTotalVp;

            // 4. 最善手の選定
            var best = currentSignals.Where(s => s.Risk > 0)
                                     .OrderByDescending(s => s.Edge / s.Risk)
                                     .FirstOrDefault();
            if (best != null)
            {
                _data.ActiveBestKey = best.Key;
                _data.Overall.High.Edge = best.Edge;
                _data.Overall.High.Risk = best.Risk;
            }

            SyncToAppData(result);
            return result;
        }
        private void MapSignalToResult(EdgeAnalysisResult res, SignalInfo info)
        {
            // キー名に基づいて代表的なプロパティ（Idx11_10など）に流し込む
            if (info.Key.StartsWith("Idx11_10")) { res.Idx11.High.Edge = info.Edge; res.Idx11.High.Risk = info.Risk; }
            else if (info.Key.StartsWith("Idx11_0")) { res.Idx11.Low.Edge = info.Edge; res.Idx11.Low.Risk = info.Risk; }
            else if (info.Key.StartsWith("Idx3_2")) { res.Idx3.High.Edge = info.Edge; res.Idx3.High.Risk = info.Risk; }
            else if (info.Key.StartsWith("Idx3_0")) { res.Idx3.Low.Edge = info.Edge; res.Idx3.Low.Risk = info.Risk; }
        }

        private void SyncToAppData(EdgeAnalysisResult res)
        {
            // UIが参照している _data の各項目を更新
            _data.Idx11.High.Edge = res.Idx11.High.Edge;
            _data.Idx11.High.Risk = res.Idx11.High.Risk;

            _data.Idx11.Low.Edge = res.Idx11.Low.Edge;
            _data.Idx11.Low.Risk = res.Idx11.Low.Risk;

            _data.Idx3.High.Edge = res.Idx3.High.Edge;
            _data.Idx3.High.Risk = res.Idx3.High.Risk;

            _data.Idx3.Low.Edge = res.Idx3.Low.Edge;
            _data.Idx3.Low.Risk = res.Idx3.Low.Risk;
        }

        // --- 4. 統計・更新メソッド群 ---

        public void UpdateStatistics(BetResult res)
        {
            _data.TrialCount++;
            _data.IsWin = res.isWin;

            if (res.isWin)
            {
                if (_data.Balance > _data.HighWaterMark)
                {
                    _data.HighWaterMark = _data.Balance;
                    _data.Overall.Drawdown = 0; _data.Idx11.Drawdown = 0; _data.Idx3.Drawdown = 0;
                }
                UpdateWinModeStats(res.Profit);
            }
            else
            {
                UpdateLossModeStats(res.Profit);
            }

            // マイナスガード
            _data.Overall.Drawdown = Math.Max(0, _data.Overall.Drawdown);
            _data.Idx11.Drawdown = Math.Max(0, _data.Idx11.Drawdown);
        }

        private void UpdateWinModeStats(decimal profit)
        {
            switch (_data.Mode)
            {
                case 0: _data.Overall.Drawdown -= profit; if (_data.Overall.Drawdown <= 0) _data.Overall.Hamari = 1; break;
                case 1: _data.Idx11.Drawdown -= profit; if (_data.Idx11.Drawdown <= 0) _data.Idx11.Hamari = 1; break;
                case 2: _data.Idx3.Drawdown -= profit; if (_data.Idx3.Drawdown <= 0) _data.Idx3.Hamari = 1; break;
            }
        }

        private void UpdateLossModeStats(decimal profit)
        {
            switch (_data.Mode)
            {
                case 0: _data.Overall.Hamari++; _data.Overall.Drawdown -= profit; break;
                case 1: _data.Idx11.Hamari++; _data.Idx11.Drawdown -= profit; break;
                case 2: _data.Idx3.Hamari++; _data.Idx3.Drawdown -= profit; break;
            }
        }

        // --- 5. ユーティリティ // --- 6. 外部ファイル出力（CSV） ---

        // --- 6. 外部ファイル出力（CSV） ---

        // 引数の型を string から BetSetting に変更
        // --- 6. 外部ファイル出力（CSV） ---

        // 第1引数を BetSetting、第2引数を BetResult に変更
        // これで呼び出し側が AppendAdvancedCsv(setting, res) の形で通るようになる
        // --- 6. 外部ファイル出力（CSV） ---

        // 引数を以前の通り (BetSetting, BetResult, bool) の3つに戻したよ
        // --- 6. 外部ファイル出力（CSV） ---

        // 第3引数を bool から List<string> に変更
        public void AppendAdvancedCsv(BetSetting setting, BetResult res, List<string> signals)
        {
            try
            {
                string bestKey = setting?.Key ?? "NoKey";
                decimal resultValue = res?.ResultValue ?? 0m;
                bool isWin = res?.isWin ?? false; // 勝敗は res オブジェクトから取得

                // リスト内のシグナルをパイプ「|」記号などで連結して1つのセルに収める
                string signalData = (signals != null) ? string.Join("|", signals) : "";

                string dirPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                if (!Directory.Exists(dirPath)) Directory.CreateDirectory(dirPath);

                string filePath = Path.Combine(dirPath, $"TradeHistory_{DateTime.Now:yyyyMMdd}.csv");
                bool isNewFile = !File.Exists(filePath);

                using (var sw = new StreamWriter(filePath, true, System.Text.Encoding.UTF8))
                {
                    if (isNewFile)
                    {
                        // ヘッダーに Signals を追加
                        sw.WriteLine("Timestamp,BestKey,ResultValue,IsWin,Balance,Momentum,TotalVP,Signals");
                    }

                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    string line = string.Join(",",
                        timestamp,
                        bestKey,
                        resultValue,
                        isWin ? "WIN" : "LOSE",
                        _data.Balance,
                        _data.CurrentMomentum,
                        CalculateTotalVarianceP(resultValue).ToString("F2"),
                        $"\"{signalData}\"" // CSVが崩れないようダブルクォーテーションで囲む
                    );

                    sw.WriteLine(line);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CSV出力エラー: {ex.Message}");
            }
        }
        public void UpdateAreaHistories(decimal resultValue)
        {
            foreach (int div in _splits)
            {
                int currentIdx = GetSegmentIndex(resultValue, div);
                for (int i = 0; i < div; i++)
                {
                    string key = $"Idx{div}_{i}";
                    if (!_areaHistories.ContainsKey(key)) _areaHistories[key] = new List<decimal>();
                    _areaHistories[key].Add(currentIdx == i ? 1.0m : 0.0m);
                    if (_areaHistories[key].Count > 400) _areaHistories[key].RemoveAt(0);
                }
            }
        }

        public int GetSegmentIndex(decimal value, int division)
        {
            decimal size = 100m / division;
            int idx = (int)(value / size);
            return Math.Min(idx, division - 1);
        }

        public decimal CalculateTotalVarianceP(decimal roll)
        {
            decimal vps = 0m;
            foreach (int div in _splits)
            {
                // (roll // (100/div)) / div を再現
                decimal step1 = roll / (100m / div);
                vps += Math.Floor(step1) / (decimal)div;
            }
            return vps;
        }
        private string GetCategory(string idxName)
        {
            // Idx11_5 -> div=11, num=5 を抽出
            var parts = idxName.Replace("Idx", "").Split('_');
            if (parts.Length < 2) return "Mid";

            int div = int.Parse(parts[0]);
            int num = int.Parse(parts[1]);

            decimal startVal = (100m / div) * num;
            decimal endVal = (100m / div) * (num + 1);

            if (startVal >= 50m) return "High";
            if (endVal <= 50m) return "Low";
            return "Mid";
        }


        // --- 統計処理の統合実行メソッド ---

        // signals に = null を付けることで、引数が2つだけでも呼ばれるようになる
        public void ProcessStatistics(BetSetting setting, BetResult res, List<string> signals = null)
        {
            if (res == null) return;

            // 1. 勝敗統計、ドローダウン、ハマリ回数の更新
            UpdateStatistics(res);

            // 2. 残高の反映
            _data.Balance += res.Profit;

            // 3. CSVへの記録
            // AppendAdvancedCsv も第3引数が List<string> なのでそのまま渡せる
            AppendAdvancedCsv(setting, res, signals);

            // 4. ハイウォーターマークの更新
            if (_data.Balance > _data.HighWaterMark)
            {
                _data.HighWaterMark = _data.Balance;
            }
        }
        // --- 7. パラメータ生成ユーティリティ ---

        /// <summary>
        /// Python(make_dummy.py)の定義に準拠したモメンタム計算
        /// 前回のVPとの差分を算出する
        /// </summary>
        public decimal CalculateMomentum(decimal currentVp)
        {
            // 前回のVPを保持しておく変数（メンバ変数として定義が必要）
            // private double _lastVp;

            decimal diff = currentVp - _data.LastTotalVp;
            //_data.LastTotalVp = currentVp; // 次回のために保存

            return diff;
        }

        /// <summary>
        /// 解析に使用するVMAパラメータのリストを生成します。
        /// 以前の仕様に基づき、分割数(splits)と期間(periods)の組み合わせを返します。
        /// </summary>
        // --- 7. パラメータ生成ユーティリティ ---

        // パターンA：引数なし（全パターン生成）
        public List<VmaParam> GenerateVmaParams()
        {
            var allParams = new List<VmaParam>();
            foreach (int div in _splits)
            {
                allParams.AddRange(GenerateVmaParams(div)); // 下の「引数あり版」を呼び出す
            }
            return allParams;
        }

        // パターンB：引数あり（特定の分割数 div の中身だけ生成）
        // 呼び出し側が GenerateVmaParams(11) などとしている場合はこちらが動く
        // --- 7. パラメータ生成ユーティリティ ---

        /// <summary>
        /// 現在の出目(decimal)を受け取り、各分割数においてどのインデックスに該当するかを計算して返します。
        /// </summary>
        public List<VmaParam> GenerateVmaParams(decimal value)
        {
            var paramsList = new List<VmaParam>();

            // _splits { 2, 3, 5, 7, 11 } のそれぞれについて計算
            foreach (int div in _splits)
            {
                // 出目がどのセグメントに入るかを算出 (0 ～ div-1)
                int currentIndex = GetSegmentIndex(value, div);

                // 各期間（11, 53, 311）ごとにパラメータを作成
                foreach (int p in _periods)
                {
                    paramsList.Add(new VmaParam
                    {
                        Division = div,
                        Index = currentIndex, // ここが「出目」によって動的に変わる
                        Period = p,
                        Key = $"Idx{div}_{currentIndex}_V{p}"
                    });
                }
            }

            return paramsList;
        }        // 補助型定義（もしクラス外に定義がない場合はクラス内に配置して）
        public class VmaParam
        {
            public int Division { get; set; }
            public int Index { get; set; }
            public int Period { get; set; }
            public string Key { get; set; }
        }
    }
}