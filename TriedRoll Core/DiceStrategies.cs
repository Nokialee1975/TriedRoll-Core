using System;
using System.Security.Policy;
using TriedRoll_Core;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static TriedRoll_Core.AppGlobal;


namespace TriedRoll_Core
{
    // --- 通常Dice用の戦略 ---
    public class DiceStrategy : IStrategy
    {
        private AppData _data;
        private CoreEngine _engine;

        // ★コンストラクタを追加
        public DiceStrategy(AppData data, CoreEngine engine)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }


        public (decimal bet, decimal mult, string area) Analyze(decimal edgeLimit, decimal riskLimit)
        {
            // --- デバッグ用変数の事前計算 ---
            decimal edge = _data.Idx2.High.Edge;
            decimal risk = _data.Idx2.High.Risk;
            // Riskが0だと計算不能になるため回避
            decimal ratio = (risk != 0) ? (edge / risk) : 0;

            // 条件式の構成要素を個別にログ出し
            System.Diagnostics.Debug.WriteLine($"--- Bet Logic Trace ---");
            System.Diagnostics.Debug.WriteLine($"[Condition] Max3L: {_data.Idx2.High.Max3L:F2} > Hamari: {_data.Idx2.Hamari:F2} -> {(_data.Idx2.High.Max3L > _data.Idx2.Hamari)}");
            System.Diagnostics.Debug.WriteLine($"[Stats] High.Edge: {edge:F4}, High.Risk: {risk:F4}, E/R Ratio: {ratio:F4}");

            decimal nextBet = _data.MinBetAmount;
            decimal dynamicMult = 2.0m;
            string selectedArea = "Over";

            if ((_data.Idx2.High.Max3L < _data.Idx2.Hamari) || ((edge / risk < 2) && (_data.Idx2.High.Max3L > 7)) || (_data.CurrentDrawdown / (_data.HighWaterMark + 0.0000001m) > 0.2m))
            {
                System.Diagnostics.Debug.WriteLine("[Mode] Branch: HIGH Condition Met");

                // 計算過程の可視化
                decimal calcBase = _data.Balance * 0.001m;
                nextBet = calcBase * ratio + _data.Overall.Drawdown * 0.5m;

                System.Diagnostics.Debug.WriteLine($"[Calc] Balance*0.01: {calcBase:F8} * Ratio: {ratio:F4} = {nextBet:F8}");

                if (nextBet < _data.MinBetAmount)
                {
                    System.Diagnostics.Debug.WriteLine($"[Clamp] Result too small. Set to MinBet: {_data.MinBetAmount}");
                    nextBet = _data.MinBetAmount;
                }

                dynamicMult = 2.0m;
                selectedArea = "Over";
                _data.Mode = 0;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[Mode] Branch: ELSE (Condition Not Met)");

                // Drawdownを含めた計算の可視化
                decimal calcBase = _data.Balance * 0.01m;
                Decimal Keisu = 1m; // ここは適切な値に置き換える必要があります
                if (_data.Idx2.High.Max3L > 1) Keisu = _data.Idx2.High.Max3L / 2; // 例: Max3Lが1より大きい場合はそれを係数にするなど
                decimal rawBet = (calcBase * ratio) + _data.Idx2.Drawdown / Keisu;


                nextBet = rawBet;

                System.Diagnostics.Debug.WriteLine($"[Calc] (Base*Ratio): {(calcBase * ratio):F8} + Drawdown: {_data.Idx2.Drawdown:F8} = {nextBet:F8}");

                if (nextBet < _data.MinBetAmount)
                {
                    nextBet = _data.MinBetAmount;
                }

                dynamicMult = 2.0m;
                selectedArea = "Over";
                _data.Mode = 3;
            }

            System.Diagnostics.Debug.WriteLine($"[Final Result] nextBet: {nextBet:F8}, Mode: {_data.Mode}");
            System.Diagnostics.Debug.WriteLine($"-----------------------");


            return (nextBet, dynamicMult, selectedArea);
        }
    }

    // --- UltimateDice用の戦略 ---
    public class UltimateStrategy : IStrategy
    {
        private AppData _data;
        private CoreEngine _engine;

        // ★コンストラクタを追加
        public UltimateStrategy(AppData data, CoreEngine engine)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }

        private void SetBest(BestCellResult c)
        {
            if (c.Best.Div == 0)
            {

            }
            else
            {
                _data.Bestdiv = c.Best.Div;
                _data.BestCell = c.Best.CellIndex;
                _data.BestCellMax3L = (int)c.Best.Max3L;
           
              
            }


        }

        public (decimal bet, decimal mult, string area) Analyze(decimal edgeLimit, decimal riskLimit)
        {
            // 初期設定
            decimal nextBet = _data.MinBetAmount;
            decimal dynamicMult = 11;
            string selectedArea = "inside";

            if (_data.CurrentMomentumSuffix == "_MP" && _data.CurrentMomentumSuffixBefore == "_MP")
            {
                _data.Mode = 1;
                _data.Mode1count += 1;
                _data.Mode2count = 0;

            }
            else if (_data.CurrentMomentumSuffix == "_MM" && _data.CurrentMomentumSuffixBefore != "_MM")
            {
                _data.Mode = 2;
                _data.Mode2count += 1;
                _data.Mode1count = 0;
            }
            else
            {
                _data.Mode = 0;
                _data.Mode2count = 0;
                _data.Mode1count = 0;
            }

            // エンジンから最新の分析結果を取得
            BestCellResult c = _engine.GetBestCellAnalysis();


                SetBest(c);
            

            if (_data.Bestdiv != 0 && _data.RiskRate != 0)
            {
                // ハマリボーナスが高い時はWLcount（攻めの係数）を微増
                if (c.Best.HamariBonus > 90) _data.WLcount += 1;

                // --- リスク管理ロジックの改善 ---

                // A. ベースベットの計算（WLcountに応じて増えるが、残高に対する比率で計算）
                // リスクレートを考慮しつつ、過剰な肥大を防ぐ
                // WLcountが1未満の場合は1として計算に使う
                decimal effectiveWLCount = Math.Max(1.0m, _data.WLcount);

                // 計算式に effectiveWLCount を適用

                decimal baseBet = _data.Balance * 0.03m*(1/(_data.Bestdiv-1));

                if (_data.Bestdiv == 2 && _data.BestCellScore < 500) baseBet = _data.Balance * 0.001m;

                // B. ドローダウン回収の分散化（ここが一番のポイント）
                // CurrentDrawdown / (Bestdiv - 1) だと1回で取り戻そうとするが、
                // * 1.5m や * 2.0m にすることで、数回に分けて回収し、一撃死を防ぐ。
                decimal recoveryAmount = 0m;
                if (_data.Mode1count > 5 || (_data.Bestdiv ==2 && _data.BestCellScore < 500) || _data.BestCellScore < 300)
                { }
                else
                {
                    recoveryAmount = _data.CurrentDrawdown * 0.63m;
                }
                
             

                //recoveryAmount *= (1m / _data.Bestdiv*0.7m); // Bestdivが大きいほど回収額を減らす（リスクに応じて調整）

                // C. ベット額の結合
                nextBet = baseBet + recoveryAmount;


                // E. 少額ドローダウン時のブースト（効率維持）
                // 軽微なドローダウンかつ連敗が少ない時は、少し強気に攻めて回転率を上げる
                if (_data.CurrentDrawdown < _data.Balance * 0.001m && _data.WLcount > -5)
                {
                    nextBet += _data.Balance * 0.0003m * (1m/_data.Bestdiv);
                }
                else
                {
                    nextBet += _data.Balance * 0.00001m * (1m /_data.Bestdiv);
                }



                // F. 絶対制限（資産の2%を1回のベット上限とする - 破綻防止の最終ライン）
                decimal maxSafeBet = _data.Balance * 0.2m;
                if (nextBet > maxSafeBet)
                {
                    nextBet = maxSafeBet;
                }

                // G. 最小ベット保証
                if (nextBet < _data.MinBetAmount)
                {
                    nextBet = _data.MinBetAmount;
                }
            }



            return (nextBet, dynamicMult, selectedArea);
        }
    }
}
