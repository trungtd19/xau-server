using System.ComponentModel.DataAnnotations;

namespace XauForexSignals.Models
{
    public class MarketData
    {
        public int Id { get; set; }
        
        [Required]
        public string Symbol { get; set; } = "XAUUSD";
        
        [Required]
        public DateTime Timestamp { get; set; }
        
        [Required]
        public double Open { get; set; }
        
        [Required]
        public double High { get; set; }
        
        [Required]
        public double Low { get; set; }
        
        [Required]
        public double Close { get; set; }
        
        public double? Volume { get; set; }
        
        public double? Spread { get; set; }
        
        [Required]
        public string TimeFrame { get; set; } = "M15";
        
        // Technical indicators (calculated values)
        public double? SMA20 { get; set; }
        public double? SMA50 { get; set; }
        public double? EMA12 { get; set; }
        public double? EMA26 { get; set; }
        public double? RSI { get; set; }
        public double? MACD { get; set; }
        public double? MACDSignal { get; set; }
        public double? BollingerUpper { get; set; }
        public double? BollingerMiddle { get; set; }
        public double? BollingerLower { get; set; }
        public double? ATR { get; set; }
        public double? StochasticK { get; set; }
        public double? StochasticD { get; set; }
        
        // Support/Resistance levels
        public double? SupportLevel1 { get; set; }
        public double? SupportLevel2 { get; set; }
        public double? ResistanceLevel1 { get; set; }
        public double? ResistanceLevel2 { get; set; }
        
        // Fibonacci levels
        public double? FibRetracement236 { get; set; }
        public double? FibRetracement382 { get; set; }
        public double? FibRetracement500 { get; set; }
        public double? FibRetracement618 { get; set; }
        public double? FibRetracement786 { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
    
    public class LiveMarketData
    {
        public string Symbol { get; set; } = "XAUUSD";
        public double Bid { get; set; }
        public double Ask { get; set; }
        public double Last { get; set; }
        public double Volume { get; set; }
        public double Change { get; set; }
        public double ChangePercent { get; set; }
        public DateTime LastUpdate { get; set; }
        public bool IsMarketOpen { get; set; }
        public string? MarketStatus { get; set; }
    }
}
