using System;
using TriedRoll_Core;

namespace TriedRoll_Core
{
    public interface IStrategy
    {
        // 戦略計算の共通メソッド
        (decimal bet, decimal mult, string area) Analyze(decimal edgeLimit, decimal riskLimit);
    }
}