using System.ComponentModel.DataAnnotations;

namespace XauForexSignals.Models
{
    public class TradingConfig
    {
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public string? Description { get; set; }
        
        // Risk Management
        [Range(0.01, 10.0)]
        public double RiskPerTrade { get; set; } = 2.0; // Percentage of account
        
        [Range(1, 10)]
        public double RiskRewardRatio { get; set; } = 2.0;
        
        [Range(100, 10000)]
        public double MaxDrawdown { get; set; } = 500; // In USD
        
        [Range(10, 1000)]
        public double MinAccountBalance { get; set; } = 100; // In USD
        
        // Strategy Settings
        public bool UseMAStrategy { get; set; } = true;
        public bool UseRSIStrategy { get; set; } = true;
        public bool UseBollingerStrategy { get; set; } = true;
        public bool UseFibonacciStrategy { get; set; } = false;
        public bool UseBreakoutStrategy { get; set; } = true;
        
        // Moving Average Settings
        [Range(5, 200)]
        public int MAShortPeriod { get; set; } = 20;
        
        [Range(20, 500)]
        public int MALongPeriod { get; set; } = 50;
        
        // RSI Settings
        [Range(5, 50)]
        public int RSIPeriod { get; set; } = 14;
        
        [Range(10, 40)]
        public double RSIOversold { get; set; } = 30;
        
        [Range(60, 90)]
        public double RSIOverbought { get; set; } = 70;
        
        // Bollinger Bands Settings
        [Range(10, 50)]
        public int BollingerPeriod { get; set; } = 20;
        
        [Range(1.0, 3.0)]
        public double BollingerStdDev { get; set; } = 2.0;
        
        // ATR Settings
        [Range(5, 50)]
        public int ATRPeriod { get; set; } = 14;
        
        [Range(1.0, 5.0)]
        public double ATRMultiplier { get; set; } = 2.0;
        
        // Fibonacci Settings
        [Range(10, 100)]
        public int FibonacciLookback { get; set; } = 20;
        
        // Time Frame
        [Required]
        public string TimeFrame { get; set; } = "M15";
        
        public string[] AllowedTimeFrames { get; set; } = { "M1", "M5", "M15", "M30", "H1", "H4", "D1" };
        
        // Trading Hours (UTC)
        public TimeSpan TradingStartTime { get; set; } = new TimeSpan(0, 0, 0); // 00:00 UTC
        public TimeSpan TradingEndTime { get; set; } = new TimeSpan(23, 59, 59); // 23:59 UTC
        
        // Days of week trading is allowed
        public bool TradeMon { get; set; } = true;
        public bool TradeTue { get; set; } = true;
        public bool TradeWed { get; set; } = true;
        public bool TradeThu { get; set; } = true;
        public bool TradeFri { get; set; } = true;
        public bool TradeSat { get; set; } = false;
        public bool TradeSun { get; set; } = false;
        
        // Minimum confidence level for signals
        [Range(0.1, 1.0)]
        public double MinConfidence { get; set; } = 0.6;
        
        // Maximum signals per day
        [Range(1, 50)]
        public int MaxSignalsPerDay { get; set; } = 10;
        
        // Stop loss and take profit settings
        [Range(10, 500)]
        public double DefaultStopLossPips { get; set; } = 50;
        
        [Range(10, 1000)]
        public double DefaultTakeProfitPips { get; set; } = 100;
        
        public bool UseTrailingStop { get; set; } = false;
        
        [Range(5, 100)]
        public double TrailingStopPips { get; set; } = 20;
        
        // Notification settings
        public bool EmailNotifications { get; set; } = false;
        public bool WebhookNotifications { get; set; } = false;
        public string? WebhookUrl { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        public bool IsActive { get; set; } = true;
        public bool IsDefault { get; set; } = false;
    }
    
    public class TradingConfigDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public double RiskPerTrade { get; set; } = 2.0;
        public double RiskRewardRatio { get; set; } = 2.0;
        public bool UseMAStrategy { get; set; } = true;
        public bool UseRSIStrategy { get; set; } = true;
        public bool UseBollingerStrategy { get; set; } = true;
        public int MAShortPeriod { get; set; } = 20;
        public int MALongPeriod { get; set; } = 50;
        public int RSIPeriod { get; set; } = 14;
        public double RSIOversold { get; set; } = 30;
        public double RSIOverbought { get; set; } = 70;
        public string TimeFrame { get; set; } = "M15";
        public double MinConfidence { get; set; } = 0.6;
    }
}
