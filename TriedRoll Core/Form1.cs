using Microsoft.Playwright;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Policy;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static TriedRoll_Core.AppGlobal;
using static TriedRoll_Core.Form1;

namespace TriedRoll_Core
{
    public partial class Form1 : Form
    {
        // ブラウザ操作などの「インフラ」系は Form1 に残す
        private IPlaywright _playwright;
        private IBrowserContext _context;
        private IPage _page;
        private long _readCount = 0;

        // ★ ここがポイント！ ★
        // 他の全ての変数（データ・状態）は AppData クラスに任せる
        private AppData _data = new AppData();

        private CoreEngine _engine;
        private StrategyEngine _strategy;

        private ISiteScraper _scraper;

        // タスクバーを光らせるための宣言
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool FlashWindow(IntPtr hWnd, bool bInvert);

        // 前回の値を保持する変数（メソッドの外に定義）
        private decimal _lastCheckedBalance = 0;
        private decimal _lastCheckedResultValue = -1;



        public void CoreEngine(AppData data, SiteSeries series)
        {
            _data = data;
            // シリーズに応じて、使う「操作マニュアル」を切り替える
            _scraper = series switch
            {
                SiteSeries.PickSeries => new PickSeriesScraper(_data, _engine),
                _ => throw new Exception("未対応のシリーズです")
            };
        }

        public async Task ExecuteCycle(IPage page)
        {
            // 1. 読み取り（シリーズ別のクラスが実行）
            decimal balance = await _scraper.GetBalanceAsync(page);

            // 2. 判断（ここは全シリーズ共通の戦略ロジック）
            // _data を使ってランキング計算などを行う

            // 3. ベット（シリーズ別のクラスが実行）
            // await _scraper.PlaceBetAsync(page, _data.BetValue, "Over");
        }

        public Form1()
        {
            InitializeComponent();

            // --- 「部品」の実体を作る順序を正しく ---
            _data = new AppData();

            // ★ 1番目: _engine を先に初期化
            _engine = new CoreEngine(_data);

            // ★ 2番目: _scraper を初期化（_engine が null でない状態で）
            _scraper = new PickSeriesScraper(_data, _engine);

            _scraper.LogHandler = (message) =>
            {
                this.Invoke(new Action(() =>
                {
                    richTextBox1.AppendText(message);
                }));
            };

            // ★ 3番目: _strategy を初期化
            _strategy = new StrategyEngine(_data, _engine);

            SetupDataGridView();
            SetupComboBox();

            _data.Overall.Drawdown = 0m;
            _data.Idx3.Drawdown = 0m;
            _data.Idx11.Drawdown = 0m;

        }
        private void SetupDataGridView()
        {
            // 列数を配列の数に合わせる
            dgvLogs.ColumnCount = AppGlobal.LogColumnNames.Length;

            // ループで一気に名前を設定
            for (int i = 0; i < AppGlobal.LogColumnNames.Length; i++)
            {
                dgvLogs.Columns[i].Name = AppGlobal.LogColumnNames[i];
            }
        }

        private void SetupComboBox()
        {
            cmbSites.Items.Clear();

            // AppGlobal.AvailableSites から Domain（文字列）だけを抽出して配列にする
            var domainList = AppGlobal.AvailableSites
                                      .Select(s => s.Domain)
                                      .ToArray();

            // 抽出したドメイン名の配列をセットする
            cmbSites.Items.AddRange(domainList);

            if (cmbSites.Items.Count > 0)
            {
                cmbSites.SelectedIndex = 0;
                _data.CurrentSiteName = cmbSites.SelectedItem.ToString();
            }

        }

