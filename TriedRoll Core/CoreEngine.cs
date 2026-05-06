using static System.Runtime.InteropServices.JavaScript.JSType;

namespace TriedRoll_Core
{
    public class CoreEngine
    {
        private AppData _data;
      
        private readonly int[] _splits = { 2, 3, 5, 7, 11 };
        private readonly int[] _periods = { 11, 53, 311 };
        public int CurrentDiv { get; set; } = 11; // デフォルト値を11に設定

        public CoreEngine(AppData data) => _data = data;

        // --- 1. 計算コアロジック ---

        private List<decimal> vmalist = new List<decimal>();

        string box1, box2, box3;

        public decimal CalculateVariance(List<int> history, int period, int div)
        {
            // 1. period分＋差分を取るための「1」が足りなければ、安全に 0 を返す
            if (history == null || history.Count <= period) return 0m;

            // === Step 1: 理想値の定義 ===
            var idealHits = new decimal[period];
            for (int i = 0; i < period; i++)
            {
                idealHits[i] = (i % div == 0) ? 1.0m : 0.0m;
            }

            decimal realDifferentialSum = 0;
            decimal idealDifferentialSum = 0;
            decimal realSum = 0;
            decimal idealSum = 0;

            // 2. startIdx を計算 (history.Count が period+1 以上なら必ず 1 以上になる)
            int startIdx = history.Count - period;

            for (int i = startIdx; i < history.Count; i++)
            {
                // 3. realDifferentialSum の計算で必ず i-1 が存在することを保証
                // startIdx が 1 以上なら、i-1 は 0 以上になるのでエラーになりません
                realDifferentialSum += Math.Abs(history[i] - history[i - 1]);

                int idealIdx = i - startIdx;
                if (idealIdx > 0)
                {
                    idealDifferentialSum += Math.Abs(idealHits[idealIdx] - idealHits[idealIdx - 1]);
                }

                realSum += history[i];
                idealSum += idealHits[idealIdx];
            }

            // === Step 3: 指数の算出 ===
            decimal FrequencyIndex = idealDifferentialSum != 0 ? realDifferentialSum / idealDifferentialSum : (decimal)period;
            decimal HitIndex = idealSum != 0 ? (realSum / idealSum) - 1m : 0m;

            return FrequencyIndex * HitIndex;
        }


        // --- 2. 解析・同期メイン処理 ---

        // 小数点第2位以下を物理的に切り捨てる関数
        string Fix1(decimal val) => (Math.Truncate(val * 10.0m) / 10.0m).ToString("F1");

        // --- 2. 解析・同期メイン処理 ---

        public string GetRankingText()
        {
            if (_data.MaxEHistory == null || _data.MaxEHistory.Count == 0) return "No Data";

            // 履歴内のBaseKey（Idx11_10等）をグループ化して出現回数順に並べる
            var ranking = _data.MaxEHistory
                .GroupBy(k => k)
                .OrderByDescending(g => g.Count())
                .Take(10) // 上位10件
                .Select((g, index) => $"{index + 1}. {g.Key} ({g.Count()}回)")
                .ToList();

            return string.Join(Environment.NewLine, ranking);
        }

        //移動平均用
        private readonly Queue<decimal> _VPma5 = new Queue<decimal>();
        private decimal _sum = 0;
        private readonly int _windowSize = 5;
        public decimal movingaverageVP(decimal newValue)
        {
            _VPma5.Enqueue(newValue);
            _sum += newValue;

            if (_VPma5.Count > _windowSize)
            {
                _sum -= _VPma5.Dequeue();
            }

            return _sum / _VPma5.Count;
        }

        // 引数に GenerateVmaParams で作ったリストを受け取るように変更
        // --- 2. 解析・同期メイン処理 ---

