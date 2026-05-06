using Microsoft.Playwright;
using System;
using System.IO.Packaging;
using System.Reflection.Metadata.Ecma335;
using System.Threading.Tasks;

namespace TriedRoll_Core
{
    // 「: ISiteScraper」を付けるのが最大のポイントです
    public class FreeUltimateSeriesScraper : ISiteScraper

    {
        public AppData _data { get; set; }

        private CoreEngine _engine;
        public Action<string> LogHandler { get; set; }


        // ★コンストラクタを追加
        public FreeUltimateSeriesScraper(AppData data, CoreEngine engine)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }


        public async Task<BetSetting> ReadBetSettingAsync(IPage page)
        {

            var balanceSelectors = new Dictionary<string, string>
                {
                    { "usdpick.io", "USDT" },
                    { "freebtcco.in", "BTC" },
                    { "freetron.in", "TRX" },
                    { "freetoncoin.in", "TON" }
                    // 登録がないドメインはデフォルトの挙動（空文字など）にする
                };

            string domain = _data.CurrentSiteSettings.Domain; // 動的に取得
            string targetName = "";
            String CulName = "";

            // 辞書にドメインが登録されているかチェック
            if (balanceSelectors.TryGetValue(domain, out var name))
            {
                targetName = name;
            }

            if (!string.IsNullOrEmpty(targetName))
            {
                // キーワードがある場合：GetByRole で取得
               CulName = targetName;
                // ... 数値化処理
            }
            else
            {
                // キーワードがない場合：デフォルトの処理、または何もしない
            }

            var setting = new BetSetting();
            try
            {
                // クラス名 .user_balance を指定して取得（Timeoutを短く設定）
                // セレクターを ".user_balance" に変更します
                var balanceText = await page.GetByRole(AriaRole.Button, new() { Name = CulName, Exact = false }).InnerTextAsync();
                setting.RawBalance = balanceText;

                var frame = page.FrameLocator("iframe[src*='dice.html']");

                // 他の項目（倍率やベット額）も同様にクラス名やIDが正しいか確認が必要です
                // もしこれらもタイムアウトするなら、同様に HTML を確認してセレクターを合わせます
                setting.RawMultiplier = await frame.Locator("#multiplier").InputValueAsync();
                setting.RawBetAmount = await frame.Locator("#bet_amount").InputValueAsync();

                // ★ ターゲット数値 (例: Roll Under 49.5 の "49.5")
                // ここを実際のサイトのセレクター（例: .target_value や #target_amount）に合わせてください
                setting.RawRollTarget = await frame.Locator("#bet_on_label").InnerTextAsync();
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

        public async Task SetBrowserMultiplierAsync(IPage page,decimal multiplier)
        {
            if (page == null) return;
            await Task.Delay(500);
            var frame = page.FrameLocator("iframe[src*='dice.html']");


            int DDK = (int)(_data.CurrentDrawdown / (_data.Balance * 0.05m)) + 1;

            // 1. 目標値の取得
            var (low, up) = _engine.GetCellRange(_data.Bestdiv, _data.BestCell);

            //low = low - _data.StreakLose  - DDK ; if (low < 0m) low = 0m;
           // up = up + _data.StreakLose + DDK ; if (up > 99.99m) up = 99.99m;

            if (up > 96) up = 96;


            // --- ★ 追加: 既に目標値なら抜けるチェック ---
            string currentLowStr = await frame.Locator("#lower_limit").InputValueAsync();
            string currentUpStr = await frame.Locator("#upper_limit").InputValueAsync();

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
            async Task<bool> TryInput(string selector, string targetValueStr)
            {
                if (!decimal.TryParse(targetValueStr, out decimal targetVal)) return false;

                for (int i = 1; i <= 3; i++)
                {
                    var loc = frame.Locator(selector);
                    await loc.ClickAsync();
                    await loc.PressAsync("Control+A");
                    await loc.PressAsync("Backspace");
                    await loc.PressSequentiallyAsync(targetValueStr, new() { Delay = 50 });
                    await frame.GetByText("Low").ClickAsync();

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
                await TryInput("#upper_limit", "95.00");

                // ② Lower本番
                await TryInput("#lower_limit", low.ToString("F2"));

                // ③ Upper本番
                await TryInput("#upper_limit", up.ToString("F2"));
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
            var frame = page.FrameLocator("iframe[src*='dice.html']");

            int DDK = (int)(_data.CurrentDrawdown / (_data.Balance * 0.05m)) + 1;

            // 1. 目標値の取得
            var (low, up) = _engine.GetCellRange(_data.Bestdiv, _data.BestCell);

           low = low - _data.StreakLose - DDK ; if (low < 0m) low = 0m;
           up = up + _data.StreakLose  + DDK ; if (up > 99.99m) up = 99.99m;

            if (up > 96) up = 96;

            // --- ★ 追加: 既に目標値なら抜けるチェック ---
            string currentLowStr = await frame.Locator("#lower_limit").InputValueAsync();
            string currentUpStr = await frame.Locator("#upper_limit").InputValueAsync();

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
            async Task<bool> TryInput(string selector, string targetValueStr)
            {
                if (!decimal.TryParse(targetValueStr, out decimal targetVal)) return false;

                for (int i = 1; i <= 3; i++)
                {
                    var loc = frame.Locator(selector);
                    await loc.ClickAsync();
                    await loc.PressAsync("Control+A");
                    await loc.PressAsync("Backspace");
                    await loc.PressSequentiallyAsync(targetValueStr, new() { Delay = 50 });
                    await frame.GetByText("Low").ClickAsync();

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
                await TryInput("#upper_limit", "95.00");

                // ② Lower本番
                await TryInput("#lower_limit", low.ToString("F2"));

                // ③ Upper本番
                await TryInput("#upper_limit", up.ToString("F2"));
            }
            catch (Exception ex)
            {
                LogHandler?.Invoke($"⚠️ 倍率更新エラー: {ex.Message}\n");
            }
        }
        public async Task SetBrowserTarget(IPage page, string targetMode)
        {
          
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