        // ログインボタン
        private async void btnLogin_Click(object sender, EventArgs e)
        {
            string selected = cmbSites.Text.Trim();
            if (string.IsNullOrEmpty(selected))
            {
                MessageBox.Show("サイトを選択してください。");
                return;
            }

            try
            {
                // 1. URLの組み立て (変数の宣言を if の外に出す)
                string targetUrl = "";

                switch (_data.CurrentSeries)
                {
                    case SiteSeries.PickSeries:


                        if (_data.CurrentGame == AppGlobal.GameType.UltimateDice)
                        {
                            // UltimateDiceの場合
                            targetUrl = $"https://{selected}/ultimate.php";
                        }
                        else
                        {
                            // 通常Diceの場合
                            targetUrl = $"https://{selected}/dice.php"; // "/" が抜けていたので追加
                        }

                        break;

                    case SiteSeries.WolfSeries:

                        targetUrl = $"https://{selected}/casino/dice";
                        break;


                    case SiteSeries.FreeSeries:

                        if (_data.CurrentGame == AppGlobal.GameType.UltimateDice)
                        {
                            // UltimateDiceの場合
                            targetUrl = $"https://{selected}/games/ultimate_dice";
                        }
                        else
                        {
                            // 通常Diceの場合
                            targetUrl = $"https://{selected}/games/dice";
                        }
                        break;

                }

                // 2. ブラウザ初期化（既存コード）
                if (_playwright == null)
                {
                    _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
                    var userDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "user_data");
                    _context = await _playwright.Chromium.LaunchPersistentContextAsync(userDataPath, new BrowserTypeLaunchPersistentContextOptions
                    {
                        Headless = false,
                        SlowMo = 50
                    });
                    _page = _context.Pages.FirstOrDefault() ?? await _context.NewPageAsync();
                }

                // 3. 接続
                // これで targetUrl がエラーなく参照できます
                await _page.GotoAsync(targetUrl);
                richTextBox1.AppendText($"🌐 {targetUrl} に接続しました。\n");

                //await _page.PauseAsync(); // ここでインスペクターが起動し、一時停止する

                // 4. サイトごとのログ読み込みを実行
                // これも SelectedLogFileName が自動で切り替わっているので安心です
                LoadFromCsv();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"接続エラー: {ex.Message}");
            }
        }


        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            if (_context != null) await _context.DisposeAsync();
            _playwright?.Dispose();
            base.OnFormClosing(e);
        }



        private void AddLogToGrid(BetSetting s, BetResult r)
        {
            if (dgvLogs.InvokeRequired)
            {
                dgvLogs.Invoke(new Action(() => AddLogToGrid(s, r)));
                return;
            }

            // 1. 【根本解決】出目(r.ResultValue)に基づいてゾーン記号を生成
            // これで「出目に応じた場所」が ■ または ▲ になります
            r.Zone2 = s.GetTargetZone(2, r.ResultValue);
            r.Zone3 = s.GetTargetZone(3, r.ResultValue);
            r.Zone5 = s.GetTargetZone(5, r.ResultValue);

            // 2. CSV保存（エンジンの最新パラメータを使用）
            _engine.AppendAdvancedCsv(s, r, _data.LastParams.Values.Select(v => v.ToString("F6")).ToList());

            // 3. DataGridViewへの表示
            // s.Raw... ではなく、数値変換済みの s.Balance 等を参照することで反映漏れを防ぎます
            dgvLogs.Rows.Add(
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

            // 4. 自動スクロール
            if (dgvLogs.Rows.Count > 0)
            {
                dgvLogs.FirstDisplayedScrollingRowIndex = dgvLogs.Rows.Count - 1;
            }
        }
        private void LoadFromCsv()
        {
            string filePath = "C:\\TriedRoll_log\\" + _data.SelectedLogFileName;
            dgvLogs.Rows.Clear();
            _data.TrialCount = 0;
            _data.AreaHistories.Clear();
            _data.HighWaterMark = 0m; // ★ 読み込み開始前にリセット


            if (!File.Exists(filePath)) return;

            try
            {
                TriedRoll_Core.CoreEngine.CleanAndReorderLog(filePath); // ★ ここでファイルの整形と再保存を行う

                using (var sr = new StreamReader(filePath))
                {
                    sr.ReadLine(); // ヘッダー
                    while (!sr.EndOfStream)
                    {
                        var line = sr.ReadLine();
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var parts = line.Split(',');

                        if (parts.Length >= 12)
                        {
                            dgvLogs.Rows.Add(parts.Take(12).ToArray());

                            // ★ ここでトライアルカウントを増やす
                            _data.TrialCount++;

                            // --- 1. 出目の履歴蓄積 (既存処理) ---
                            if (decimal.TryParse(parts[7], out decimal rolledVal))
                            {
                                foreach (int div in _data.Splits)
                                {
                                    int currentIdx = _engine.GetSegmentIndex(rolledVal, div);
                                    for (int i = 0; i < div; i++)
                                    {
                                        string key = $"Idx{div}_{i}";
                                        if (!_data.AreaHistories.ContainsKey(key)) _data.AreaHistories[key] = new List<int>();
                                        _data.AreaHistories[key].Add(currentIdx == i ? 1 : 0);
                                        if (_data.AreaHistories[key].Count > 400) _data.AreaHistories[key].RemoveAt(0);
                                    }
                                }
                            }


                        }
                    }
                }

                // 読み込み完了ログ
                richTextBox1.AppendText($"✅ 履歴読み込み完了。HWMを {_data.HighWaterMark:F8} に設定しました。\n");
                richTextBox1.SelectionStart = richTextBox1.Text.Length;
                richTextBox1.ScrollToCaret();
            }
            catch (Exception ex) { /* エラー処理 */ }
        }


        private void btnStop_Click(object sender, EventArgs e)
        {
            _data.IsRunning = false;
            richTextBox1.AppendText("🛑 停止命令を送りました。現在のセットが終わり次第止まります。\n");
        }


        private void btnSetHWM_Click(object sender, EventArgs e)
        {
            // txtHWM に入力された文字列を数値に変換
            if (decimal.TryParse(txtHWM.Text, out decimal newHWM))
            {
                // 内部変数を更新
                _data.HighWaterMark = newHWM;

                // 初回読み取りフラグもオフにしておく（自動更新を有効にするため）
                _data.IsFirstRead = false;

                richTextBox1.AppendText($"⚙️");

            }
            else
            {
                MessageBox.Show("有効な数値を入力してください。");
            }
        }


        private void UpdateDDDisplay()
        {
            // メインスレッド（UI）以外から呼ばれても大丈夫なようにInvokeチェック
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(UpdateDDDisplay));
                return;
            }

            lblDD0.Text = $"DD0: {_data.Overall.Drawdown:F8}";
            lblDD1.Text = $"DD1: {_data.Idx11.Drawdown:F8}";
            lblDD2.Text = $"DD2: {_data.Idx3.Drawdown:F8}";

            // おまけ：DDが出ている時は赤文字にするなどの工夫
            lblDD0.ForeColor = _data.Overall.Drawdown > 0 ? Color.Red : Color.Black;
            lblDD1.ForeColor = _data.Idx11.Drawdown > 0 ? Color.Red : Color.Black;
            lblDD2.ForeColor = _data.Idx3.Drawdown > 0 ? Color.Red : Color.Black;
        }


        private void btnLoadCsv_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "CSVファイル(*.csv)|*.csv",
                Title = "統計CSVを選択してください"
            };

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // 1. 【辞書構築】解析用データを一括読み込み（ここがメイン）
                    // LoadStatistics内部で cols[7] や cols[8] を見るように修正済みである前提
                    LoadStatistics(ofd.FileName);

                    // 2. 表示用の処理（もし必要なら。不要なら削ってもOK）
                    // List<VmaRecord> records = LoadVmaCsv(ofd.FileName);
                    // DisplayAverages(records);

                    // 3. 確認ログ
                    richTextBox1.SelectionColor = Color.Lime; // 成功っぽく緑色に
                    richTextBox1.AppendText($"\n📊 統計データ構築完了: {_data.EdgeLookup.Count} 件の有効データを登録しました。\n");
                    richTextBox1.ScrollToCaret();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"CSV読み込み中にエラーが発生しました:\n{ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }


        public void LoadStatistics(string csvPath)
        {
            _data.EdgeLookup.Clear();
            _data.RiskLookup.Clear();
            _data.CategoryLookup.Clear();

            if (!File.Exists(csvPath)) return;

            // ファイルを全行読み込み
            var lines = File.ReadAllLines(csvPath, System.Text.Encoding.UTF8);
            if (lines.Length <= 1) return;

            // ヘッダー解析（Python側の新しい列名に準拠）
            var header = lines[0].Split(',');
            int idxKey = Array.FindIndex(header, s => s.Equals("Key", StringComparison.OrdinalIgnoreCase));
            int idxRange = Array.FindIndex(header, s => s.Equals("range", StringComparison.OrdinalIgnoreCase));
            int idxEdge = Array.FindIndex(header, s => s.Equals("edge", StringComparison.OrdinalIgnoreCase));
            int idxRisk = Array.FindIndex(header, s => s.Equals("risk", StringComparison.OrdinalIgnoreCase));
            int idxDoCnt = Array.FindIndex(header, s => s.Equals("試行数", StringComparison.OrdinalIgnoreCase));
            int idxMaxL1 = Array.FindIndex(header, s => s.Equals("MaxL1", StringComparison.OrdinalIgnoreCase));
            int idxMaxL2 = Array.FindIndex(header, s => s.Equals("MaxL2", StringComparison.OrdinalIgnoreCase));
            int idxMaxL3 = Array.FindIndex(header, s => s.Equals("MaxL3", StringComparison.OrdinalIgnoreCase));

            // 万が一、日本語ヘッダー（以前の仕様）だった場合のフォールバック
            if (idxEdge == -1) idxEdge = Array.IndexOf(header, "期待値");
            if (idxRisk == -1) idxRisk = Array.IndexOf(header, "負け深刻度");

            // 必須列が見つからない場合は中断
            if (idxKey == -1 || idxEdge == -1 || idxRisk == -1)
            {
                MessageBox.Show("CSVのヘッダー形式が正しくありません。 (Key, edge, risk が必要です)");
                return;
            }

            int loadCount = 0;
            foreach (var line in lines.Skip(1))
            {
                var cols = line.Split(',');
                // インデックスの最大値より列数が少ない場合は不正行として飛ばす
                int maxIdx = Math.Max(idxKey, Math.Max(idxRange, Math.Max(idxEdge, idxRisk)));
                if (cols.Length <= maxIdx) continue;

                string key = cols[idxKey];
                string rawRange = idxRange != -1 ? cols[idxRange] : "Mid";
                string rawEdge = cols[idxEdge];
                string rawRisk = cols[idxRisk];
                string DoCntStr = idxDoCnt != -1 ? cols[idxDoCnt] : "0";
                string MaxL3Str = idxMaxL3 != -1 ? cols[idxMaxL3] : "0";

                if (!int.TryParse(DoCntStr, out int doCnt) || doCnt < 30)
                {
                    // 試行数が30未満のデータはノイズとみなしてスキップ
                    continue;
                }
                // 数値変換（edge と risk を格納）
                if (decimal.TryParse(rawEdge, out decimal edge) && decimal.TryParse(rawRisk, out decimal risk) && int.TryParse(MaxL3Str, out int MaxL3))
                {
                    _data.EdgeLookup[key] = edge;
                    _data.RiskLookup[key] = risk;

                    // Category判定
                    _data.CategoryLookup[key] = rawRange.Contains("High") ? "High系" :
                                               rawRange.Contains("Low") ? "Low系" : "Mid系";
                    _data.MaxL3Lookup[key] = MaxL3; // 追加：MaxL3も保存
                    loadCount++;
                }
            }

            MessageBox.Show($">> {loadCount}件の統計データをロードしました。\n(新・多層リスク解析版)");
        }


        private async void btnStart_Click(object sender, EventArgs e)
        {
            if (!_data.IsContinue)
            {
                _data.IsContinue = true;
                _data.IsRunning = true;
                btnStart.Text = "STOP";
                btnStart.BackColor = Color.IndianRed;
                _isFirstRun = true;
                richTextBox1.AppendText("🚀 自動運転を開始します...\n");

                while (_data.IsContinue)
                {
                    await RunAutoCycle();
                    if (_data.IsContinue) await Task.Delay(1000);
                }
            }
            else
            {
                _data.IsContinue = false;
                _data.IsRunning = false;
                btnStart.Text = "START";
                btnStart.BackColor = Color.LightGreen;
                richTextBox1.AppendText("🛑 停止信号を送信しました。\n");
            }
        }

        // Form1.cs 内
        private void UpdateRankingDisplay()

        {
            // CoreEngineからランキング文字列を取得
            string rankingText = _engine.GetRankingText();

            // UIスレッドで安全に更新
            if (txtResult.InvokeRequired)
            {
                txtResult.Invoke(new Action(() => txtResult.Text = rankingText));
            }
            else
            {
                txtResult.Text = rankingText;
            }
        }

        private void DisplayLabel()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(DisplayLabel));
                return;
            }


            label_h.Text = _data.Overall.High.ToString();
            label_m.Text = _data.Overall.Mid.ToString();
            label_l.Text = _data.Overall.Low.ToString();

            labelL.Text = _data.Idx11.Low.ToString();
            labelR.Text = _data.Idx11.High.ToString();
            label_VP.Text = _data.CurrentTotalVp.ToString("F2") + "/" + _data.Mode.ToString();
            lblMOM .Text = _data.CurrentMomentum.ToString("F4")+"/"+_data.CurrentMomentumSuffix + "/" + _data.Mode1count + "/" + _data.Mode2count;
            lblScore.Text = _data.BestCellScore.ToString("F2") + "/" + _data.BestCellScoreBefore.ToString("F2");
        }
        private void UpdateRiskDisplay(BetSetting s)
        {
            txtHWM.Text = _data.HighWaterMark.ToString("F8");
            txtDrawdown.Text = (_data.CurrentDrawdown).ToString("F8");
            txtRisk.Text = _data.RiskRate.ToString("F2") + "%";

            // --- リスク率による状態管理 ---
            if (_data.RiskRate >= 20m)
            {
                // ★ 20%で完全停止
                _data.IsRunning = false;
                txtRisk.BackColor = Color.Red;
                richTextBox1.SelectionColor = Color.Red;
                richTextBox1.AppendText($"\n🚫 強制少額: リスク率が20%に到達しました ({_data.RiskRate:F2}%)\n");
                Console.Beep(800, 500);
                FlashWindow(this.Handle, true);

                return;
            }
            else if (_data.RiskRate >= 10m)
            {
                // ★ 10%で警告色（オレンジ）
                txtRisk.BackColor = Color.Orange;
                richTextBox1.SelectionColor = Color.Orange;
                richTextBox1.AppendText($"⚠️ 警告: リスク10%超過。次回のベットを最小に制限します。\n");

            }
            else
            {
                // 正常時
                txtRisk.BackColor = SystemColors.Window;
            }

            // --- 利確・損切り判定（既存のまま） ---
            decimal takeProfitLimit = decimal.TryParse(txtTakeProfit.Text, out var tp) ? tp : 0;
            decimal currentProfit = _data.Balance;
            if (takeProfitLimit > 0 && currentProfit >= takeProfitLimit)
            {
                _data.IsRunning = false;
                richTextBox1.AppendText($"\n✨ 利確達成: +{currentProfit:F8}\n");
                Console.Beep(800, 500);
                FlashWindow(this.Handle, true);
            }

            decimal stopLossLimit = decimal.TryParse(txtStopLoss.Text, out var sl) ? sl : 0;
            decimal currentDD = _data.HighWaterMark - _data.Balance;
            if (stopLossLimit > 0 && currentDD >= stopLossLimit)
            {
                _data.IsRunning = false;
                richTextBox1.AppendText($"\n🛑 損切り到達: -{currentDD:F8}\n");
                Console.Beep(800, 500);
                FlashWindow(this.Handle, true);
            }
        }

        private bool _isFirstRun = true; // 初回判定フラグ

        private async Task RunAutoCycle()
        {
            if (!_data.IsRunning || _page == null) return;

            try
            {
                // 1. 【戦前準備】現在の残高などを取得
                var beforeSetting = await _scraper.ReadBetSettingAsync(_page);
                decimal balanceBefore = beforeSetting.Balance;
                _lastCheckedBalance = balanceBefore;

                // 暴発防止の最小ベットセット
                await _scraper.SetBrowserBetAmount(_page, _data.MinBetAmount);

                decimal.TryParse(txtEdgeLimit.Text, out decimal edgeLimit);
                decimal.TryParse(txtRiskLimit.Text, out decimal riskLimit);

                // 2. 【戦略決定】初回でなければ前回の解析に基づきベット
                if (!_isFirstRun)
                {
                    var decision = _strategy.Analyze(edgeLimit, riskLimit);
                    await _scraper.SetBrowserBetAmount(_page, decision.bet);
                    await _scraper.SetBrowserMultiplier(_page, decision.mult);
                    _data.BetValue = decision.bet;
                    await _scraper.SetBrowserTarget(_page, decision.area);
                }
                _isFirstRun = false;

                // 3. 【実行】Rollボタン押し
                await _scraper.ExecuteRollAsync(_page);

                // 4. 【超速ポーリング】データ更新を最優先で監視
                BetResult result = null;
                BetSetting afterSetting = null;
                var startTime = DateTime.Now;

                while (true)
                {
                    afterSetting = await _scraper.ReadBetSettingAsync(_page);
                    result = await _scraper.GetLastBetResultAsync(_page);

                    // 前回の値と比較して更新を検知
                    if ( afterSetting.Balance != _lastCheckedBalance)
                    {
                        result.isWin = (afterSetting.Balance > _lastCheckedBalance);
                        result.Profit = afterSetting.Balance - _lastCheckedBalance;
                        _data.CurrentProfit = result.Profit;
                        _lastCheckedResultValue = result.ResultValue;
                        _lastCheckedBalance = afterSetting.Balance;
                        break; // 更新された！
                    }

                    // タイムアウト判定
                    if ((DateTime.Now - startTime).TotalMinutes >= 3) break;

                    // 待機を500msに短縮（リアルタイム性アップ）
                    await Task.Delay(500);
                    if (!_data.IsRunning) return;
                }

                // 5. 【即時反映】計算より先にUIを更新

                result.BalanceAfter = afterSetting.Balance;

                _data.isWin = result.isWin;
                _data.Balance = afterSetting.Balance;
                _data.CurrentDrawdown = Math.Max(0, _data.HighWaterMark - afterSetting.Balance);
                



                // UIへの反映を最優先で実行
                this.Invoke(new Action(() => {
                    AddLogToGrid(afterSetting, result);
                    UpdateDDDisplay();
                    UpdateRiskDisplay(afterSetting);
                    DisplayLabel();
                }));

                // 6. 【後置処理】重い解析などは表示の後に回す
                var currentSignals = new List<string>();
                _engine.ProcessStatistics(beforeSetting, result, currentSignals);
                _engine.UpdateAreaHistories(result.ResultValue);

                var vmaParams = _engine.GenerateVmaParams(result.ResultValue);


                
                var analysis = _engine.GetEdgeAnalysis(result.ResultValue);

       
                _data.CurrentEdgeResult = analysis;

                UpdateRankingDisplay();

                // ログの末尾へスクロール
                this.Invoke(new Action(() => {
                    richTextBox1.SelectionStart = richTextBox1.Text.Length;
                    richTextBox1.ScrollToCaret();
                }));
            }
            catch (Exception ex)
            {
                richTextBox1.Invoke(new Action(() =>
                    richTextBox1.AppendText($"❌ エラー: {ex.Message}\n")));
                _data.IsContinue = false;
            }
        }

        private void UpdateScraperByUI(object sender, EventArgs e)
        {
            // 1. 選択されているサイト情報の取得（ここを一箇所に絞る）
            var selectedIndex = cmbSites.SelectedIndex;
            if (selectedIndex < 0) return; // 未選択時は何もしない

            var siteInfo = AvailableSites[selectedIndex];

            // 2. プロパティ類の一括上書き（ここが「真」となる）
            _data.CurrentSiteSettings = siteInfo;
            _data.CurrentSiteName = cmbSites.Text;
            _data.CurrentSeries = siteInfo.Series;
            _data.MinBetAmount = siteInfo.MinBet;

            // ゲームタイプの決定（ラジオボタンから）
            _data.CurrentGame = rbUltimate.Checked
                ? AppGlobal.GameType.UltimateDice
                : AppGlobal.GameType.Dice;

            // 3. スクレイパーの生成（タプルを使った共通化スイッチ）
            _scraper = (_data.CurrentSeries, _data.CurrentGame) switch
            {
                (SiteSeries.PickSeries, AppGlobal.GameType.UltimateDice) => new PickUltimateSeriesScraper(_data, _engine),
                (SiteSeries.PickSeries, AppGlobal.GameType.Dice) => new PickSeriesScraper(_data, _engine),

                (SiteSeries.WolfSeries, AppGlobal.GameType.UltimateDice) => new WolfUltimateSeriesScraper(_data, _engine),
                (SiteSeries.WolfSeries, AppGlobal.GameType.Dice) => new WolfSeriesScraper(_data, _engine),

                (SiteSeries.FreeSeries, AppGlobal.GameType.UltimateDice) => new FreeUltimateSeriesScraper(_data, _engine),
                (SiteSeries.FreeSeries, AppGlobal.GameType.Dice) => new FreeSeriesScraper(_data, _engine),


                _ => throw new Exception($"未対応の組み合わせです: {_data.CurrentSeries} / {_data.CurrentGame}")
            };

            System.Diagnostics.Debug.WriteLine($"[Updated] Site: {_data.CurrentSiteName}, Series: {_data.CurrentSeries}, Game: {_data.CurrentGame}");
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            // 下限の入力ボックスに値を入れる
            await _page.Locator("input#dice-value").Nth(0).FillAsync("15");

            // 上限の入力ボックスに値を入れる
            await _page.Locator("input#dice-value").Nth(1).FillAsync("85");
        }
    }




}


;