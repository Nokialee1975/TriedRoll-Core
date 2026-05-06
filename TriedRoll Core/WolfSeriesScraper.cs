using Microsoft.Playwright;
using System;
using System.IO.Packaging;
using System.Reflection.Metadata.Ecma335;
using System.Threading.Tasks;

namespace TriedRoll_Core
{
    // 「: ISiteScraper」を付けるのが最大のポイントです
    public class WolfSeriesScraper : ISiteScraper

    {
        public AppData _data { get; set; }

        private CoreEngine _engine;
        public Action<string> LogHandler { get; set; }


        // ★コンストラクタを追加
        public WolfSeriesScraper(AppData data, CoreEngine engine)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }


        public async Task<BetSetting> ReadBetSettingAsync(IPage page)
        {
            if (page == null) return null;
            var setting = new BetSetting();
            try
            {
                await Task.Delay(2000);

                // 1. 残高 (フル桁の正確な数値を data-value 属性から取得)
                var balanceLocator = page.Locator("span.balance__currency--value-big").First;
                // 要素が表示されるまで少し待機（最大5秒）
                await balanceLocator.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
                var balText = await balanceLocator.GetAttributeAsync("data-value") ?? "0";
                setting.RawBalance = balText;

                // 2. ベット額 (name='bet_amount' の input から取得)
                var betInput = page.Locator("input[name='bet_amount']").First;
                var betText = await betInput.GetAttributeAsync("value") ?? "0";
                setting.RawBetAmount = betText;

                // 3. 倍率 (name='payout' の input から取得)
                var mulInput = page.Locator("input[name='payout']").First;
                var mulText = await mulInput.GetAttributeAsync("value") ?? "0";
                setting.RawMultiplier = mulText;

                // 4. ターゲット値 (name='bet_value' の input から取得)
                var targetInput = page.Locator("input[name='bet_value']").First;
                var targetText = await targetInput.GetAttributeAsync("value") ?? "0";
                setting.RawRollTarget = targetText;

                // 5. 現在のモード判定 (label のテキストが 'Roll over' かどうかで判定)
                var modeLabel = page.Locator("label[for='dice-value']").First;
                string modeText = await modeLabel.InnerTextAsync();
                setting.WinMode = modeText.Contains("over", StringComparison.OrdinalIgnoreCase) ? "Over" : "Under";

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
            var balanceLocator = page.Locator("span.balance__currency--value-big").First;
            await balanceLocator.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
            var balText = await balanceLocator.GetAttributeAsync("data-value") ?? "0";
            return decimal.Parse(balText.Trim());
        }

        public async Task PlaceBetAsync(IPage page, decimal amount, string target)
        {
            await Task.Delay(500);
            string amountStr = amount.ToString("F8");
            var selector = "input[name='bet_amount']";
            var input = page.Locator(selector);

            int retryCount = 0;
            while (retryCount < 10) // 無限ループ防止
            {
                try
                {
                    // FillAsyncは既存の値をクリアして入力してくれるので最も安全
                    await input.FillAsync(amountStr);

                    // 入力後に少し待機（サイト側のJS反映待ち）
                    await Task.Delay(200);

                    // 実際の値を取得して検証
                    var actualValue = await input.InputValueAsync();

                    if (actualValue == amountStr)
                    {
                        return; // 成功！
                    }

                    // もし入力された値が期待より大きい場合は、即座にクリアを試みる
                    if (decimal.TryParse(actualValue, out decimal currentVal) && currentVal > amount)
                    {
                        await input.FillAsync("0");
                        Console.WriteLine("⚠️ 異常な数値を検知。リセットしました。");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ 試行 {retryCount}: {ex.Message}");
                }

                retryCount++;
                await Task.Delay(500);
            }

            throw new Exception("ベット額の設定に何度も失敗しました。");
        }

        public async Task<string> GetLastResultAsync(IPage page)
        {
            // 1. 出目 (Roll Value) の取得
            // 画面上部の LastBets エリアから最新の数字を取得
            var lastBetLocator = page.Locator(".lastBet").First;
            await lastBetLocator.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
            string resultRaw = await lastBetLocator.InnerTextAsync();

            // 数字以外を排除してパース
            string cleanResult = System.Text.RegularExpressions.Regex.Replace(resultRaw, @"[^0-9.]", "");
        
               
                return cleanResult;
            
        }

        public async Task<bool> ExecuteRollAsync(IPage page)
        {
            // --- 2. 既存のRoll処理 ---
            var betButton = page.Locator("[data-testid='bet-button']");

            // 信号待ち（ローディングロゴが消えるまで）
            var loader = betButton.Locator(".loading-logo");
            await loader.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 10000 });

            // ボタンの位置まで移動
            await betButton.ScrollIntoViewIfNeededAsync();

            // JavaScriptで確実にクリックを発火
            await page.EvalOnSelectorAsync("[data-testid='bet-button']", "el => el.click()");
            return true;
        }

        public async Task<BetResult> GetLastBetResultAsync(IPage page)
        {
            // 1. 出目 (Roll Value) の取得
            // 画面上部の LastBets エリアから最新の数字を取得
            var lastBetLocator = page.Locator(".lastBet").First;
            await lastBetLocator.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
            string resultRaw = await lastBetLocator.InnerTextAsync();

            // 数字以外を排除してパース
            string cleanResult = System.Text.RegularExpressions.Regex.Replace(resultRaw, @"[^0-9.]", "");


            decimal profit = 0m;


            return new BetResult
            {
                ResultValue = Decimal.Parse(cleanResult),
                Profit = profit,
                isWin = false // 利益が出ていれば勝ち
            };
        }

