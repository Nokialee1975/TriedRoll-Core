using Microsoft.Playwright;
using System;
using System.IO.Packaging;
using System.Threading.Tasks;

namespace TriedRoll_Core
{
    // 「: ISiteScraper」を付けるのが最大のポイントです
    public class FreeSeriesScraper : ISiteScraper

    {
        public AppData _data { get; set; }

        private CoreEngine _engine;
        public Action<string> LogHandler { get; set; }

        // ★コンストラクタを追加
        public FreeSeriesScraper(AppData data, CoreEngine engine)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }
        public async Task<BetSetting> ReadBetSettingAsync(IPage page)
        {
            var setting = new BetSetting();
            try
            {
                // クラス名 .user_balance を指定して取得（Timeoutを短く設定）
                // セレクターを ".user_balance" に変更します
                var balanceText = await page.GetByRole(AriaRole.Button, new() { Name = "USDT", Exact = false }).InnerTextAsync();
                setting.RawBalance = balanceText;

                var frame = page.FrameLocator("iframe[src*='dice.html']");

                // 他の項目（倍率やベット額）も同様にクラス名やIDが正しいか確認が必要です
                // もしこれらもタイムアウトするなら、同様に HTML を確認してセレクターを合わせます
                setting.RawMultiplier = await frame.Locator("#payout").InputValueAsync();
                setting.RawBetAmount = await frame.Locator("#bet_amount").InputValueAsync();

                // ★ ターゲット数値 (例: Roll Under 49.5 の "49.5")
                // ここを実際のサイトのセレクター（例: .target_value や #target_amount）に合わせてください
                setting.RawRollTarget = await frame.Locator("#roll_to_win").InputValueAsync();
            }
            catch (Exception ex)
            {
                // 読み取り失敗しても、アプリを落とさずログに逃がす
                LogHandler?.Invoke($"[Scraper] 読み取りスキップ (残高): {ex.Message}");
            }
            return setting;
        }

        // --- 以下、インターフェース(ISiteScraper)に定義があれば残す ---
        // まだISiteScraperに書いていない場合は、一旦コメントアウトするか
        // ISiteScraper側にもこれらを追加してください

        public async Task<decimal> GetBalanceAsync(IPage page)
        {
            var text = await page.GetByRole(AriaRole.Button, new() { Name = "USDT", Exact = false }).InnerTextAsync();
            return decimal.Parse(text.Trim());
        }

        public async Task PlaceBetAsync(IPage page, decimal amount, string target)
        {
            var frame = page.FrameLocator("iframe[src*='dice.html']");
            await frame.Locator("#bet_amount").FillAsync(amount.ToString("F8"));
            await frame.GetByRole(AriaRole.Button, new() { Name = "ROLL DICE" }).ClickAsync();
        }

        public async Task<string> GetLastResultAsync(IPage page)
        {
            var frame = page.FrameLocator("iframe[src*='dice.html']");
            return await frame.Locator(".result_maker span").InnerTextAsync();
        }

        public async Task<bool> ExecuteRollAsync(IPage page)
        {

            // 3. クリック実行
            var frame = page.FrameLocator("iframe[src*='dice.html']");
            await frame.GetByRole(AriaRole.Button, new() { Name = "ROLL DICE" }).ClickAsync();
            return true;
        }

        public async Task<BetResult> GetLastBetResultAsync(IPage page)
        {
            var frame = page.FrameLocator("iframe[src*='dice.html']");
            var resultRaw = await frame.Locator(".result_maker span").InnerTextAsync();
           
            string profitText = await frame.Locator("#win_profit").InputValueAsync(); ;

            decimal profit = decimal.TryParse(profitText, out var p) ? p : 0;


            return new BetResult
            {
                ResultValue = decimal.Parse(resultRaw.Trim()),
                Profit = profit,
                isWin = false  // 利益が出ていれば勝ち
            };
        }

        public async Task SetBrowserMultiplierAsync(IPage page,decimal mult)
        {
            if (page == null) return;

            // 1. iframeを特定し、セレクターを定義
            var frame = page.FrameLocator("iframe[src*='dice.html']");
            // Inspectorの結果に基づき #payout を使用（もしサイト側が #multiplier なら適宜書き換え）
            string selector = "#payout";
            var multiplierInput = frame.Locator(selector);

            // 小数点第2位までの文字列を作成
            string targetStr = mult.ToString("F2");

            try
            {
                for (int i = 1; i <= 3; i++) // 最大3回リトライ
                {
                    // 2. 現在の値をチェック
                    var currentValText = await multiplierInput.InputValueAsync();
                    if (decimal.TryParse(currentValText, out decimal currentMult) &&
                        Math.Round(currentMult, 2) == Math.Round(mult, 2))
                    {
                        return;
                    }

                    // 3. 入力実行
                    await multiplierInput.FocusAsync();
                    await multiplierInput.FillAsync(targetStr);

                    // 確定のためにEnterを送信
                    await multiplierInput.PressAsync("Enter");

                    // 4. 反映されたか検証
                    try
                    {
                        await Microsoft.Playwright.Assertions.Expect(multiplierInput)
                            .ToHaveValueAsync(targetStr, new() { Timeout = 3000 });

                        
                        return; // 成功
                    }
                    catch (Exception)
                    {
                        
                        await Task.Delay(500);
                    }
                }

               
            }
            catch (Exception ex)
            {
               
            }
        }

