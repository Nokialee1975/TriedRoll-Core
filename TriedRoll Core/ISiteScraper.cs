using Microsoft.Playwright;
using System.Threading.Tasks;
using System;

namespace TriedRoll_Core
{
    public interface ISiteScraper
    {
        AppData _data { get; set; } // これを追加
        // 読み取り（先ほど追加したもの）
        Task<BetSetting> ReadBetSettingAsync(IPage page);

        // ★ これらを追記（共通ルールとして登録） ★
        Task<decimal> GetBalanceAsync(IPage page);
        Task PlaceBetAsync(IPage page, decimal amount, string target);
        Task<string> GetLastResultAsync(IPage page);

        // 安全にロールを実行し、成功したかどうかを返す
        Task<bool> ExecuteRollAsync(IPage page);

        Task<BetResult> GetLastBetResultAsync(IPage page);

        // ★ これを追加
        Task SetBrowserMultiplierAsync(IPage page,decimal multiplier);

        Task SetBrowserMultiplier(IPage page, decimal multiplier);
        Task SetBrowserTarget(IPage page, string target);
        Task SetBrowserBetAmount(IPage page, decimal amount);

        // ログ出力用の関数を登録するためのプロパティ
        Action<string> LogHandler { get; set; }

    }
}