        // 引数の順番を (リスト, 数値) に変更し、数値を double 型で受けるように修正
        // 引数を整理：現在のVP（計算済み）と最新の出目を受け取る
        public EdgeAnalysisResult GetEdgeAnalysis(decimal lastRollValue)
        {
            var result = new EdgeAnalysisResult();
            var currentSignals = new List<SignalInfo>();
            var VstrDic = new Dictionary<string, string>();
            var vmaDic = new Dictionary<string, decimal>();

            vmalist.Clear();
             decimal currentTotalVp = 0m;

            // 2. 全インデックス走査とVP計算
            foreach (int div in _splits)
            {
                for (int i = 0; i < div; i++)
                {
                    string baseIdx = $"Idx{div}_{i}";
                    if (!_data.AreaHistories.ContainsKey(baseIdx)) continue;

                    foreach (int p in _periods)
                    {
                        decimal vma = CalculateVariance(_data.AreaHistories[baseIdx].ToList(), p, div);

                        vmaDic[$"{baseIdx}_V{p}"] = vma; // 後でEdge/Risk計算の際に参照できるように辞書に保存

                        string vStr = Fix1(vma);

                        VstrDic[$"{baseIdx}_V{p}"] = vStr; // 後でEdge/Risk計算の際に参照できるように辞書に保存

                        vmalist.Add(vma);
                    }

                }
            }

            // 1. 各要素を足して平均を算出
            decimal average = vmalist.Any() ? vmalist.Average() : 0m;

            // 2. 偏差の2乗（(x - 平均)^2）の合計を算出
            decimal sumOfSquares = 0m;
            foreach (var vma in vmalist)
            {
                decimal diff = vma - average;
                sumOfSquares += diff * diff;
            }

            // 3. 分散（偏差平方和 / 要素数）を計算し、変数に格納
            // Pythonの np.var (axis=0) と同じ「母分散」の計算です
            currentTotalVp = vmalist.Count > 0
                ? sumOfSquares / (decimal)vmalist.Count
                : 0m;

            // 4. 計算が終わったらリストをクリア（メモリ管理）
            vmalist.Clear();

            currentTotalVp = movingaverageVP(currentTotalVp); // ここで移動平均を取る

            string vpStr = Fix1(currentTotalVp);
            _data.LastTotalVp = _data.CurrentTotalVp;
            _data.CurrentTotalVp = currentTotalVp;


            // 1. モメンタムの判定
            decimal momentum = CalculateMomentum(currentTotalVp);
            string suffix = "_MS";
            if (Math.Abs(momentum) >= 0.001m)
            {
                suffix = momentum > 0 ? "_MP" : "_MM";
            }


            _data.CurrentMomentumSuffixBefore = _data.CurrentMomentumSuffix; // 前回のモメンタム状態を保存
            _data.CurrentMomentum = momentum; // 最新のモメンタム値を保存
            _data.CurrentMomentumSuffix = suffix; // これで全体でモメンタムの状態を参照できるようになる

            if (suffix == box1 && suffix == box2 && suffix == box3) suffix = suffix + "x";
             box3 = box2;
             box2 = box1;
             box1 = _data.CurrentMomentumSuffix;

            // 2. 全インデックス走査と辞書引き
            foreach (int div in _splits)
            {
                for (int i = 0; i < div; i++)
                {
                    string baseIdx = $"Idx{div}_{i}";
                    if (!_data.AreaHistories.ContainsKey(baseIdx)) continue;

                    foreach (int p in _periods)
                    {
                        decimal vma = vmaDic.ContainsKey($"{baseIdx}_V{p}") ? vmaDic[$"{baseIdx}_V{p}"] : 0m;
                        string vStr = VstrDic.ContainsKey($"{baseIdx}_V{p}") ? VstrDic[$"{baseIdx}_V{p}"] : "0.0";
                        string lookupKey = $"{baseIdx}_V{p}_{vStr}_VP_{vpStr}{suffix}";

                        if (_data.EdgeLookup.TryGetValue(lookupKey, out decimal edgeVal))
                        {
                            _data.RiskLookup.TryGetValue(lookupKey, out decimal riskVal);
                            _data.CategoryLookup.TryGetValue(lookupKey, out string Cate);
                            _data.MaxL3Lookup.TryGetValue(lookupKey, out int maxL3Val);

                            var info = new SignalInfo
                            {
                                Key = lookupKey,
                                BaseKey = baseIdx,
                                Edge = edgeVal,
                                Risk = riskVal,
                                Value = vma,
                                Category = Cate,
                                Sharpe = riskVal > 0 ? edgeVal / riskVal : 0m,
                                MaxL3 = maxL3Val,
                                Div = div,
                                Cell = i,
                                Span = p
                            };

                            currentSignals.Add(info);

                        }
                    }
                }
            }



            // 3. 履歴（ベスト5）の蓄積：_data.MaxEHistory を使用
            var top5 = currentSignals
                .Where(s => s.Risk > 0)
                .OrderByDescending(s => s.Edge / s.Risk)
                .Take(5)
                .ToList();

            foreach (var s in top5)
            {
                _data.MaxEHistory.Enqueue(s.BaseKey);
            }

            // RankingWindowSizeに基づいて古いデータを削除
            while (_data.MaxEHistory.Count > AppGlobal.MaxHistoryCount)
            {
                _data.MaxEHistory.Dequeue();
            }

            // 4. Overall (High/Mid/Low) の更新
            UpdateOverallData(currentSignals);
            MapSignalToResult(currentSignals);

            // 5. ステータス同期
            _data.LastTotalVp = currentTotalVp;
            if (top5.Count > 0)
            {
                _data.ActiveBestKey = top5[0].Key;
            }


            return result;
        }