        public async Task SetBrowserMultiplierAsync(IPage page,decimal multiplier)
        {
            if (page == null) return;

            // 倍率は小数点2桁
            string multiplierText = multiplier.ToString("F2");
            var selector = "input[name='payout']";
            var input = page.Locator(selector);

            int retryCount = 0;
            const int maxRetries = 10;

            while (retryCount < maxRetries)
            {
                try
                {
                    // 1. FillAsyncで値を直接上書き（これが最も確実）
                    await input.FillAsync(multiplierText);

                    // 2. 確定のためにEnterを押す（サイトの仕様に合わせて）
                    await page.Keyboard.PressAsync("Enter");

                    // 3. 反映待ち（短い待機）
                    await Task.Delay(200);

                    // 4. 現在の値を再取得してチェック
                    // GetAttributeAsyncよりもInputValueAsyncの方が「現在の生の値」を取れます
                    var currentVal = await input.InputValueAsync();

                    if (currentVal == multiplierText)
                    {
                        return; // 設定成功、ループを抜ける
                    }

                    Console.WriteLine($"⚠️ 倍率設定が一致しません (期待:{multiplierText} 実際:{currentVal})。再試行します...");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ 倍率設定中にエラー: {ex.Message}");
                }

                retryCount++;
                await Task.Delay(300); // 次の試行まで少し空ける
            }

            throw new Exception($"倍率 {multiplierText} の設定に {maxRetries} 回失敗しました。");
        }

        public async Task SetBrowserMultiplier(IPage page, decimal mult)
        {
            if (page == null) return;

            // 倍率は小数点2桁
            string multiplierText = mult.ToString("F2");
            var selector = "input[name='bet_amount']";
            var input = page.Locator(selector);

            int retryCount = 0;
            const int maxRetries = 10;

            while (retryCount < maxRetries)
            {
                try
                {
                    // 1. FillAsyncで値を直接上書き（これが最も確実）
                    await input.FillAsync(multiplierText);

                    // 2. 確定のためにEnterを押す（サイトの仕様に合わせて）
                    await page.Keyboard.PressAsync("Enter");

                    // 3. 反映待ち（短い待機）
                    await Task.Delay(200);

                    // 4. 現在の値を再取得してチェック
                    // GetAttributeAsyncよりもInputValueAsyncの方が「現在の生の値」を取れます
                    var currentVal = await input.InputValueAsync();

                    if (currentVal == multiplierText)
                    {
                        return; // 設定成功、ループを抜ける
                    }

                    Console.WriteLine($"⚠️ 倍率設定が一致しません (期待:{multiplierText} 実際:{currentVal})。再試行します...");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ 倍率設定中にエラー: {ex.Message}");
                }

                retryCount++;
                await Task.Delay(300); // 次の試行まで少し空ける
            }

            throw new Exception($"倍率 {multiplierText} の設定に {maxRetries} 回失敗しました。");
        }
        public async Task SetBrowserTarget(IPage page, string targetMode)
        {
            if (page == null) return;

            // 2. Over/Under の切り替え
            var modeLabel = page.Locator("label[for='dice-value']");
            string currentModeText = await modeLabel.InnerTextAsync();
            bool isCurrentlyOver = currentModeText.Contains("over", StringComparison.OrdinalIgnoreCase);

            // 狙いのモード(targetMode)と現在の画面表示が食い違っていたらボタンを押す
            if ((targetMode == "Over" && !isCurrentlyOver) || (targetMode == "Under" && isCurrentlyOver))
            {
                // 先ほど見つけた切り替えボタンをクリック
                await page.Locator("[data-testid='dice-switch-direction-button']").ClickAsync();
                // 反映待ちに少しだけ待機
                await Task.Delay(100);
            }
        }

        public async Task SetBrowserBetAmount(IPage page, decimal amount)
        {
            await Task.Delay(500);
            string amountStr = amount.ToString("F8");
            var selector = "input[name='bet_amount']";
            var input = page.Locator(selector);

            int retryCount = 0;
            while (retryCount < 10) // 無限ループ防止
            {
                try
                {
                    // FillAsyncは既存の値をクリアして入力してくれるので最も安全
                    await input.FillAsync(amountStr);

                    // 入力後に少し待機（サイト側のJS反映待ち）
                    await Task.Delay(200);

                    // 実際の値を取得して検証
                    var actualValue = await input.InputValueAsync();

                    if (actualValue == amountStr)
                    {
                        return; // 成功！
                    }

                    // もし入力された値が期待より大きい場合は、即座にクリアを試みる
                    if (decimal.TryParse(actualValue, out decimal currentVal) && currentVal > amount)
                    {
                        await input.FillAsync("0");
                        Console.WriteLine("⚠️ 異常な数値を検知。リセットしました。");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ 試行 {retryCount}: {ex.Message}");
                }

                retryCount++;
                await Task.Delay(500);
            }

            throw new Exception("ベット額の設定に何度も失敗しました。");
        }
    

    }
}