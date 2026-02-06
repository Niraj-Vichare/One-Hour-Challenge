namespace OneHour.PulseLimit.Models
{
    /// <summary>
    /// Standard API response model for consistent responses across all endpoints
    /// </summary>
    public class ApiResponseModel
    {
        /// <summary>
        /// Indicates whether the operation was successful
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// HTTP status code
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Human-readable message describing the result
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Optional data payload for successful responses
        /// </summary>
        public object? Data { get; set; }

        /// <summary>
        /// Optional error details for debugging (only in development)
        /// </summary>
        public object? Errors { get; set; }

        /// <summary>
        /// Timestamp of the response
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
