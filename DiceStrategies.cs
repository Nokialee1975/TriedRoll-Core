using System;
using TriedRoll_Core;

namespace TriedRoll_Core
{
    // --- 通常Dice用の戦略 ---
    public class DiceStrategy : IStrategy
    {
        private AppData _data;
        public DiceStrategy(AppData data) => _data = data;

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
        public UltimateStrategy(AppData data) => _data = data;

        public (decimal bet, decimal mult, string area) Analyze(decimal edgeLimit, decimal riskLimit)
        {
            // ここにUltimate特有の「11分割ロジック」などを書く
            // 今は一旦、最小ベットで動くようにしておきます
            decimal nextBet = _data.MinBetAmount;
            decimal dynamicMult = 11.0m;
            string selectedArea = "Under";

            // 1. AppDataから現在の狙い目（Div, Cell）を取得して範囲を計算
            // ※AppDataにこのメソッドを移している場合
            var range = _data.GetCellRange(_data.CurrentDiv, _data.CurrentCell);

            // 2. ベット額の決定ロジック
            // ここはとりあえず通常版のロジックを参考にしつつ、Ultimate用に調整
            decimal nextBet = _data.MinBetAmount;

            // 例：ドローダウンが激しい時は抑える、などの判定
            if (_data.CurrentDrawdown > _data.Balance * 0.1m)
            {
                nextBet = _data.MinBetAmount;
            }

            // 3. Ultimate用の戻り値
            // area には "Under" または "Over" を入れ、
            // mult にはターゲット数値（range.Upper など）を入れるのが実用的です
            decimal targetValue = range.Upper;

            // areaに情報を詰め込んで、後でスクレイパーで解析する手法
            string areaCommand = $"Under:{targetValue:F2}";

            return (nextBet, 11.0m, areaCommand);

            return (nextBet, dynamicMult, selectedArea);
        }
    }
}
