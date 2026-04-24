using Microsoft.Playwright;
using System;
using System.IO.Packaging;
using System.Threading.Tasks;

namespace TriedRoll_Core
{
    // 「: ISiteScraper」を付けるのが最大のポイントです
    public class PickSeriesScraper : ISiteScraper

    {

        public Action<string> LogHandler { get; set; }
        public async Task<BetSetting> ReadBetSettingAsync(IPage page)
        {
            var setting = new BetSetting();
            try
            {
                // クラス名 .user_balance を指定して取得（Timeoutを短く設定）
                // セレクターを ".user_balance" に変更します
                var balanceText = await page.Locator(".user_balance").InnerTextAsync(new() { Timeout = 2000 });
                setting.RawBalance = balanceText;

                // 他の項目（倍率やベット額）も同様にクラス名やIDが正しいか確認が必要です
                // もしこれらもタイムアウトするなら、同様に HTML を確認してセレクターを合わせます
                setting.RawMultiplier = await page.Locator("#multiplier").InputValueAsync(new() { Timeout = 1000 });
                setting.RawBetAmount = await page.Locator("#bet_amount").InputValueAsync(new() { Timeout = 1000 });

                // ★ ターゲット数値 (例: Roll Under 49.5 の "49.5")
                // ここを実際のサイトのセレクター（例: .target_value や #target_amount）に合わせてください
                setting.RawRollTarget = await page.Locator("#roll_to_win").InputValueAsync(new() { Timeout = 1000 });
            }
            catch (Exception ex)
            {
                // 読み取り失敗しても、アプリを落とさずログに逃がす
                Console.WriteLine($"[Scraper] 読み取りスキップ (残高): {ex.Message}");
            }
            return setting;
        }

        // --- 以下、インターフェース(ISiteScraper)に定義があれば残す ---
        // まだISiteScraperに書いていない場合は、一旦コメントアウトするか
        // ISiteScraper側にもこれらを追加してください

        public async Task<decimal> GetBalanceAsync(IPage page)
        {
            var text = await page.Locator(".user_balance").InnerTextAsync();
            return decimal.Parse(text.Trim());
        }

        public async Task PlaceBetAsync(IPage page, decimal amount, string target)
        {
            await page.FillAsync("#bet_amount", amount.ToString("F8"));
            await page.ClickAsync($".bet-button-{target}");
        }

        public async Task<string> GetLastResultAsync(IPage page)
        {
            return await page.Locator(".last-result").InnerTextAsync();
        }

        public async Task<bool> ExecuteRollAsync(IPage page, decimal expectedBet, decimal expectedMult)
        {
            // 1. ブラウザの値を取得
            string browserBetStr = await page.Locator("#bet_amount").InputValueAsync();
            string browserMultiStr = await page.Locator("#multiplier").InputValueAsync();

            // 2. 検証
            if (decimal.TryParse(browserBetStr, out decimal bBet) &&
                decimal.TryParse(browserMultiStr, out decimal bMulti))
            {
                // 許容誤差のチェック（プログラムの計算値とブラウザの入力値がズレていないか）
                if (Math.Abs(bBet - expectedBet) > 0.00000001m || Math.Abs(bMulti - expectedMult) > 0.001m)
                {
                    return false; // 不一致なら実行しない
                }
            }

            // 3. クリック実行
            var rollButton = page.Locator("#roll_dice");
            if (!await rollButton.IsEnabledAsync()) return false;

            await page.EvalOnSelectorAsync("#roll_dice", "el => el.click()");
            return true;
        }

        public async Task<BetResult> GetLastBetResultAsync(IPage page)
        {
            var resultRaw = await page.Locator(".result_maker span").InnerTextAsync();
            var profitElement = await page.QuerySelectorAsync("#win_profit");
            string profitText = await profitElement.GetAttributeAsync("value") ?? "0";

            decimal profit = decimal.TryParse(profitText, out var p) ? p : 0;

            return new BetResult
            {
                ResultValue = decimal.Parse(resultRaw.Trim()),
                Profit = profit,
                isWin = profit > 0 // 利益が出ていれば勝ち
            };
        }

