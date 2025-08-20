using Microsoft.EntityFrameworkCore;
using XauForexSignals.Models;

namespace XauForexSignals.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }
        
        public DbSet<TradingSignal> TradingSignals { get; set; }
        public DbSet<MarketData> MarketData { get; set; }
        public DbSet<TradingConfig> TradingConfigs { get; set; }
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // TradingSignal configuration
            modelBuilder.Entity<TradingSignal>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Symbol).IsRequired().HasMaxLength(10);
                entity.Property(e => e.Strategy).IsRequired().HasMaxLength(50);
                entity.Property(e => e.EntryPrice).HasPrecision(18, 8);
                entity.Property(e => e.StopLoss).HasPrecision(18, 8);
                entity.Property(e => e.TakeProfit).HasPrecision(18, 8);
                entity.Property(e => e.ExitPrice).HasPrecision(18, 8);
                entity.Property(e => e.ProfitLoss).HasPrecision(18, 8);
                entity.Property(e => e.Confidence).HasPrecision(5, 4);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.MarketCondition).HasMaxLength(100);
                entity.Property(e => e.TimeFrame).HasMaxLength(10);
                entity.HasIndex(e => e.Symbol);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => e.Status);
            });
            
            // MarketData configuration
            modelBuilder.Entity<MarketData>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Symbol).IsRequired().HasMaxLength(10);
                entity.Property(e => e.TimeFrame).IsRequired().HasMaxLength(10);
                entity.Property(e => e.Open).HasPrecision(18, 8);
                entity.Property(e => e.High).HasPrecision(18, 8);
                entity.Property(e => e.Low).HasPrecision(18, 8);
                entity.Property(e => e.Close).HasPrecision(18, 8);
                entity.HasIndex(e => new { e.Symbol, e.TimeFrame, e.Timestamp }).IsUnique();
                entity.HasIndex(e => e.Timestamp);
            });
            
            // TradingConfig configuration
            modelBuilder.Entity<TradingConfig>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.TimeFrame).IsRequired().HasMaxLength(10);
                entity.Property(e => e.WebhookUrl).HasMaxLength(500);
                entity.HasIndex(e => e.Name).IsUnique();
                entity.HasIndex(e => e.IsDefault);
            });
            
            // Seed default trading configuration
            modelBuilder.Entity<TradingConfig>().HasData(
                new TradingConfig
                {
                    Id = 1,
                    Name = "Default XAUUSD Strategy",
                    Description = "Default configuration for XAUUSD trading signals",
                    RiskPerTrade = 2.0,
                    RiskRewardRatio = 2.0,
                    UseMAStrategy = true,
                    UseRSIStrategy = true,
                    UseBollingerStrategy = true,
                    UseFibonacciStrategy = false,
                    UseBreakoutStrategy = true,
                    MAShortPeriod = 20,
                    MALongPeriod = 50,
                    RSIPeriod = 14,
                    RSIOversold = 30,
                    RSIOverbought = 70,
                    BollingerPeriod = 20,
                    BollingerStdDev = 2.0,
                    ATRPeriod = 14,
                    ATRMultiplier = 2.0,
                    TimeFrame = "M15",
                    MinConfidence = 0.6,
                    MaxSignalsPerDay = 10,
                    DefaultStopLossPips = 50,
                    DefaultTakeProfitPips = 100,
                    IsActive = true,
                    IsDefault = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            );
        }
    }
}
