using Microsoft.AspNetCore.Mvc;
using XauForexSignals.Models;
using XauForexSignals.Services;

namespace XauForexSignals.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IMQL5Service _mql5Service;
        private readonly ITradingStrategyService _tradingStrategy;

        public HomeController(
            ILogger<HomeController> logger,
            IMQL5Service mql5Service,
            ITradingStrategyService tradingStrategy)
        {
            _logger = logger;
            _mql5Service = mql5Service;
            _tradingStrategy = tradingStrategy;
        }

        public IActionResult Index()
        {
            ViewData["Title"] = "XAUUSD Trading Signals Dashboard";
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> GenerateSignal([FromBody] GenerateSignalRequest request)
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

                return Json(new { 
                    success = true, 
                    message = $"Generated {signal.Type} signal with {signal.Confidence:P2} confidence",
                    signal = new {
                        id = signal.Id,
                        type = signal.Type.ToString(),
                        entryPrice = signal.EntryPrice,
                        confidence = signal.Confidence,
                        strategy = signal.Strategy,
                        stopLoss = signal.StopLoss,
                        takeProfit = signal.TakeProfit,
                        description = signal.Description
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating signal");
                return Json(new { success = false, message = "Error generating signal" });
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
                    break;

                default:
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
                    signal.Confidence = Math.Min(signal.Confidence * 1.1, 0.95);
                    break;

                case "breakout_atr":
                    signal.Strategy = "Breakout + ATR Filter";
                    signal.Description = $"Price breakout with ATR volatility filter. {signal.Description}";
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
                    signal.Confidence = Math.Min(signal.Confidence * 0.9, 0.85);
                    break;

                case "fibonacci_price":
                    signal.Strategy = "Fibonacci Retracement + Price Action";
                    signal.Description = $"Fibonacci retracement levels with price action confirmation. {signal.Description}";
                    var fibRange = signal.EntryPrice * 0.02;
                    if (signal.Type == SignalType.Buy)
                    {
                        signal.TakeProfit = signal.EntryPrice + (fibRange * 1.618);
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
                    signal.Confidence = Math.Min(signal.Confidence * 1.15, 0.92);
                    break;
            }

            return signal;
        }

        public IActionResult About()
        {
            ViewData["Title"] = "About XAUUSD Forex Signals";
            return View();
        }

        public IActionResult Contact()
        {
            ViewData["Title"] = "Contact Us";
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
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
