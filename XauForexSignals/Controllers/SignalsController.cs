using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XauForexSignals.Data;
using XauForexSignals.Models;
using XauForexSignals.Services;

namespace XauForexSignals.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SignalsController : ControllerBase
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

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TradingSignal>>> GetSignals(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] SignalStatus? status = null,
            [FromQuery] SignalType? type = null)
        {
            try
            {
                var query = _context.TradingSignals.AsQueryable();

                if (status.HasValue)
                    query = query.Where(s => s.Status == status.Value);

                if (type.HasValue)
                    query = query.Where(s => s.Type == type.Value);

                var signals = await query
                    .OrderByDescending(s => s.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return Ok(signals);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving trading signals");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TradingSignal>> GetSignal(int id)
        {
            try
            {
                var signal = await _context.TradingSignals.FindAsync(id);
                if (signal == null)
                    return NotFound();

                return Ok(signal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving trading signal {SignalId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost("generate")]
        public async Task<ActionResult<SignalResponse>> GenerateSignal([FromBody] TradingConfigDto? configDto = null)
        {
            try
            {
                // Get default config or create from DTO
                var config = await GetTradingConfigAsync(configDto);
                
                var signal = await _tradingStrategy.GenerateSignalAsync(config);
                
                if (signal == null)
                {
                    return Ok(new SignalResponse
                    {
                        Success = false,
                        Message = "No trading signal generated based on current market conditions",
                        Timestamp = DateTime.UtcNow
                    });
                }

                // Save signal to database
                _context.TradingSignals.Add(signal);
                await _context.SaveChangesAsync();

                return Ok(new SignalResponse
                {
                    Success = true,
                    Message = $"Generated {signal.Type} signal with {signal.Confidence:P2} confidence",
                    Signal = signal,
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating trading signal");
                return StatusCode(500, new SignalResponse
                {
                    Success = false,
                    Message = "Error generating trading signal",
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        [HttpPut("{id}/status")]
        public async Task<ActionResult<TradingSignal>> UpdateSignalStatus(int id, [FromBody] SignalStatus status)
        {
            try
            {
                var signal = await _context.TradingSignals.FindAsync(id);
                if (signal == null)
                    return NotFound();

                signal.Status = status;
                if (status == SignalStatus.Executed)
                    signal.ExecutedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                return Ok(signal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating signal status for {SignalId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteSignal(int id)
        {
            try
            {
                var signal = await _context.TradingSignals.FindAsync(id);
                if (signal == null)
                    return NotFound();

                _context.TradingSignals.Remove(signal);
                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting signal {SignalId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("stats")]
        public async Task<ActionResult<object>> GetSignalStats()
        {
            try
            {
                var totalSignals = await _context.TradingSignals.CountAsync();
                var activeSignals = await _context.TradingSignals.CountAsync(s => s.Status == SignalStatus.Active);
                var executedSignals = await _context.TradingSignals.CountAsync(s => s.Status == SignalStatus.Executed);
                
                var profitableSignals = await _context.TradingSignals
                    .Where(s => s.ProfitLoss.HasValue && s.ProfitLoss > 0)
                    .CountAsync();
                
                var totalProfit = await _context.TradingSignals
                    .Where(s => s.ProfitLoss.HasValue)
                    .SumAsync(s => s.ProfitLoss.Value);

                var winRate = executedSignals > 0 ? (double)profitableSignals / executedSignals * 100 : 0;

                var recentSignals = await _context.TradingSignals
                    .OrderByDescending(s => s.CreatedAt)
                    .Take(5)
                    .Select(s => new { s.Type, s.Strategy, s.Confidence, s.CreatedAt, s.Status })
                    .ToListAsync();

                return Ok(new
                {
                    TotalSignals = totalSignals,
                    ActiveSignals = activeSignals,
                    ExecutedSignals = executedSignals,
                    WinRate = Math.Round(winRate, 2),
                    TotalProfit = Math.Round(totalProfit, 2),
                    RecentSignals = recentSignals
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving signal statistics");
                return StatusCode(500, "Internal server error");
            }
        }

        private async Task<TradingConfig> GetTradingConfigAsync(TradingConfigDto? configDto)
        {
            if (configDto != null)
            {
                // Create config from DTO
                return new TradingConfig
                {
                    Name = configDto.Name,
                    Description = configDto.Description,
                    RiskPerTrade = configDto.RiskPerTrade,
                    RiskRewardRatio = configDto.RiskRewardRatio,
                    UseMAStrategy = configDto.UseMAStrategy,
                    UseRSIStrategy = configDto.UseRSIStrategy,
                    UseBollingerStrategy = configDto.UseBollingerStrategy,
                    MAShortPeriod = configDto.MAShortPeriod,
                    MALongPeriod = configDto.MALongPeriod,
                    RSIPeriod = configDto.RSIPeriod,
                    RSIOversold = configDto.RSIOversold,
                    RSIOverbought = configDto.RSIOverbought,
                    TimeFrame = configDto.TimeFrame,
                    MinConfidence = configDto.MinConfidence
                };
            }

            // Get default config from database
            var defaultConfig = await _context.TradingConfigs
                .FirstOrDefaultAsync(c => c.IsDefault);

            if (defaultConfig == null)
            {
                // Return hardcoded default if no config in database
                return new TradingConfig
                {
                    Name = "Default Configuration",
                    UseMAStrategy = true,
                    UseRSIStrategy = true,
                    UseBollingerStrategy = true,
                    MAShortPeriod = 20,
                    MALongPeriod = 50,
                    RSIPeriod = 14,
                    RSIOversold = 30,
                    RSIOverbought = 70,
                    TimeFrame = "M15",
                    MinConfidence = 0.6
                };
            }

            return defaultConfig;
        }
    }
}
