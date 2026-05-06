using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TriedRoll_Core
{
    // カテゴリを数値ではなく名前で管理
    public enum MarketCategory
    {
        High,
        Low,
        Mid,
        Unknown
    }

    public static class AppGlobal
    {
        // 基本設定
        public const decimal DefaultMinBetAmount = 0.0001m;
        public const int RankingWindowSize = 5;
        public const int MaxHistoryCount = 25; // RankingWindowSize * 5


        // UI表示用の定数など
        public const string AppName = "TridRoll Next Generation";


        // DataGridViewの列インデックスを名前で管理（コード中で 0, 1... と書かなくて済む）
        public enum LogColumn
        {
            No = 0,
            Time,
            Balance,
            Mode,
            Multiplier,
            Target,
            BetAmount,
            Result,
            Judgment,
            Split2,
            Split3,
            Split5
        }

        public enum SiteSeries
        {
            PickSeries,   // pol, sol, lite など
            WolfSeries,
            FreeSeries,
            OtherSeries,
        }

        // --- 追加：ゲームの種類 ---
        public enum GameType
        {
            Dice,
            UltimateDice
        }

        // 列名のリスト
        public static readonly string[] LogColumnNames =
        {
            "No", "時刻", "残高", "モード", "倍率", "ターゲット",
            "ベット額", "出目", "判定", "2分割", "3分割", "5分割"
        };


        // サイトごとの設定を保持するクラス
        public class SiteSettings
        {
            public string Domain { get; set; }
            public decimal MinBet { get; set; }
            public SiteSeries Series { get; set; }
            public List<SiteSeries> SupportedSeries { get; set; } = new();
        
        }

        public static readonly SiteSettings[] AvailableSites =
{
    // --- PickSeries ---
    new SiteSettings { Domain = "polpick.io",    MinBet = 0.00001m,     Series = SiteSeries.PickSeries },
    new SiteSettings { Domain = "solpick.io",    MinBet = 0.0000001m,   Series = SiteSeries.PickSeries },
    new SiteSettings { Domain = "dogepick.io",   MinBet = 0.0001m,      Series = SiteSeries.PickSeries },
    new SiteSettings { Domain = "tronpick.io",   MinBet = 0.0001m,      Series = SiteSeries.PickSeries },
    new SiteSettings { Domain = "litepick.io",   MinBet = 0.0000001m,   Series = SiteSeries.PickSeries },
    new SiteSettings { Domain = "usdpick.io",    MinBet = 0.0005m,      Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "bnbpick.io",    MinBet = 0.000001m,    Series = SiteSeries.PickSeries },
    new SiteSettings { Domain = "tonpick.game",  MinBet = 0.001m,       Series = SiteSeries.PickSeries },

    // --- WolfSeries ---
    new SiteSettings { Domain = "wolfbet.com",   MinBet = 0.00000001m,   Series = SiteSeries.WolfSeries },

    // --- FreeSeries (新規追加分) ---
    new SiteSettings { Domain = "freebtcco.in",  MinBet = 0.000000005m, Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freebch.in",    MinBet = 0.0000005m,   Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freearb.in",    MinBet = 0.0004m,      Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freexrp.in",    MinBet = 0.0005m,      Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freesui.in",    MinBet = 0.00005m,     Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freetron.in",   MinBet = 0.0005m,      Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freetrump.in",  MinBet = 0.00003m,     Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freeshib.in",   MinBet = 10.0m,        Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freebnb.in",    MinBet = 0.0000001m,   Series = SiteSeries.FreeSeries },
    new SiteSettings { Domain = "freetoncoin.in", MinBet = 0.0001m,      Series = SiteSeries.FreeSeries }
};

    }
}