        public async Task SetBrowserMultiplierAsync(IPage page,decimal multiplier)
        {
            if (page == null) return;

            // 例：倍率入力欄のセレクタが "input.multiplier" の場合
            // 実際のサイトのセレクタに合わせて書き換えてください
            await page.FillAsync("input.multiplier", multiplier.ToString());

            // 入力後に確定（Enter）が必要な場合
            await page.PressAsync("input.multiplier", "Enter");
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

            // 1. 比較用のターゲットを小文字に統一 (例: "under")
            string goal = targetMode.ToLower().Trim();

            try
            {
                for (int i = 1; i <= 5; i++)
                {
                    // 2. 現在のテキストを取得し、小文字化
                    var rawText = await page.Locator("#roll_to_win_lb").InnerTextAsync();
                    string currentTextLower = rawText.ToLower();

                    // 3. 判定：今のテキストに目標の文字が含まれているか？
                    // 例: "roll under to win" に "under" が含まれていれば OK
                    if (currentTextLower.Contains(goal))
                    {
                        LogHandler?.Invoke($"✅ 完了：現在の表示 [{rawText}] は目標 [{targetMode}] と一致しました。\n");
                        return;
                    }

                    // 4. 一致しない場合のみ切り替え
                    LogHandler?.Invoke($"🔄 不一致のため切り替え：現在[{rawText}] → 目標[{targetMode}] ({i}回目)\n");

                    // クリック実行
                    await page.Locator("#roll_to_win_lb").ClickAsync();

                    // 5. 書き換わるまで待機（最長3秒、変わった瞬間に次へ進む）
                    try
                    {
                        await Microsoft.Playwright.Assertions.Expect(page.Locator("#roll_to_win_lb"))
                            .ToContainTextAsync(goal, new() { Timeout = 3000, IgnoreCase = true });
                    }
                    catch { /* タイムアウトしても次のループで再判定 */ }
                }
            }
            catch (Exception ex)
            {
                LogHandler?.Invoke($"⚠️ エラー: {ex.Message}\n");
            }
        }

        public async Task SetBrowserBetAmount(IPage page, decimal amount)
        {
            await Task.Delay(1000);

            if (page == null) return;

            // 小数点第8桁までの文字列を作成（サイトの形式に合わせる）
            string targetStr = amount.ToString("F8");

            try
            {
                for (int i = 1; i <= 3; i++) // 最大3回リトライ
                {
                    // 1. 現在の入力値を取得
                    string currentStr = await page.Locator("#bet_amount").InputValueAsync();

                    // 2. すでに目標値なら終了
                    if (decimal.TryParse(currentStr, out decimal currentVal) &&
                        Math.Round(currentVal, 8) == Math.Round(amount, 8))
                    {
                        // 初回で一致していればログは出さず、更新した時だけ出すならここを調整
                        return;
                    }

                    // 3. 値が違う場合は入力実行
                    // FillAsyncの前に一度クリアするか、Focusを入れるとより確実です
                    await page.Locator("#bet_amount").FillAsync(targetStr);

                    // 4. 【重要】入力した値が正しく反映されたか「最速」で待機・検証
                    // サイト側のJSで値が補正される時間を考慮し、Expectで値が一致するまで待つ
                    try
                    {
                        await Microsoft.Playwright.Assertions.Expect(page.Locator("#bet_amount"))
                            .ToHaveValueAsync(targetStr, new() { Timeout = 2000 });

                        LogHandler?.Invoke($"⌨️ ベット額を {targetStr} に設定しました。\n");
                        return; // 成功
                    }
                    catch (Exception)
                    {
                        LogHandler?.Invoke($"⚠️ ベット額が反映されませんでした ({i}回目)。再試行します...\n");
                        await Task.Delay(500); // 反映されない場合は少し待つ
                    }
                }

                LogHandler?.Invoke($"❌ ベット額の設定に失敗しました: {targetStr}\n");
            }
            catch (Exception ex)
            {
                LogHandler?.Invoke($"⚠️ ベット額更新エラー: {ex.Message}\n");
            }
        }
    

    }
}