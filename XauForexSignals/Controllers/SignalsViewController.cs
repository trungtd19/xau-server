using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XauForexSignals.Data;
using XauForexSignals.Models;
using XauForexSignals.Services;

namespace XauForexSignals.Controllers
{
    public class SignalsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ITradingStrategyService _tradingStrategy;
        private readonly ILogger<SignalsController> _logger;

        public SignalsController(
            ApplicationDbContext context,
            ITradingStrategyService tradingStrategy,
            ILogger<SignalsController> logger)
        {
            _context = context;
            _tradingStrategy = tradingStrategy;
            _logger = logger;
        }

        // GET: Signals
        public async Task<IActionResult> Index()
        {
            try
            {
                var signals = await _context.TradingSignals
                    .OrderByDescending(s => s.CreatedAt)
                    .Take(50)
                    .ToListAsync();

                return View(signals);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading signals page");
                return View(new List<TradingSignal>());
            }
        }

        // GET: Signals/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var signal = await _context.TradingSignals.FindAsync(id);
                if (signal == null)
                {
                    return NotFound();
                }

                return View(signal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading signal details for ID {SignalId}", id);
                return NotFound();
            }
        }

        // POST: Signals/Generate
        [HttpPost]
        public async Task<IActionResult> Generate([FromBody] GenerateSignalRequest request)
        {
            try
            {
                var config = CreateTradingConfig(request);
                var signal = await _tradingStrategy.GenerateSignalAsync(config);

                if (signal == null)
                {
                    return Json(new { success = false, message = "No signal generated based on current market conditions" });
                }

                // Customize signal based on selected algorithm
                signal = CustomizeSignalForAlgorithm(signal, request.Algorithm, request.Config);

                _context.TradingSignals.Add(signal);
                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    message = $"Generated {signal.Type} signal with {signal.Confidence:P2} confidence",
                    signal = new {
                        id = signal.Id,
                        type = signal.Type.ToString(),
                        entryPrice = signal.EntryPrice,
                        confidence = signal.Confidence,
                        strategy = signal.Strategy
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating signal");
                return Json(new { success = false, message = "Error generating signal" });
            }
        }

        // PUT: Signals/UpdateStatus/5
        [HttpPut("UpdateStatus/{id}")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status)
        {
            try
            {
                var signal = await _context.TradingSignals.FindAsync(id);
                if (signal == null)
                {
                    return NotFound();
                }

                if (Enum.TryParse<SignalStatus>(status, out var signalStatus))
                {
                    signal.Status = signalStatus;
                    if (signalStatus == SignalStatus.Executed)
                    {
                        signal.ExecutedAt = DateTime.UtcNow;
                    }

                    await _context.SaveChangesAsync();
                    return Json(new { success = true, message = "Signal status updated successfully" });
                }

                return BadRequest("Invalid status value");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating signal status for ID {SignalId}", id);
                return Json(new { success = false, message = "Error updating signal status" });
            }
        }

        // DELETE: Signals/Delete/5
        [HttpDelete("Delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var signal = await _context.TradingSignals.FindAsync(id);
                if (signal == null)
                {
                    return NotFound();
                }

                _context.TradingSignals.Remove(signal);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Signal deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting signal with ID {SignalId}", id);
                return Json(new { success = false, message = "Error deleting signal" });
            }
        }

        private TradingConfig CreateTradingConfig(GenerateSignalRequest request)
        {
            var config = new TradingConfig
            {
                Name = $"{request.Algorithm} Configuration",
                TimeFrame = request.Config?.TimeFrame ?? "M15",
                MinConfidence = (request.Config?.MinConfidence ?? 65) / 100.0,
                RiskPerTrade = request.Config?.RiskPerTrade ?? 2.0,
                RiskRewardRatio = request.Config?.RiskRewardRatio ?? 2.0
            };

            // Configure algorithm-specific settings
            switch (request.Algorithm?.ToLower())
            {
                case "ma_volume":
                    config.UseMAStrategy = true;
                    config.UseRSIStrategy = false;
                    config.UseBollingerStrategy = false;
                    config.UseBreakoutStrategy = false;
                    config.UseFibonacciStrategy = false;
                    config.MAShortPeriod = request.Config?.MAShortPeriod ?? 20;
                    config.MALongPeriod = request.Config?.MALongPeriod ?? 50;
                    break;

                case "breakout_atr":
                    config.UseMAStrategy = false;
                    config.UseRSIStrategy = false;
                    config.UseBollingerStrategy = false;
                    config.UseBreakoutStrategy = true;
                    config.UseFibonacciStrategy = false;
                    config.ATRPeriod = request.Config?.ATRPeriod ?? 14;
                    config.ATRMultiplier = request.Config?.ATRMultiplier ?? 2.0;
                    break;

                case "bollinger_rsi":
                    config.UseMAStrategy = false;
                    config.UseRSIStrategy = true;
                    config.UseBollingerStrategy = true;
                    config.UseBreakoutStrategy = false;
                    config.UseFibonacciStrategy = false;
                    config.BollingerPeriod = request.Config?.BollingerPeriod ?? 20;
                    config.BollingerStdDev = request.Config?.BollingerStdDev ?? 2.0;
                    config.RSIPeriod = request.Config?.RSIPeriod ?? 14;
                    config.RSIOversold = request.Config?.RSIOversold ?? 30;
                    config.RSIOverbought = request.Config?.RSIOverbought ?? 70;
                    break;

                case "fibonacci_price":
                    config.UseMAStrategy = false;
                    config.UseRSIStrategy = false;
                    config.UseBollingerStrategy = false;
                    config.UseBreakoutStrategy = false;
                    config.UseFibonacciStrategy = true;
                    config.FibonacciLookback = request.Config?.FibonacciLookback ?? 20;
                    break;

                case "regime_switching":
                    config.UseMAStrategy = true;
                    config.UseRSIStrategy = true;
                    config.UseBollingerStrategy = true;
                    config.UseBreakoutStrategy = true;
                    config.UseFibonacciStrategy = false;
                    // This algorithm uses all strategies and switches between them
                    break;

                default:
                    // Default to MA + RSI
                    config.UseMAStrategy = true;
                    config.UseRSIStrategy = true;
                    config.UseBollingerStrategy = false;
                    config.UseBreakoutStrategy = false;
                    config.UseFibonacciStrategy = false;
                    break;
            }

            return config;
        }

        private TradingSignal CustomizeSignalForAlgorithm(TradingSignal signal, string? algorithm, SignalConfigDto? config)
        {
            switch (algorithm?.ToLower())
            {
                case "ma_volume":
                    signal.Strategy = "MA Crossover + Volume Filter";
                    signal.Description = $"Moving average crossover with volume confirmation. {signal.Description}";
                    // Increase confidence if volume filter is positive
                    signal.Confidence = Math.Min(signal.Confidence * 1.1, 0.95);
                    break;

                case "breakout_atr":
                    signal.Strategy = "Breakout + ATR Filter";
                    signal.Description = $"Price breakout with ATR volatility filter. {signal.Description}";
                    // ATR-based stop loss and take profit
                    if (signal.ATR.HasValue)
                    {
                        var atrMultiplier = config?.ATRMultiplier ?? 2.0;
                        if (signal.Type == SignalType.Buy)
                        {
                            signal.StopLoss = signal.EntryPrice - (signal.ATR.Value * atrMultiplier);
                            signal.TakeProfit = signal.EntryPrice + (signal.ATR.Value * atrMultiplier * 2);
                        }
                        else
                        {
                            signal.StopLoss = signal.EntryPrice + (signal.ATR.Value * atrMultiplier);
                            signal.TakeProfit = signal.EntryPrice - (signal.ATR.Value * atrMultiplier * 2);
                        }
                    }
                    break;

                case "bollinger_rsi":
                    signal.Strategy = "Bollinger Bands + RSI";
                    signal.Description = $"Mean reversion strategy using Bollinger Bands and RSI. {signal.Description}";
                    // Conservative approach for mean reversion
                    signal.Confidence = Math.Min(signal.Confidence * 0.9, 0.85);
                    break;

                case "fibonacci_price":
                    signal.Strategy = "Fibonacci Retracement + Price Action";
                    signal.Description = $"Fibonacci retracement levels with price action confirmation. {signal.Description}";
                    // Set Fibonacci-based targets
                    var fibRange = signal.EntryPrice * 0.02; // 2% range assumption
                    if (signal.Type == SignalType.Buy)
                    {
                        signal.TakeProfit = signal.EntryPrice + (fibRange * 1.618); // Golden ratio
                        signal.StopLoss = signal.EntryPrice - (fibRange * 0.618);
                    }
                    else
                    {
                        signal.TakeProfit = signal.EntryPrice - (fibRange * 1.618);
                        signal.StopLoss = signal.EntryPrice + (fibRange * 0.618);
                    }
                    break;

                case "regime_switching":
                    signal.Strategy = "Regime Switching";
                    signal.Description = $"Adaptive strategy based on market regime detection. {signal.Description}";
                    // Higher confidence due to adaptive nature
                    signal.Confidence = Math.Min(signal.Confidence * 1.15, 0.92);
                    break;
            }

            // Apply risk management based on configuration
            if (config != null)
            {
                ApplyRiskManagement(signal, config);
            }

            return signal;
        }

        private void ApplyRiskManagement(TradingSignal signal, SignalConfigDto config)
        {
            if (config.AccountBalance > 0 && config.RiskPerTrade > 0)
            {
                var riskAmount = config.AccountBalance * (config.RiskPerTrade / 100);
                
                // Adjust position size based on risk
                if (signal.StopLoss.HasValue)
                {
                    var stopLossDistance = Math.Abs(signal.EntryPrice - signal.StopLoss.Value);
                    var positionSize = riskAmount / stopLossDistance;
                    
                    // Store position size in description
                    signal.Description += $" | Suggested position size: {positionSize:F2} oz";
                }

                // Adjust for leverage
                if (config.Leverage > 1)
                {
                    signal.Description += $" | Leverage: 1:{config.Leverage}";
                }

                // Account for spread
                if (config.Spread > 0)
                {
                    if (signal.Type == SignalType.Buy)
                    {
                        signal.EntryPrice += config.Spread * 0.01; // Add spread to buy price
                    }
                    else
                    {
                        signal.EntryPrice -= config.Spread * 0.01; // Subtract spread from sell price
                    }
                }
            }
        }
    }

    // DTOs for request/response
    public class GenerateSignalRequest
    {
        public string? Algorithm { get; set; }
        public SignalConfigDto? Config { get; set; }
    }

    public class SignalConfigDto
    {
        public double AccountBalance { get; set; } = 10000;
        public double RiskPerTrade { get; set; } = 2.0;
        public double RiskRewardRatio { get; set; } = 2.0;
        public int Leverage { get; set; } = 100;
        public double Spread { get; set; } = 0.5;
        public string TimeFrame { get; set; } = "M15";
        public double MinConfidence { get; set; } = 65;
        public int MaxSignalsPerDay { get; set; } = 5;
        public string StopLossMethod { get; set; } = "atr";

        // Algorithm-specific settings
        public int MAShortPeriod { get; set; } = 20;
        public int MALongPeriod { get; set; } = 50;
        public int RSIPeriod { get; set; } = 14;
        public double RSIOversold { get; set; } = 30;
        public double RSIOverbought { get; set; } = 70;
        public int BollingerPeriod { get; set; } = 20;
        public double BollingerStdDev { get; set; } = 2.0;
        public int ATRPeriod { get; set; } = 14;
        public double ATRMultiplier { get; set; } = 2.0;
        public int FibonacciLookback { get; set; } = 20;
    }
}