        private void UpdateOverallData(List<SignalInfo> currentSignals)
        {
            var historyList = _data.MaxEHistory.ToList();

            // 重み付き集計用の変数
            decimal weightedEdgeH = 0m; decimal weightedRiskH = 0m; decimal totalWeightH = 0m;
            decimal weightedEdgeM = 0m; decimal weightedRiskM = 0m; decimal totalWeightM = 0m;
            decimal weightedEdgeL = 0m; decimal weightedRiskL = 0m; decimal totalWeightL = 0m;

            int MaxL3_H = 0; int MaxL3_M = 0; int MaxL3_L = 0;

            foreach (var c in currentSignals)
            {
                if (c.Category == null) continue;

                // --- 1. Spanに基づいた重みの決定 ---
                // 長期(311等) = 1.5, 中期 = 1.25, 短期 = 1.0
                decimal weight = 1.0m;
                if (c.Span >= 300) weight = 1.5m;      // 長期
                else if (c.Span >= 100) weight = 1.25m; // 中期
                else weight = 1.0m;                    // 短期

                // カテゴリ判定 (共通化)
                string categoryName = c.Category.Replace("系", "");

                // 共通の補正値
                decimal adjustedMaxL3 = c.MaxL3;

                // --- 2. 各カテゴリへの加算（値 × 重み） ---
                if (categoryName == "High")
                {
                    weightedEdgeH += c.Edge * weight;
                    weightedRiskH += c.Risk * weight;
                    totalWeightH += weight;
                    if (MaxL3_H < adjustedMaxL3) MaxL3_H = (int)adjustedMaxL3;
                }
                else if (categoryName == "Mid")
                {
                    weightedEdgeM += c.Edge * weight;
                    weightedRiskM += c.Risk * weight;
                    totalWeightM += weight;
                    if (MaxL3_M < adjustedMaxL3) MaxL3_M = (int)adjustedMaxL3;
                }
                else if (categoryName == "Low")
                {
                    weightedEdgeL += c.Edge * weight;
                    weightedRiskL += c.Risk * weight;
                    totalWeightL += weight;
                    if (MaxL3_L < adjustedMaxL3) MaxL3_L = (int)adjustedMaxL3;
                }
            }

            // --- 3. 重み付き平均の適用 ---
            // 単純な個数(intH)ではなく、重みの総計(totalWeightH)で割る
            if (totalWeightH > 0)
                _data.Overall.High.Update(weightedEdgeH / totalWeightH, weightedRiskH / totalWeightH, MaxL3_H);

            if (totalWeightM > 0)
                _data.Overall.Mid.Update(weightedEdgeM / totalWeightM, weightedRiskM / totalWeightM, MaxL3_M);

            if (totalWeightL > 0)
                _data.Overall.Low.Update(weightedEdgeL / totalWeightL, weightedRiskL / totalWeightL, MaxL3_L);
        }
        private void MapSignalToResult(List<SignalInfo> currentSignals)
        {
            // --- 1. IndexGroup マッピング ---
            var divGroups = new Dictionary<int, IndexGroup>
    {
        { 2, _data.Idx2 }, { 3, _data.Idx3 }, { 5, _data.Idx5 },
        { 7, _data.Idx7 }, { 11, _data.Idx11 }
    };

            // --- 2. High/Low 集計用（Cntの代わりにWeightSumを保持） ---
            // (highWE, highWR, lowWE, lowWR, highMax3L, lowMax3L, highWSum, lowWSum)
            var stats = new Dictionary<int, (decimal hE, decimal hR, decimal lE, decimal lR, int hMax, int lMax, decimal hWSum, decimal lWSum)>();
            foreach (var div in divGroups.Keys)
            {
                stats[div] = (0m, 0m, 0m, 0m, 0, 0, 0m, 0m);
            }

            // --- 3. Signal処理 ---
            foreach (var info in currentSignals)
            {
                if (!divGroups.TryGetValue(info.Div, out var targetGroup))
                    continue;

                if (info.Div == 0) continue;

                // --- 重みの決定 ---
                decimal weight = 1.0m;
                if (info.Span >= 300) weight = 1.5m;
                else if (info.Span >= 100) weight = 1.25m;

                decimal adjustedMaxL3 = info.MaxL3;

                // A. 全セルの動的更新 (各セル単位でも重みを考慮したい場合は、ここも調整)
                if (targetGroup.CellDetails.TryGetValue(info.Cell, out var cell))
                {
                    cell.Update(info.Edge, info.Risk, (int)adjustedMaxL3, info.Sharpe);
                }

                // B. High/Low 集計 (加重加算)
                var s = stats[info.Div];

                if (info.Cell == 0) // Lowセル
                {
                    s.lE += info.Edge * weight;
                    s.lR += info.Risk * weight;
                    s.lMax = Math.Max(s.lMax, (int)adjustedMaxL3);
                    s.lWSum += weight;
                }
                else if (info.Cell == info.Div - 1) // Highセル
                {
                    s.hE += info.Edge * weight;
                    s.hR += info.Risk * weight;
                    s.hMax = Math.Max(s.hMax, (int)adjustedMaxL3);
                    s.hWSum += weight;
                }

                stats[info.Div] = s;
            }

            // --- 4. High/Low の加重平均値を適用 ---
            foreach (var div in divGroups.Keys)
            {
                var s = stats[div];
                var group = divGroups[div];

                if (s.lWSum > 0)
                    group.Low.Update(s.lE / s.lWSum, s.lR / s.lWSum, s.lMax);

                if (s.hWSum > 0)
                    group.High.Update(s.hE / s.hWSum, s.hR / s.hWSum, s.hMax);
            }

        }
        public void UpdateStatistics(BetResult res)
        {
            _data.TrialCount++;
            _data.IsWin = res.isWin;

            if (res.isWin)
            {
                if (_data.Balance > _data.HighWaterMark)
                {
                    _data.HighWaterMark = _data.Balance;
                    _data.BestCellScore= (int)(_data.BestCellScore * 0.5m); // ベストスコアを50%減算して更新
                                                // _data.Overall.Drawdown = 0; _data.Idx11.Drawdown = 0; _data.Idx3.Drawdown = 0;
                }
                UpdateWinModeStats(res.Profit);

                _data.StreakWin++;
                _data.StreakLose = 0;

                _data.WLcount ++;
            }
            else
            {
                UpdateLossModeStats(res.Profit);

                _data.StreakWin = 0;
                _data.StreakLose++;

                _data.WLcount--;
        
                
            }


        }

