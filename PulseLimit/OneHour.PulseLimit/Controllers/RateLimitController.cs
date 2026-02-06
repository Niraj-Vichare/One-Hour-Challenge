using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using OneHour.PulseLimit.Models;
using System.Collections.Concurrent;

namespace OneHour.PulseLimit.Controllers
{
    [ApiController]
    [Route("/api/[controller]")]
    public class RateLimitController : ControllerBase
    {
        public IMemoryCache _cache;
        private readonly ILogger<RateLimitController> _logger;
        private const string REQUEST_COUNT_PREFIX = "request_count_";
        private const string MESSAGES_PREFIX = "messages_";
        public RateLimitController(IMemoryCache cache,ILogger<RateLimitController> logger)
        {
            _cache = cache;
            _logger = logger;
        }

        #region Request Actions

        /// <summary>
        /// Add a new request/message for a specific client
        /// </summary>
        /// <param name="clientRequest">Client request containing ClientId and Message</param>
        /// <returns>API response with status</returns>
        [HttpPost("request")]
        //[EnableRateLimiting("PerUserSlidingWindow")]
        public async Task<ActionResult<ApiResponseModel>> PostRequest([FromBody] ClientRequest clientRequest)
        {
            try
            {
                // Validate input
                if (string.IsNullOrWhiteSpace(clientRequest?.ClientId) ||
                    string.IsNullOrWhiteSpace(clientRequest?.Message))
                {
                    _logger.LogWarning("Invalid request received - ClientId or Message is null/empty");
                    return BadRequest(new ApiResponseModel
                    {
                        Message = "ClientId and Message are required and cannot be empty.",
                        Status = 400,
                        Success = false
                    });
                }

                // Add message and increment counter
                await AddMessageAsync(clientRequest.ClientId, clientRequest.Message);
                IncrementRequestCount(clientRequest.ClientId);

                _logger.LogInformation("Message added successfully for client: {ClientId}", clientRequest.ClientId);

                return Ok(new ApiResponseModel
                {
                    Message = "Message added successfully.",
                    Status = 200,
                    Success = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing request for client: {ClientId}",
                    clientRequest?.ClientId);

                return StatusCode(500, new ApiResponseModel
                {
                    Message = "An internal error occurred while processing your request.",
                    Status = 500,
                    Success = false
                });
            }
        }

        /// <summary>
        /// Get total number of requests made by a specific client
        /// </summary>
        /// <param name="clientId">The unique client identifier</param>
        /// <returns>Total request count for the client</returns>
        [HttpGet("request/{clientId}")]
        public ActionResult<ApiResponseModel> GetTotalClientRequest(string clientId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(clientId))
                {
                    return BadRequest(new ApiResponseModel
                    {
                        Message = "ClientId cannot be null or empty.",
                        Status = 400,
                        Success = false
                    });
                }

                var cacheKey = $"{REQUEST_COUNT_PREFIX}{clientId}";

                if (!_cache.TryGetValue(cacheKey, out int requestCount))
                {
                    return Ok(new ApiResponseModel
                    {
                        Message = $"No requests found for client '{clientId}'.",
                        Status = 200,
                        Success = true,
                        Data = new { clientId, requestCount = 0 }
                    });
                }

                return Ok(new ApiResponseModel
                {
                    Message = $"Total requests retrieved successfully.",
                    Status = 200,
                    Success = true,
                    Data = new { clientId, requestCount }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving request count for client: {ClientId}", clientId);

                return StatusCode(500, new ApiResponseModel
                {
                    Message = "An internal error occurred while retrieving request count.",
                    Status = 500,
                    Success = false
                });
            }
        }

        #endregion

        #region Metrics Actions


        [HttpGet("metrics/{clientId}")]
        public ActionResult<ApiResponseModel> GetClientMetrics(string clientId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(clientId))
                {
                    return BadRequest(new ApiResponseModel
                    {
                        Message = "ClientId cannot be null or empty.",
                        Status = 400,
                        Success = false
                    });
                }

                var cacheKey = $"{MESSAGES_PREFIX}{clientId}";

                if (!_cache.TryGetValue(cacheKey, out ConcurrentQueue<string> messages))
                {
                    return Ok(new ApiResponseModel
                    {
                        Message = $"No messages found for client '{clientId}'.",
                        Status = 200,
                        Success = true,
                        Data = new { clientId, messages = new List<string>(), count = 0 }
                    });
                }

                var messageList = messages.ToList();

                return Ok(new ApiResponseModel
                {
                    Message = "Messages retrieved successfully.",
                    Status = 200,
                    Success = true,
                    Data = new { clientId, messages = messageList, count = messageList.Count }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving metrics for client: {ClientId}", clientId);

                return StatusCode(500, new ApiResponseModel
                {
                    Message = "An internal error occurred while retrieving metrics.",
                    Status = 500,
                    Success = false
                });
            }
        }

        #endregion

        #region Private Methods

        private async Task AddMessageAsync(string clientId, string msg)
        {
            var cacheKey = $"{MESSAGES_PREFIX}{clientId}";

            var messages = await _cache.GetOrCreateAsync(cacheKey, entry =>
            {
                entry.SlidingExpiration = TimeSpan.FromHours(1);
                entry.SetPriority(CacheItemPriority.Normal);
                return Task.FromResult(new ConcurrentQueue<string>());
            });

            messages.Enqueue($"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} - {msg}");
        }
        private void IncrementRequestCount(string clientId)
        {
            var cacheKey = $"{REQUEST_COUNT_PREFIX}{clientId}";

            _cache.GetOrCreate(cacheKey, entry =>
            {
                entry.SlidingExpiration = TimeSpan.FromHours(1);
                entry.SetPriority(CacheItemPriority.Normal);
                return 0;
            });

            // Increment the counter atomically
            if (_cache.TryGetValue(cacheKey, out int currentCount))
            {
                _cache.Set(cacheKey, currentCount + 1, new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromHours(1),
                    Priority = CacheItemPriority.Normal
                });
            }
        }


        #endregion


    }
}
