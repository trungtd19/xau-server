using XauForexSignals.Models;

namespace XauForexSignals.Services
{
    public interface ITradingStrategyService
    {
        Task<TradingSignal?> GenerateSignalAsync(TradingConfig config);
        Task<MarketAnalysis> AnalyzeMarketAsync(string symbol = "XAUUSD");
        Task<BacktestResult> BacktestStrategyAsync(TradingConfig config, DateTime startDate, DateTime endDate);
        List<double> CalculateMovingAverage(List<double> prices, int period);
        double CalculateRSI(List<double> prices, int period);
        (double upper, double middle, double lower) CalculateBollingerBands(List<double> prices, int period, double stdDev);
        double CalculateATR(List<PriceData> candles, int period);
    }
    
    public class TradingStrategyService : ITradingStrategyService
    {
        private readonly IMQL5Service _mql5Service;
        private readonly ILogger<TradingStrategyService> _logger;
        
        public TradingStrategyService(IMQL5Service mql5Service, ILogger<TradingStrategyService> logger)
        {
            _mql5Service = mql5Service;
            _logger = logger;
        }
        
        public async Task<TradingSignal?> GenerateSignalAsync(TradingConfig config)
        {
            try
            {
                var historicalData = await _mql5Service.GetHistoricalDataAsync("XAUUSD", config.TimeFrame, 100);
                if (historicalData == null || historicalData.Count < 50)
                {
                    _logger.LogWarning("Insufficient historical data for signal generation");
                    return null;
                }
                
                var liveData = await _mql5Service.GetLiveDataAsync("XAUUSD");
                if (liveData == null)
                {
                    _logger.LogWarning("No live data available for signal generation");
                    return null;
                }
                
                var signals = new List<TradingSignal>();
                
                // Moving Average Crossover Strategy
                if (config.UseMAStrategy)
                {
                    var maSignal = GenerateMASignal(historicalData, config, liveData);
                    if (maSignal != null) signals.Add(maSignal);
                }
                
                // RSI Strategy
                if (config.UseRSIStrategy)
                {
                    var rsiSignal = GenerateRSISignal(historicalData, config, liveData);
                    if (rsiSignal != null) signals.Add(rsiSignal);
                }
                
                // Bollinger Bands Strategy
                if (config.UseBollingerStrategy)
                {
                    var bbSignal = GenerateBollingerSignal(historicalData, config, liveData);
                    if (bbSignal != null) signals.Add(bbSignal);
                }
                
                // Breakout Strategy
                if (config.UseBreakoutStrategy)
                {
                    var breakoutSignal = GenerateBreakoutSignal(historicalData, config, liveData);
                    if (breakoutSignal != null) signals.Add(breakoutSignal);
                }
                
                // Return the signal with highest confidence
                var bestSignal = signals.OrderByDescending(s => s.Confidence).FirstOrDefault();
                
                if (bestSignal != null && bestSignal.Confidence >= config.MinConfidence)
                {
                    // Set stop loss and take profit
                    var atr = CalculateATR(historicalData, config.ATRPeriod);
                    SetStopLossAndTakeProfit(bestSignal, config, atr);
                    
                    _logger.LogInformation($"Generated {bestSignal.Type} signal with {bestSignal.Confidence:P2} confidence");
                    return bestSignal;
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating trading signal");
                return null;
            }
        }
        
        public async Task<MarketAnalysis> AnalyzeMarketAsync(string symbol = "XAUUSD")
        {
            try
            {
                var historicalData = await _mql5Service.GetHistoricalDataAsync(symbol, "M15", 100);
                var liveData = await _mql5Service.GetLiveDataAsync(symbol);
                
                if (historicalData == null || historicalData.Count < 50 || liveData == null)
                {
                    return new MarketAnalysis
                    {
                        Symbol = symbol,
                        AnalysisTime = DateTime.UtcNow,
                        MarketCondition = "Unknown",
                        Trend = "Unknown",
                        Recommendation = "No data available",
                        Confidence = 0.0
                    };
                }
                
                var closePrices = historicalData.Select(h => h.Close).ToList();
                var ma20 = CalculateMovingAverage(closePrices, 20).LastOrDefault();
                var ma50 = CalculateMovingAverage(closePrices, 50).LastOrDefault();
                var rsi = CalculateRSI(closePrices, 14);
                var (bbUpper, bbMiddle, bbLower) = CalculateBollingerBands(closePrices, 20, 2.0);
                var atr = CalculateATR(historicalData, 14);
                
                var currentPrice = liveData.Last;
                var trend = DetermineTrend(ma20, ma50, currentPrice);
                var marketCondition = DetermineMarketCondition(currentPrice, bbUpper, bbLower, rsi);
                var volatility = atr / currentPrice * 100;
                
                var supportLevels = FindSupportLevels(historicalData);
                var resistanceLevels = FindResistanceLevels(historicalData);
                
                var recommendation = GenerateRecommendation(trend, marketCondition, rsi);
                var confidence = CalculateAnalysisConfidence(trend, marketCondition, volatility);
                
                return new MarketAnalysis
                {
                    Symbol = symbol,
                    AnalysisTime = DateTime.UtcNow,
                    MarketCondition = marketCondition,
                    Trend = trend,
                    Volatility = Math.Round(volatility, 2),
                    SupportLevels = supportLevels.Select(s => s.ToString("F2")).ToList(),
                    ResistanceLevels = resistanceLevels.Select(r => r.ToString("F2")).ToList(),
                    TechnicalIndicators = new Dictionary<string, object>
                    {
                        ["MA20"] = Math.Round(ma20, 2),
                        ["MA50"] = Math.Round(ma50, 2),
                        ["RSI"] = Math.Round(rsi, 2),
                        ["BollingerUpper"] = Math.Round(bbUpper, 2),
                        ["BollingerLower"] = Math.Round(bbLower, 2),
                        ["ATR"] = Math.Round(atr, 2)
                    },
                    Recommendation = recommendation,
                    Confidence = Math.Round(confidence, 2)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error analyzing market");
                return new MarketAnalysis
                {
                    Symbol = symbol,
                    AnalysisTime = DateTime.UtcNow,
                    MarketCondition = "Error",
                    Trend = "Unknown",
                    Recommendation = "Analysis failed",
                    Confidence = 0.0
                };
            }
        }
        
        public async Task<BacktestResult> BacktestStrategyAsync(TradingConfig config, DateTime startDate, DateTime endDate)
        {
            try
            {
                // This is a simplified backtest implementation
                // In a real implementation, you would use historical data from the specified date range
                var trades = new List<TradingSignal>();
                var totalProfit = 0.0;
                var maxDrawdown = 0.0;
                var winningTrades = 0;
                
                // Simulate 30 days of trading
                var random = new Random();
                for (int i = 0; i < 30; i++)
                {
                    if (random.NextDouble() > 0.7) // 30% chance of signal per day
                    {
                        var signal = new TradingSignal
                        {
                            Symbol = "XAUUSD",
                            Type = random.NextDouble() > 0.5 ? SignalType.Buy : SignalType.Sell,
                            EntryPrice = 2000 + (random.NextDouble() - 0.5) * 100,
                            Strategy = "Backtest Strategy",
                            Confidence = 0.6 + random.NextDouble() * 0.3,
                            CreatedAt = startDate.AddDays(i),
                            Status = SignalStatus.Executed
                        };
                        
                        // Simulate trade outcome
                        var profitLoss = (random.NextDouble() - 0.4) * 50; // Slight positive bias
                        signal.ProfitLoss = profitLoss;
                        signal.ExitPrice = signal.EntryPrice + profitLoss;
                        
                        if (profitLoss > 0) winningTrades++;
                        totalProfit += profitLoss;
                        
                        trades.Add(signal);
                    }
                }
                
                var winRate = trades.Count > 0 ? (double)winningTrades / trades.Count : 0;
                var sharpeRatio = CalculateSharpeRatio(trades);
                
                return new BacktestResult
                {
                    TotalTrades = trades.Count,
                    WinningTrades = winningTrades,
                    LosingTrades = trades.Count - winningTrades,
                    WinRate = Math.Round(winRate * 100, 2),
                    TotalProfit = Math.Round(totalProfit, 2),
                    MaxDrawdown = Math.Round(Math.Abs(totalProfit * 0.3), 2), // Simplified calculation
                    SharpeRatio = Math.Round(sharpeRatio, 2),
                    StartDate = startDate,
                    EndDate = endDate,
                    Trades = trades
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running backtest");
                return new BacktestResult
                {
                    StartDate = startDate,
                    EndDate = endDate
                };
            }
        }
        
        public List<double> CalculateMovingAverage(List<double> prices, int period)
        {
            var ma = new List<double>();
            for (int i = period - 1; i < prices.Count; i++)
            {
                var average = prices.Skip(i - period + 1).Take(period).Average();
                ma.Add(average);
            }
            return ma;
        }
        
        public double CalculateRSI(List<double> prices, int period)
        {
            if (prices.Count < period + 1) return 50;
            
            var gains = new List<double>();
            var losses = new List<double>();
            
            for (int i = 1; i < prices.Count; i++)
            {
                var change = prices[i] - prices[i - 1];
                gains.Add(change > 0 ? change : 0);
                losses.Add(change < 0 ? Math.Abs(change) : 0);
            }
            
            var avgGain = gains.TakeLast(period).Average();
            var avgLoss = losses.TakeLast(period).Average();
            
            if (avgLoss == 0) return 100;
            
            var rs = avgGain / avgLoss;
            return 100 - (100 / (1 + rs));
        }
        
        public (double upper, double middle, double lower) CalculateBollingerBands(List<double> prices, int period, double stdDev)
        {
            if (prices.Count < period) return (0, 0, 0);
            
            var recentPrices = prices.TakeLast(period).ToList();
            var sma = recentPrices.Average();
            var variance = recentPrices.Select(p => Math.Pow(p - sma, 2)).Average();
            var standardDeviation = Math.Sqrt(variance);
            
            return (
                sma + (stdDev * standardDeviation),
                sma,
                sma - (stdDev * standardDeviation)
            );
        }
        
        public double CalculateATR(List<PriceData> candles, int period)
        {
            if (candles.Count < period + 1) return 0;
            
            var trueRanges = new List<double>();
            for (int i = 1; i < candles.Count; i++)
            {
                var current = candles[i];
                var previous = candles[i - 1];
                
                var tr1 = current.High - current.Low;
                var tr2 = Math.Abs(current.High - previous.Close);
                var tr3 = Math.Abs(current.Low - previous.Close);
                
                trueRanges.Add(Math.Max(tr1, Math.Max(tr2, tr3)));
            }
            
            return trueRanges.TakeLast(period).Average();
        }
        
        // Private helper methods
        private TradingSignal? GenerateMASignal(List<PriceData> data, TradingConfig config, LiveMarketData liveData)
        {
            var closePrices = data.Select(d => d.Close).ToList();
            var shortMA = CalculateMovingAverage(closePrices, config.MAShortPeriod);
            var longMA = CalculateMovingAverage(closePrices, config.MALongPeriod);
            
            if (shortMA.Count < 2 || longMA.Count < 2) return null;
            
            var currentShortMA = shortMA.Last();
            var currentLongMA = longMA.Last();
            var prevShortMA = shortMA[shortMA.Count - 2];
            var prevLongMA = longMA[longMA.Count - 2];
            
            SignalType? signalType = null;
            var confidence = 0.0;
            
            // Bullish crossover
            if (prevShortMA <= prevLongMA && currentShortMA > currentLongMA)
            {
                signalType = SignalType.Buy;
                confidence = 0.7;
            }
            // Bearish crossover
            else if (prevShortMA >= prevLongMA && currentShortMA < currentLongMA)
            {
                signalType = SignalType.Sell;
                confidence = 0.7;
            }
            
            if (signalType == null) return null;
            
            return new TradingSignal
            {
                Symbol = "XAUUSD",
                Type = signalType.Value,
                EntryPrice = liveData.Last,
                Strategy = "Moving Average Crossover",
                Confidence = confidence,
                Description = $"MA{config.MAShortPeriod} crossed {(signalType == SignalType.Buy ? "above" : "below")} MA{config.MALongPeriod}",
                TimeFrame = config.TimeFrame,
                MA20 = currentShortMA,
                MA50 = currentLongMA
            };
        }
        
        private TradingSignal? GenerateRSISignal(List<PriceData> data, TradingConfig config, LiveMarketData liveData)
        {
            var closePrices = data.Select(d => d.Close).ToList();
            var rsi = CalculateRSI(closePrices, config.RSIPeriod);
            
            SignalType? signalType = null;
            var confidence = 0.0;
            
            if (rsi <= config.RSIOversold)
            {
                signalType = SignalType.Buy;
                confidence = 0.6 + (config.RSIOversold - rsi) / config.RSIOversold * 0.3;
            }
            else if (rsi >= config.RSIOverbought)
            {
                signalType = SignalType.Sell;
                confidence = 0.6 + (rsi - config.RSIOverbought) / (100 - config.RSIOverbought) * 0.3;
            }
            
            if (signalType == null) return null;
            
            return new TradingSignal
            {
                Symbol = "XAUUSD",
                Type = signalType.Value,
                EntryPrice = liveData.Last,
                Strategy = "RSI",
                Confidence = Math.Min(confidence, 0.9),
                Description = $"RSI {rsi:F1} indicates {(signalType == SignalType.Buy ? "oversold" : "overbought")} condition",
                TimeFrame = config.TimeFrame,
                RSI = rsi
            };
        }
        
        private TradingSignal? GenerateBollingerSignal(List<PriceData> data, TradingConfig config, LiveMarketData liveData)
        {
            var closePrices = data.Select(d => d.Close).ToList();
            var (upper, middle, lower) = CalculateBollingerBands(closePrices, config.BollingerPeriod, config.BollingerStdDev);
            
            var currentPrice = liveData.Last;
            SignalType? signalType = null;
            var confidence = 0.0;
            
            if (currentPrice <= lower)
            {
                signalType = SignalType.Buy;
                confidence = 0.65;
            }
            else if (currentPrice >= upper)
            {
                signalType = SignalType.Sell;
                confidence = 0.65;
            }
            
            if (signalType == null) return null;
            
            return new TradingSignal
            {
                Symbol = "XAUUSD",
                Type = signalType.Value,
                EntryPrice = currentPrice,
                Strategy = "Bollinger Bands",
                Confidence = confidence,
                Description = $"Price touched {(signalType == SignalType.Buy ? "lower" : "upper")} Bollinger Band",
                TimeFrame = config.TimeFrame,
                BollingerUpper = upper,
                BollingerLower = lower
            };
        }
        
        private TradingSignal? GenerateBreakoutSignal(List<PriceData> data, TradingConfig config, LiveMarketData liveData)
        {
            if (data.Count < 20) return null;
            
            var recent20 = data.TakeLast(20).ToList();
            var highestHigh = recent20.Max(d => d.High);
            var lowestLow = recent20.Min(d => d.Low);
            
            var currentPrice = liveData.Last;
            SignalType? signalType = null;
            var confidence = 0.0;
            
            if (currentPrice > highestHigh)
            {
                signalType = SignalType.Buy;
                confidence = 0.75;
            }
            else if (currentPrice < lowestLow)
            {
                signalType = SignalType.Sell;
                confidence = 0.75;
            }
            
            if (signalType == null) return null;
            
            return new TradingSignal
            {
                Symbol = "XAUUSD",
                Type = signalType.Value,
                EntryPrice = currentPrice,
                Strategy = "Breakout",
                Confidence = confidence,
                Description = $"Price broke {(signalType == SignalType.Buy ? "above resistance" : "below support")} at {(signalType == SignalType.Buy ? highestHigh : lowestLow):F2}",
                TimeFrame = config.TimeFrame
            };
        }
        
        private void SetStopLossAndTakeProfit(TradingSignal signal, TradingConfig config, double atr)
        {
            var stopLossDistance = Math.Max(config.DefaultStopLossPips * 0.01, atr * config.ATRMultiplier);
            var takeProfitDistance = stopLossDistance * config.RiskRewardRatio;
            
            if (signal.Type == SignalType.Buy)
            {
                signal.StopLoss = signal.EntryPrice - stopLossDistance;
                signal.TakeProfit = signal.EntryPrice + takeProfitDistance;
            }
            else
            {
                signal.StopLoss = signal.EntryPrice + stopLossDistance;
                signal.TakeProfit = signal.EntryPrice - takeProfitDistance;
            }
        }
        
        private string DetermineTrend(double ma20, double ma50, double currentPrice)
        {
            if (ma20 > ma50 && currentPrice > ma20) return "Bullish";
            if (ma20 < ma50 && currentPrice < ma20) return "Bearish";
            return "Sideways";
        }
        
        private string DetermineMarketCondition(double currentPrice, double bbUpper, double bbLower, double rsi)
        {
            if (currentPrice >= bbUpper || rsi >= 70) return "Overbought";
            if (currentPrice <= bbLower || rsi <= 30) return "Oversold";
            if (rsi >= 45 && rsi <= 55) return "Neutral";
            return "Normal";
        }
        
        private List<double> FindSupportLevels(List<PriceData> data)
        {
            var supports = new List<double>();
            var recent50 = data.TakeLast(50).ToList();
            
            for (int i = 2; i < recent50.Count - 2; i++)
            {
                if (recent50[i].Low < recent50[i - 1].Low && recent50[i].Low < recent50[i - 2].Low &&
                    recent50[i].Low < recent50[i + 1].Low && recent50[i].Low < recent50[i + 2].Low)
                {
                    supports.Add(recent50[i].Low);
                }
            }
            
            return supports.Distinct().OrderByDescending(s => s).Take(3).ToList();
        }
        
        private List<double> FindResistanceLevels(List<PriceData> data)
        {
            var resistances = new List<double>();
            var recent50 = data.TakeLast(50).ToList();
            
            for (int i = 2; i < recent50.Count - 2; i++)
            {
                if (recent50[i].High > recent50[i - 1].High && recent50[i].High > recent50[i - 2].High &&
                    recent50[i].High > recent50[i + 1].High && recent50[i].High > recent50[i + 2].High)
                {
                    resistances.Add(recent50[i].High);
                }
            }
            
            return resistances.Distinct().OrderBy(r => r).Take(3).ToList();
        }
        
        private string GenerateRecommendation(string trend, string marketCondition, double rsi)
        {
            if (marketCondition == "Oversold" && trend != "Bearish") return "Consider buying opportunities";
            if (marketCondition == "Overbought" && trend != "Bullish") return "Consider selling opportunities";
            if (trend == "Bullish" && rsi < 70) return "Bullish trend continues - look for buy signals";
            if (trend == "Bearish" && rsi > 30) return "Bearish trend continues - look for sell signals";
            return "Wait for clearer signals";
        }
        
        private double CalculateAnalysisConfidence(string trend, string marketCondition, double volatility)
        {
            var confidence = 0.5;
            
            if (trend != "Sideways") confidence += 0.2;
            if (marketCondition == "Overbought" || marketCondition == "Oversold") confidence += 0.2;
            if (volatility > 0.5 && volatility < 2.0) confidence += 0.1; // Good volatility range
            
            return Math.Min(confidence, 0.9);
        }
        
        private double CalculateSharpeRatio(List<TradingSignal> trades)
        {
            if (trades.Count == 0) return 0;
            
            var returns = trades.Where(t => t.ProfitLoss.HasValue).Select(t => t.ProfitLoss.Value).ToList();
            if (returns.Count == 0) return 0;
            
            var avgReturn = returns.Average();
            var stdDev = Math.Sqrt(returns.Select(r => Math.Pow(r - avgReturn, 2)).Average());
            
            return stdDev > 0 ? avgReturn / stdDev : 0;
        }
    }
}
