namespace TriedRoll_Core
{
    public class StrategyEngine
    {
        private AppData _data;
        private CoreEngine _engine;

        // ★コンストラクタを追加
        public StrategyEngine(AppData data, CoreEngine engine)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }

        public (decimal bet, decimal mult, string area) Analyze(decimal edgeLimit, decimal riskLimit)
        {

            UltimateStrategy strategy = new(_data, _engine);

            //IStrategy strategy = _data.CurrentGame switch
            //{
            //    AppGlobal.GameType.UltimateDice => new UltimateStrategy(_data,_engine),
            //    _ => new DiceStrategy(_data,_engine)
            //};

            return strategy.Analyze(edgeLimit, riskLimit);
        }
    }
}