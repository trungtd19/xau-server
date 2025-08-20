using Microsoft.AspNetCore.Mvc;
using XauForexSignals.Services;

namespace XauForexSignals.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MarketController : ControllerBase
    {
        private readonly IMQL5Service _mql5Service;
        private readonly ILogger<MarketController> _logger;

        public MarketController(IMQL5Service mql5Service, ILogger<MarketController> logger)
        {
            _mql5Service = mql5Service;
            _logger = logger;
        }

        [HttpGet("live")]
        public async Task<IActionResult> GetLiveData(string symbol = "XAUUSD")
        {
            try
            {
                var liveData = await _mql5Service.GetLiveDataAsync(symbol);
                if (liveData == null)
                {
                    return NotFound("Live data not available");
                }

                return Ok(liveData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting live market data for {Symbol}", symbol);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("historical")]
        public async Task<IActionResult> GetHistoricalData(
            string symbol = "XAUUSD", 
            string timeframe = "M15", 
            int count = 100)
        {
            try
            {
                var historicalData = await _mql5Service.GetHistoricalDataAsync(symbol, timeframe, count);
                return Ok(historicalData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting historical data for {Symbol}", symbol);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("status")]
        public async Task<IActionResult> GetConnectionStatus()
        {
            try
            {
                var status = await _mql5Service.GetConnectionStatusAsync();
                return Ok(status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting MQL5 connection status");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost("connect")]
        public async Task<IActionResult> Connect()
        {
            try
            {
                var connected = await _mql5Service.ConnectAsync();
                return Ok(new { success = connected, message = connected ? "Connected successfully" : "Connection failed" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to MQL5");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost("disconnect")]
        public async Task<IActionResult> Disconnect()
        {
            try
            {
                await _mql5Service.DisconnectAsync();
                return Ok(new { success = true, message = "Disconnected successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disconnecting from MQL5");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
