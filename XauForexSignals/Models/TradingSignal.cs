using System.ComponentModel.DataAnnotations;

namespace XauForexSignals.Models
{
    public class TradingSignal
    {
        public int Id { get; set; }
        
        [Required]
        public string Symbol { get; set; } = "XAUUSD";
        
        [Required]
        public SignalType Type { get; set; }
        
        [Required]
        public double EntryPrice { get; set; }
        
        public double? StopLoss { get; set; }
        
        public double? TakeProfit { get; set; }
        
        [Required]
        public string Strategy { get; set; } = string.Empty;
        
        public double Confidence { get; set; }
        
        public string? Description { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? ExecutedAt { get; set; }
        
        public SignalStatus Status { get; set; } = SignalStatus.Active;
        
        public double? ExitPrice { get; set; }
        
        public double? ProfitLoss { get; set; }
        
        // Technical indicator values at signal time
        public double? RSI { get; set; }
        public double? MA20 { get; set; }
        public double? MA50 { get; set; }
        public double? BollingerUpper { get; set; }
        public double? BollingerLower { get; set; }
        public double? ATR { get; set; }
        
        // Market context
        public string? MarketCondition { get; set; }
        public double? Volume { get; set; }
        public string? TimeFrame { get; set; } = "M15";
    }
    
    public enum SignalType
    {
        Buy,
        Sell,
        Hold
    }
    
    public enum SignalStatus
    {
        Active,
        Executed,
        Cancelled,
        StopLoss,
        TakeProfit,
        Expired
    }
}