        public void UpdateAreaHistories(decimal resultValue)
        {
            // Rawデータの履歴も必要ならここに追加（任意）
            // RawValueHistory.Add(resultValue);

            foreach (int div in _splits)
            {
                int currentIdx = GetSegmentIndex(resultValue, div);

                for (int i = 0; i < div; i++)
                {
                    string key = $"Idx{div}_{i}";

                    // 1. 履歴リストの初期化と追加
                    if (!_data.AreaHistories.ContainsKey(key)) _data.AreaHistories[key] = new List<int>();

                    bool isHit = (currentIdx == i);
                    _data.AreaHistories[key].Add(isHit ? 1 : 0);

                    // 履歴の件数制限（400件）
                    if (_data.AreaHistories[key].Count > 400) _data.AreaHistories[key].RemoveAt(0);

                    // 2. ハマリカウントの更新（ここが追加ポイント）
                    if (!_data.CurrentHamariCounts.ContainsKey(key)) _data.CurrentHamariCounts[key] = 0;

                    if (isHit)
                    {
                        // 当たり：ハマリをリセット
                        _data.CurrentHamariCounts[key] = 0;
                    }
                    else
                    {
                        // ハズレ：ハマリを増やす
                        _data.CurrentHamariCounts[key]++;
                    }

                    // 3. 追い込み判定（デバッグやフラグ立てに利用）
                    // LogIfDeepHamari(key, CurrentHamariCounts[key], div);
                }
            }
        }


