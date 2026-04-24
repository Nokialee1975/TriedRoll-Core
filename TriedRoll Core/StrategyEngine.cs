using TriedRoll_Core;

public class StrategyEngine
{
    private AppData _data;
    public StrategyEngine(AppData data) => _data = data;

    public (decimal bet, decimal mult, string area) Analyze(decimal edgeLimit, decimal riskLimit)
    {
        decimal nextBet = _data.MinBetAmount;
        decimal dynamicMult = 2.0m;
        string selectedArea = "Over";

        // --- 1. ベストスコアの選定 ---
        var scores = new Dictionary<string, double>
        {
            { "全体High", _data.Overall.High.Risk > 0 ? (double)(_data.Overall.High.Edge / _data.Overall.High.Risk) : 0 },
            { "全体Low",  _data.Overall.Low.Risk > 0 ? (double)(_data.Overall.Low.Edge / _data.Overall.Low.Risk) : 0 },
            { "Idx11High", _data.Idx11.High.Risk > 0 ? (double)(_data.Idx11.High.Edge / _data.Idx11.High.Risk) : 0 },
            { "Idx11Low",  _data.Idx11.Low.Risk > 0 ? (double)(_data.Idx11.Low.Edge / _data.Idx11.Low.Risk) : 0 },
            { "Idx3High",  _data.Idx3.High.Risk > 0 ? (double)(_data.Idx3.High.Edge / _data.Idx3.High.Risk) : 0 },
            { "Idx3Low",   _data.Idx3.Low.Risk > 0 ? (double)(_data.Idx3.Low.Edge / _data.Idx3.Low.Risk) : 0 }
        };

        var best = scores.OrderByDescending(x => x.Value).First();
        if (_data.IsWin || string.IsNullOrEmpty(_data.ActiveBestKey) || _data.Mode == 3)
        {
            _data.ActiveBestKey = best.Key;
        }

        decimal bestRisk = GetRiskByKey(_data.ActiveBestKey);

        // --- 2. 条件判定ロジック (ここに移植) ---
        bool isAllLowEdge = CheckAllLowEdge(edgeLimit);
        bool isAllHighRisk = CheckAllHighRisk(riskLimit);

        if (isAllLowEdge || isAllHighRisk)
        {
            nextBet = _data.MinBetAmount + _data.MinDd;
            _data.Mode = 3;
        }
        else
        {
            // switch 文のロジックをここに移植
            // (略: 提示された各ケースの計算式をそのまま入れる)
        }

        return (nextBet, dynamicMult, selectedArea);
    }

    private decimal GetRiskByKey(string key) { /* switchでRiskを返す */ return 0; }
    private bool CheckAllLowEdge(decimal limit) { /* 全チェック */ return true; }
    private bool CheckAllHighRisk(decimal limit) { /* 全チェック */ return true; }
}