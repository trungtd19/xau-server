namespace XauForexSignals.Models
{
    public class PriceData
    {
        public DateTime Time { get; set; }
        public double Open { get; set; }
        public double High { get; set; }
        public double Low { get; set; }
        public double Close { get; set; }
        public double Volume { get; set; }
    }
    
    public class SignalResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public TradingSignal? Signal { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
    
    public class MarketAnalysis
    {
        public string Symbol { get; set; } = "XAUUSD";
        public DateTime AnalysisTime { get; set; }
        public string MarketCondition { get; set; } = string.Empty;
        public string Trend { get; set; } = string.Empty;
        public double Volatility { get; set; }
        public List<string> SupportLevels { get; set; } = new();
        public List<string> ResistanceLevels { get; set; } = new();
        public Dictionary<string, object> TechnicalIndicators { get; set; } = new();
        public string Recommendation { get; set; } = string.Empty;
        public double Confidence { get; set; }
    }
    
    public class BacktestResult
    {
        public int TotalTrades { get; set; }
        public int WinningTrades { get; set; }
        public int LosingTrades { get; set; }
        public double WinRate { get; set; }
        public double TotalProfit { get; set; }
        public double MaxDrawdown { get; set; }
        public double SharpeRatio { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public List<TradingSignal> Trades { get; set; } = new();
    }
    
    public class MQL5ConnectionStatus
    {
        public bool IsConnected { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
        public DateTime LastUpdate { get; set; }
        public string TerminalInfo { get; set; } = string.Empty;
        public string AccountInfo { get; set; } = string.Empty;
    }
}