        private void UpdateWinModeStats(decimal profit)
        {
            switch (_data.Mode)
            {
                case 0: _data.Overall.Drawdown -= profit; _data.Overall.Hamari -= 1; if (_data.Overall.Hamari < 1) _data.Overall.Hamari = 1; break;
                case 1: _data.Idx11.Drawdown -= profit; _data.Idx11.Hamari -= 1; if (_data.Idx11.Hamari < 1) _data.Idx11.Hamari = 1; break;
                case 2: _data.Idx3.Drawdown -= profit; _data.Idx3.Hamari -= 1; if (_data.Idx3.Hamari < 1) _data.Idx3.Hamari = 1; break;
                case 3: _data.Idx2.Drawdown -= profit; _data.Idx2.Hamari -= 1; if (_data.Idx2.Hamari < 1) _data.Idx2.Hamari = 1; break;
            }

            if (_data.CurrentDrawdown <= 0) _data.Idx2.Hamari = 1; _data.Idx3.Hamari = 1; _data.Idx11.Hamari = 1; _data.Overall.Hamari = 1;
        }

        private void UpdateLossModeStats(decimal profit)
        {
            switch (_data.Mode)
            {
                case 0: _data.Overall.Hamari++; _data.Overall.Drawdown -= profit; break;
                case 1: _data.Idx11.Hamari++; _data.Idx11.Drawdown -= profit; break;
                case 2: _data.Idx3.Hamari++; _data.Idx3.Drawdown -= profit; break;
                case 3: _data.Idx2.Hamari++; _data.Idx2.Drawdown -= profit; break;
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
        public void AppendAdvancedCsv(BetSetting s, BetResult r, List<string> signals)
        {
            try
            {
                string filePath = _data.SelectedLogFileName;


                string fileDir = @"C:\TriedRoll_log";

                string dirPath = Path.Combine(fileDir, filePath);

                bool isNewFile = !File.Exists(dirPath);

                using (var sw = new StreamWriter(dirPath, true, System.Text.Encoding.UTF8))
                {
                    if (isNewFile)
                    {
                        // ヘッダーに Signals を追加
                        sw.WriteLine("TrialCount,Timestamp,Balance,WinMode,Multiplier,RollTarget,BetAmount,ResultValue,Status,Zone2,Zone3,Zone5");
                    }

                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    string line = string.Join(",",
                         _data.TrialCount,                 // エンジン側でカウントアップされたNo
                         s.CreatedAt.ToString("HH:mm:ss"), // 実行時刻
                         s.Balance.ToString("F8"),         // 残高（8桁）
                         s.WinMode,                        // Over / Under
                         s.Multiplier.ToString("F2"),      // 倍率
                         s.RollTarget.ToString("F2"),      // ターゲット（境界線）
                         s.BetAmount.ToString("F8"),       // ベット額
                         r.ResultValue.ToString("F2"),     // 出目（実際の結果）
                         r.isWin ? "WIN" : "LOSS",         // 勝敗
                         r.Zone2,                          // 2分割表示
                         r.Zone3,                          // 3分割表示
                         r.Zone5                           // 5分割表示
                    );

                    sw.WriteLine(line);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CSV出力エラー: {ex.Message}");
            }
        }


        public int GetSegmentIndex(decimal value, int division)
        {
            decimal size = 100m / division;
            int idx = (int)(value / size);
            return Math.Min(idx, division - 1);
        }

        public decimal CalculateVmaVariance(List<decimal> vmaList)
        {
            if (vmaList == null || vmaList.Count == 0) return 0m;

            // 1. 平均を求める
            decimal average = vmaList.Average();

            // 2. 偏差の2乗（(x - 平均)^2）を合計する
            decimal sumOfSquares = 0m;
            foreach (var vma in vmaList)
            {
                decimal diff = vma - average;
                sumOfSquares += diff * diff;
            }

            // 3. 分散（偏差平方和 / 要素数）を返す
            return sumOfSquares / (decimal)vmaList.Count;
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



            // 3. CSVへの記録
            // AppendAdvancedCsv も第3引数が List<string> なのでそのまま渡せる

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

        public (decimal Lower, decimal Upper) GetCellRange(int div, int cellIndex)
        {
            // 1セルの幅を計算 (例: Div=3 なら 33.333... )
            if (div == 0) return (0, 50);

            decimal step = 100m / div;

            // 下限：セルの開始位置
            decimal lower = cellIndex * step;

            // 上限：次のセルの開始位置
            decimal upper = (cellIndex + 1) * step;

            // 最後のセルの場合、計算誤差で 99.999... になるのを防ぐため 100 に丸める処理
            if (cellIndex == div - 1)
            {
                upper = 100m;
            }

            return (lower, upper);

        }

        public static void CleanAndReorderLog(string filePath)
        {
            if (!File.Exists(filePath)) return;

            string tempPath = filePath + ".tmp";

            try
            {
                using (var reader = new StreamReader(filePath))
                using (var writer = new StreamWriter(tempPath))
                {
                    string header = reader.ReadLine();
                    if (header == null) return;
                    writer.WriteLine(header);

                    string lastBalance = "";
                    string lastResultValue = "";
                    int newTrialCount = 1;

                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        var cols = line.Split(',');
                        if (cols.Length < 8) continue;

                        string currentBalance = cols[2].Trim();
                        string currentResultValue = cols[7].Trim();

                        if (currentBalance == lastBalance && currentResultValue == lastResultValue)
                        {
                            continue;
                        }

                        cols[0] = newTrialCount.ToString();
                        writer.WriteLine(string.Join(",", cols));

                        lastBalance = currentBalance;
                        lastResultValue = currentResultValue;
                        newTrialCount++;
                    }
                }

                File.Delete(filePath);
                File.Move(tempPath, filePath);
               
            }
            catch (Exception ex)
            {
                Console.WriteLine($"エラー発生: {ex.Message}");
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        } // CleanAndReorderLogの終わり

        public BestCellResult GetBestCellAnalysis(int? div = null)
        {
            var allEvaluations = new List<CellEvaluation>();

            bool isLockMode = false;

            // --- 追加：ターゲット固定ロジック ---
            // 30で割り切れない、かつ既にベストが設定されている場合は「固定モード」
            if (_data.Bestdiv != 0)
            {
                //isLockMode = (_data.BestCellScore > _data.BestCellScoreBefore - 50);
            }

            List<int> targetDivs;
            if (isLockMode)
            {
                // 固定モード：現在選択中のDivのみを対象にする
                targetDivs = new List<int> { _data.Bestdiv };
            }
            else
            {

                targetDivs = new List<int> {2,3,5,7,11};

            }

            foreach (int d in targetDivs)
            {
                var stats = _data.GetIndexGroupByIndex(d);
                if (stats == null || stats.CellDetails == null) continue;

                for (int i = 0; i < d; i++)
                {
                    // 固定モードの時は、保存されているCellIndex以外はスキップ
                    if (isLockMode && i != _data.BestCell) continue;

                    if (!stats.CellDetails.ContainsKey(i)) continue;

                    var cellData = stats.CellDetails[i];
                    string key = $"Idx{d}_{i}";

                    int currentHamari = 0;
                    if (_data.CurrentHamariCounts.ContainsKey(key))
                    {
                        currentHamari = _data.CurrentHamariCounts[key];
                    }

                    decimal max3L = cellData.MaxL3;
                    if (max3L <= 0) continue;

                    decimal hamariRate = (decimal)currentHamari / max3L;
                    decimal baseScore = cellData.Sharpe *50m - currentHamari*3m;
                    decimal hamariBonus = hamariRate * hamariRate * 100m;
                    decimal totalScore = baseScore + hamariBonus;

                    bool isSafe = _data.Balance / (max3L + 1m) > _data.Balance * 0.03m;

                    if (cellData.Sharpe > 0 && isSafe)
                    {
                        allEvaluations.Add(new CellEvaluation
                        {
                            Div = d,
                            CellIndex = i,
                            Sharpe = cellData.Sharpe,
                            Max3L = max3L,
                            Score = totalScore,
                            HamariBonus = hamariBonus
                        });
                    }
                }
            }

            var sorted = allEvaluations.OrderByDescending(x => x.Score).ToList();
            
            var result = new BestCellResult();

            if (_data.BestCellScore < sorted[0].Score)
            {

                if (sorted.Count > 0)
                {
                    result.Best = sorted[0];
                    // 更新モードの時だけ、現在のターゲットを保存する（Analyzeメソッド側でSetBestしているなら不要
                    _data.BestCellScore = (int)result.Best.Score;

                    if (!isLockMode)
                    {
                        // ここで _data.Bestdiv = result.Best.Div 等をセットするか、
                        // 呼び出し元の Analyze で SetBest(result) を実行してください
                    }
                }

                if (sorted.Count > 1)
                {
                    result.RunnerUp = sorted[1];
                }
            }
            _data.BestCellScoreBefore = (int)sorted[0].Score;
            return result;
        }
    } // CoreEngineクラスの終わり
} // TriedRoll_Coreネームスペースの終わり