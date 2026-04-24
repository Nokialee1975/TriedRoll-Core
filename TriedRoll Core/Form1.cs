using Microsoft.Playwright;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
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



    public void  CoreEngine(AppData data, SiteSeries series)
        {
            _data = data;
            // シリーズに応じて、使う「操作マニュアル」を切り替える
            _scraper = series switch
            {
                SiteSeries.PickSeries => new PickSeriesScraper(),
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

            // --- ここに、全ての「部品」の実体を作るコードをまとめます ---
            _data = new AppData();

            // _scraper の実体を作る（これで null 解消！）
            _scraper = new PickSeriesScraper();

            _scraper.LogHandler = (message) =>
            {
                // ここで「スクレイパーからログが来たら、リッチテキストに書く」という約束を交わす
                this.Invoke(new Action(() => {
                    richTextBox1.AppendText(message);
                }));
            };

            // 他の部品も new し忘れがないかチェックしてください
            _engine = new CoreEngine(_data);
            _strategy = new StrategyEngine(_data);

            SetupDataGridView(); // 起動時に列を作る
            SetupComboBox();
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

            if (cmbSites.Items.Count > 0) cmbSites.SelectedIndex = 0;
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
                // 1. URLの組み立て
                // polpick.io を選んだら https://polpick.io/dice.php にする
                string targetUrl = $"https://{selected}/dice.php";

                if (selected == "usdpick.io")
                {
                    targetUrl = $"https://{selected}/games/dice";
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
                await _page.GotoAsync(targetUrl);
                richTextBox1.AppendText($"🌐 {targetUrl} に接続しました。\n");


                // 4. サイトごとのログ読み込みを実行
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
            string filePath = _data.SelectedLogFileName;
            dgvLogs.Rows.Clear();
            _data.TrialCount = 0;
            _data.AreaHistories.Clear();
            _data.HighWaterMark = 0m; // ★ 読み込み開始前にリセット

            if (!File.Exists(filePath)) return;

            try
            {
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

                            // --- 2. ★ ハイウォーターマークの更新 ---
                            // CSV内の残高が入っているインデックス（例：8番目など）を指定してください
                            if (decimal.TryParse(parts[2], out decimal balanceInLog))
                            {
                                if (balanceInLog > _data.HighWaterMark)
                                {
                                    _data.HighWaterMark = balanceInLog;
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

                if (!int.TryParse(DoCntStr, out int doCnt) || doCnt < 3)
                {
                    // 試行数が3未満のデータはノイズとみなしてスキップ
                    continue;
                }
                // 数値変換（edge と risk を格納）
                if (double.TryParse(rawEdge, out double edge) && double.TryParse(rawRisk, out double risk))
                {
                    _data.EdgeLookup[key] = edge;
                    _data.RiskLookup[key] = risk;

                    // Category判定
                    _data.CategoryLookup[key] = rawRange.Contains("High") ? "High系" :
                                               rawRange.Contains("Low") ? "Low系" : "Mid系";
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

        private void DisplayLabel()
        {             // 全体（High系, Mid系, Low系）
            label_h.Text = _data.Overall.High.ToString();
            label_m.Text = _data.Overall.Mid.ToString();
            label_l.Text = _data.Overall.Low.ToString();

            // Idx11系（旧LL, RR）
            labelL.Text = _data.Idx11.Low.ToString();
            labelR.Text = _data.Idx11.High.ToString();
            label_VP.Text = _data.LastTotalVp.ToString("F2");

            label_VP.Text = _data.LastTotalVp.ToString("F2") + "/" + _data.Mode.ToString();


        }

        private void UpdateRiskDisplay(BetSetting s)
        {
            txtHWM.Text = _data.HighWaterMark.ToString("F8");
            txtDrawdown.Text = (_data.HighWaterMark - s.Balance).ToString("F8");
            txtRisk.Text = s.RiskRate.ToString("F2");

            // --- リスク率による状態管理 ---
            if (s.RiskRate >= 20m)
            {
                // ★ 20%で完全停止
                _data.IsRunning = false;
                txtRisk.BackColor = Color.Red;
                richTextBox1.SelectionColor = Color.Red;
                richTextBox1.AppendText($"\n🚫 強制少額: リスク率が20%に到達しました ({s.RiskRate:F2}%)\n");

                return;
            }
            else if (s.RiskRate >= 10m)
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
            decimal currentProfit = s.Balance - _data.StartBalance;
            if (takeProfitLimit > 0 && currentProfit >= takeProfitLimit)
            {
                _data.IsRunning = false;
                richTextBox1.AppendText($"\n✨ 利確達成: +{currentProfit:F8}\n");
            }

            decimal stopLossLimit = decimal.TryParse(txtStopLoss.Text, out var sl) ? sl : 0;
            decimal currentDD = _data.HighWaterMark - s.Balance;
            if (stopLossLimit > 0 && currentDD >= stopLossLimit)
            {
                _data.IsRunning = false;
                richTextBox1.AppendText($"\n🛑 損切り到達: -{currentDD:F8}\n");
            }
        }


        private async Task RunAutoCycle()
        {
            if (!_data.IsContinue || _page == null) return;

            try
            {
                // 1. 戦前残高の保持と戦略決定
                var beforeSetting = await _scraper.ReadBetSettingAsync(_page);
                decimal balanceBefore = beforeSetting.Balance;

                decimal.TryParse(txtEdgeLimit.Text, out decimal edgeLimit);
                decimal.TryParse(txtRiskLimit.Text, out decimal riskLimit);
                var decision = _strategy.Analyze(edgeLimit, riskLimit);

                // 2. ブラウザ操作
                await _scraper.SetBrowserBetAmount(_page, decision.bet);
                await _scraper.SetBrowserMultiplier(_page, decision.mult);
                await _scraper.SetBrowserTarget(_page, decision.area);

                // 実行時の設定を保持
                beforeSetting.RawBetAmount = decision.bet.ToString();
                beforeSetting.RawMultiplier = decision.mult.ToString();
                beforeSetting.WinMode = decision.area;

                await _page.EvalOnSelectorAsync("#roll_dice", "el => el.click()");

                // 3. 演出待ち
                await Task.Delay(4000);

                // 4. 結果の読み取り
                var afterSetting = await _scraper.ReadBetSettingAsync(_page);
                var result = await _scraper.GetLastBetResultAsync(_page);

                // 勝敗判定
                result.isWin = (afterSetting.Balance > balanceBefore);
                _data.isWin = result.isWin; // AppData側にも反映
                _data.Balance = afterSetting.Balance; // 最新残高を同期

                // --- データの確定と統計更新 ---
                // ここで UpdateStatistics は ProcessStatistics 内部で呼ばれるため、単独で呼ぶ必要はない
                // signalsリストが必要な場合はここで渡す（なければ null または空リスト）
                var currentSignals = new List<string>(); // 必要なら抽出ロジックを入れる
                _engine.ProcessStatistics(beforeSetting, result, currentSignals);

                // --- 次のターンのための解析準備 ---

                // 1. 出目履歴を更新（VMA計算の土台）
                _engine.UpdateAreaHistories(result.ResultValue);

                // 2. 「今回」の全体分散（VP）を算出
                // これが Python コードの df['VP']（最新行）に相当します
                decimal currentTotalVp = _engine.CalculateTotalVarianceP(result.ResultValue);

                // 3. モメンタムの計算
                // 「前回のVP（_data.LastTotalVp）」と「今回のVP」の差分を算出
                // 内部で _data.CurrentMomentum が更新され、判定閾値 0.001 が適用されます
                _engine.CalculateMomentum(currentTotalVp);

                // 4. パラメータ生成（今の出目に基づいたインデックスを取得）
                var vmaParams = _engine.GenerateVmaParams(result.ResultValue);

                // 5. 解析実行
                // キー生成には「今回」のVP値（currentTotalVp）を使用します
                var analysis = _engine.GetEdgeAnalysis(currentTotalVp, result.ResultValue);

                // 6. データの保存
                _data.LastTotalVp = currentTotalVp; // 今回の値を「次回にとっての前回値」として保存
                _data.CurrentEdgeResult = analysis;

                // --- 画面表示 ---
                AddLogToGrid(beforeSetting, result);
                UpdateDDDisplay();
                UpdateRiskDisplay(beforeSetting);
                DisplayLabel();

                richTextBox1.SelectionStart = richTextBox1.Text.Length;
                richTextBox1.ScrollToCaret();
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"❌ エラー: {ex.Message}\n");
                _data.IsContinue = false;
            }
        }
    }




}