        public async Task SetBrowserMultiplier(IPage page, decimal mult)
        {
            await Task.Delay(1000);

            if (page == null) return;

            string selector = "#multiplier";
            string targetStr = mult.ToString("F2");

            try
            {
                for (int i = 1; i <= 3; i++) // 最大3回リトライ
                {
                    // 1. 現在の値をチェック
                    var currentValText = await page.Locator(selector).InputValueAsync();
                    if (decimal.TryParse(currentValText, out decimal currentMult) &&
                        Math.Round(currentMult, 2) == Math.Round(mult, 2))
                    {
                        // すでに目標値なら終了
                        return;
                    }

                    // 2. 入力実行
                    // FillAsyncは内部で全選択・削除・入力を一括で行うので、
                    // 手動の Ctrl+A や Backspace よりも高速で確実です
                    await page.Locator(selector).FillAsync(targetStr);

                    // サイトの仕様でEnterが必要な場合のみ実行
                    await page.Keyboard.PressAsync("Enter");

                    // 3. 【重要】反映されたか検証（最大3秒）
                    try
                    {
                        await Microsoft.Playwright.Assertions.Expect(page.Locator(selector))
                            .ToHaveValueAsync(targetStr, new() { Timeout = 3000 });

                        LogHandler?.Invoke($"🔄 倍率を {targetStr} に設定しました。\n");
                        return; // 成功
                    }
                    catch (Exception)
                    {
                        LogHandler?.Invoke($"⚠️ 倍率が反映されませんでした ({i}回目)。再試行します...\n");
                        await Task.Delay(500);
                    }
                }

                LogHandler?.Invoke($"❌ 倍率の設定に失敗しました: {targetStr}\n");
            }
            catch (Exception ex)
            {
                LogHandler?.Invoke($"⚠️ 倍率更新エラー: {ex.Message}\n");
            }
        }

        public async Task SetBrowserTarget(IPage page, string targetMode)
        {
            if (page == null) return;

            // 1. iframeを特定
            var frame = page.FrameLocator("iframe[src*='dice.html']");

            // ラベル（テキスト確認用）と切り替えボタン（クリック用）のロケーター
            var labelLocator = frame.Locator("#roll_to_win_lb");
            // Inspectorの結果に基づき、最初の <i> タグ（切り替えスイッチ）を特定
            var toggleButton = frame.Locator("i").First;

            string goal = targetMode.ToLower().Trim();

            try
            {
                for (int i = 1; i <= 5; i++)
                {
                    // 2. 現在のテキストを取得
                    var rawText = await labelLocator.InnerTextAsync();
                    string currentTextLower = rawText.ToLower();

                    // 3. 判定：目標のモードが含まれているか
                    if (currentTextLower.Contains(goal))
                    {
                        LogHandler?.Invoke($"✅ ターゲット設定完了: [{rawText}]\n");
                        return;
                    }

                    // 4. 一致しない場合は切り替えボタンをクリック
                    LogHandler?.Invoke($"🔄 モード切り替え実行: {rawText} -> {targetMode} ({i}回目)\n");

                    // ラベル自体をクリックして変わらない場合は、toggleButton (iタグ) をクリック
                    await toggleButton.ClickAsync();

                    // 5. 反映を待機
                    try
                    {
                        await Microsoft.Playwright.Assertions.Expect(labelLocator)
                            .ToContainTextAsync(goal, new() { Timeout = 3000, IgnoreCase = true });

                        LogHandler?.Invoke($"✅ 切り替え成功: {targetMode}\n");
                        return;
                    }
                    catch
                    {
                        // 失敗時は次ループへ
                        await Task.Delay(500);
                    }
                }

                  LogHandler?.Invoke($"❌ ターゲット設定に失敗しました: {targetMode}\n");
            }
            catch (Exception ex)
            {
                LogHandler?.Invoke($"⚠️ ターゲット更新エラー: {ex.Message}\n");
            }
        }

        public async Task SetBrowserBetAmount(IPage page, decimal amount)
        {
            if (page == null) return;

            // 1. iframeを特定
            var frame = page.FrameLocator("iframe[src*='dice.html']");
            var betInput = frame.Locator("#bet_amount");

            // 小数点第8位までの文字列を作成
            string targetStr = amount.ToString("F8");

            try
            {
                for (int i = 1; i <= 3; i++) // 最大3回リトライ
                {
                    // 2. 現在の入力値を取得
                    string currentStr = await betInput.InputValueAsync();

                    // 3. すでに目標値なら終了
                    if (decimal.TryParse(currentStr, out decimal currentVal) &&
                        Math.Round(currentVal, 8) == Math.Round(amount, 8))
                    {
                        return;
                    }

                    // 4. 値の入力
                    // 一度フォーカスを当ててからFillすることで、サイト側のバリデーションを走らせやすくします
                    await betInput.FocusAsync();
                    await betInput.FillAsync(targetStr);

                    // 入力を確定させるためにEnterを叩く（サイトの仕様によって必要）
                    await betInput.PressAsync("Enter");

                    // 5. 反映されたか検証
                    try
                    {
                        // Assertions.Expect は Locator を直接渡す
                        await Microsoft.Playwright.Assertions.Expect(betInput)
                            .ToHaveValueAsync(targetStr, new() { Timeout = 2000 });

                        LogHandler?.Invoke($"⌨️ ベット額を {targetStr} に設定しました。\n");
                        return; // 成功
                    }
                    catch (Exception)
                    {
                        LogHandler?.Invoke($"⚠️ ベット額未反映 ({i}回目)。再試行します...\n");
                        await Task.Delay(500);
                    }
                }

                LogHandler?.Invoke($"❌ ベット額の設定失敗: {targetStr}\n");
            }
            catch (Exception ex)
            {
                LogHandler?.Invoke($"⚠️ ベット額更新エラー: {ex.Message}\n");
            }
        }
    

    }
}