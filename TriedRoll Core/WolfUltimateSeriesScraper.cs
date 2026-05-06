using Microsoft.Playwright;
using System;
using System.IO.Packaging;
using System.Reflection.Metadata.Ecma335;
using System.Threading.Tasks;

namespace TriedRoll_Core
{
    // 「: ISiteScraper」を付けるのが最大のポイントです
    public class WolfUltimateSeriesScraper : ISiteScraper

    {
        public AppData _data { get; set; }

        private CoreEngine _engine;
        public Action<string> LogHandler { get; set; }


        // ★コンストラクタを追加
        public WolfUltimateSeriesScraper(AppData data, CoreEngine engine)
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

            if (amount > 15m) return;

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
            await Task.Delay(500);

           

            var betweenModeButton = page.Locator("button[data-testid='dice-rule-button'][data-mode='between']");
            await betweenModeButton.ClickAsync();

            int DDK = (int)(_data.CurrentDrawdown / (_data.Balance * 0.05m))+1;

            // 1. 目標値の取得
            var (low, up) = _engine.GetCellRange(_data.Bestdiv, _data.BestCell);

           // low = low - _data.StreakLose - DDK;if (low < 0m) low = 0m;
           // up = up + _data.StreakLose + DDK ;if (up > 99.99m) up = 99.99m;

            // --- ★ 追加: 既に目標値なら抜けるチェック ---
            string currentLowStr = await page.Locator("input#dice-value").Nth(0).InputValueAsync();
            string currentUpStr = await page.Locator("input#dice-value").Nth(1).InputValueAsync();

            if (decimal.TryParse(currentLowStr, out decimal cLow) && decimal.TryParse(currentUpStr, out decimal cUp))
            {
                // 両方の値が誤差0.1%以内か判定
                bool lowOk = (low == 0) ? (cLow == 0) : (Math.Abs(cLow - low) / low <= 0.01m);
                bool upOk = (up == 0) ? (cUp == 0) : (Math.Abs(cUp - up) / up <= 0.01m);

                if (lowOk && upOk)
                {
                    LogHandler?.Invoke($"✅ 倍率は既に設定済みです ({low:F2} - {up:F2})。入力をスキップします。\n");
                    return;
                }
            }
            // ------------------------------------------

            // 入力用ヘルパー
            async Task<bool> TryInput(int selector, string targetValueStr)
            {
                if (!decimal.TryParse(targetValueStr, out decimal targetVal)) return false;

                for (int i = 1; i <= 3; i++)
                {
                    var loc = page.Locator("input#dice-value").Nth(selector);
                    await loc.ClickAsync();
                    await loc.PressAsync("Control+A");
                    await loc.PressAsync("Backspace");
                    await loc.PressSequentiallyAsync(targetValueStr, new() { Delay = 50 });
                    await page.GetByText("PAYOUT").ClickAsync();

                    string currentStr = await loc.InputValueAsync();
                    if (decimal.TryParse(currentStr, out decimal currentVal))
                    {
                        decimal diff = Math.Abs(currentVal - targetVal);
                        decimal errorRate = targetVal != 0 ? diff / targetVal : diff;
                        if (errorRate <= 0.001m) return true;
                    }
                    await Task.Delay(300);
                }
                return false;
            }

            try
            {
                // ① Upperを一旦退避 (範囲エラー回避)
                await TryInput(1, "95.00");

                // ② Lower本番
                await TryInput(0, low.ToString("F2"));
                // ③ Upper本番
                await TryInput(1, up.ToString("F2"));
            }
            catch (Exception ex)
            {
                LogHandler?.Invoke($"⚠️ 倍率更新エラー: {ex.Message}\n");
            }
        }

        public async Task SetBrowserMultiplier(IPage page, decimal mult)
        {
            if (page == null) return;
            await Task.Delay(500);

            var betweenModeButton = page.Locator("button[data-testid='dice-rule-button'][data-mode='between']");
            await betweenModeButton.ClickAsync();

            int DDK = (int)(_data.CurrentDrawdown / (_data.Balance * 0.05m)) + 1;

            // 1. 目標値の取得
            var (low, up) = _engine.GetCellRange(_data.Bestdiv, _data.BestCell);

            low = low - _data.StreakLose  - DDK ; if (low < 0m) low = 0m;
             up = up + _data.StreakLose + DDK ; if (up > 99.99m) up = 99.99m;

            // --- ★ 追加: 既に目標値なら抜けるチェック ---
            string currentLowStr = await page.Locator("input#dice-value").Nth(0).InputValueAsync();
            string currentUpStr = await page.Locator("input#dice-value").Nth(1).InputValueAsync();

            if (decimal.TryParse(currentLowStr, out decimal cLow) && decimal.TryParse(currentUpStr, out decimal cUp))
            {
                // 両方の値が誤差0.1%以内か判定
                bool lowOk = (low == 0) ? (cLow == 0) : (Math.Abs(cLow - low) / low <= 0.01m);
                bool upOk = (up == 0) ? (cUp == 0) : (Math.Abs(cUp - up) / up <= 0.01m);

                if (lowOk && upOk)
                {
                    LogHandler?.Invoke($"✅ 倍率は既に設定済みです ({low:F2} - {up:F2})。入力をスキップします。\n");
                    return;
                }
            }
            // ------------------------------------------

            // 入力用ヘルパー
            async Task<bool> TryInput(int selector, string targetValueStr)
            {
                if (!decimal.TryParse(targetValueStr, out decimal targetVal)) return false;

                for (int i = 1; i <= 3; i++)
                {
                    var loc = page.Locator("input#dice-value").Nth(selector);
                    await loc.ClickAsync();
                    await loc.PressAsync("Control+A");
                    await loc.PressAsync("Backspace");
                    await loc.PressSequentiallyAsync(targetValueStr, new() { Delay = 50 });
                    await page.GetByText("ROLL BETWEEN").Nth(0).ClickAsync();

                    string currentStr = await loc.InputValueAsync();
                    if (decimal.TryParse(currentStr, out decimal currentVal))
                    {
                        decimal diff = Math.Abs(currentVal - targetVal);
                        decimal errorRate = targetVal != 0 ? diff / targetVal : diff;
                        if (errorRate <= 0.001m) return true;
                    }
                    await Task.Delay(300);
                }
                return false;
            }

            try
            {
                // ① Upperを一旦退避 (範囲エラー回避)
                await TryInput(1, "95.00");

                // ② Lower本番
                await TryInput(0, low.ToString("F2"));
                // ③ Upper本番
                await TryInput(1, up.ToString("F2"));
            }
            catch (Exception ex)
            {
                LogHandler?.Invoke($"⚠️ 倍率更新エラー: {ex.Message}\n");
            }
        }
        public async Task SetBrowserTarget(IPage page, string targetMode)
        {
            return;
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