using System;

namespace TriedRoll_Core
{
    public class StrategyEngine
    {
        private AppData _data;
        public StrategyEngine(AppData data) => _data = data;

        public (decimal bet, decimal mult, string area) Analyze(decimal edgeLimit, decimal riskLimit)
        {
            // CurrentGame の状態を見て、適切な戦略インスタンスを作成する
            IStrategy strategy = _data.CurrentGame switch
            {
                AppGlobal.GameType.UltimateDice => new UltimateStrategy(_data),
                _ => new DiceStrategy(_data) // デフォルトは通常Dice
            };

            // 選択された戦略で計算を実行
            return strategy.Analyze(edgeLimit, riskLimit);
        }
    }
}
