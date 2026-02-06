using System.ComponentModel.DataAnnotations;

namespace OneHour.PulseLimit.Models
{
    /// <summary>
    /// Model representing a client request
    /// </summary>
    public class ClientRequest
    {
        /// <summary>
        /// Unique identifier for the client
        /// </summary>
        [Required(ErrorMessage = "ClientId is required")]
        [StringLength(100, MinimumLength = 1, ErrorMessage = "ClientId must be between 1 and 100 characters")]
        public string ClientId { get; set; }

        /// <summary>
        /// Message content from the client
        /// </summary>
        [Required(ErrorMessage = "Message is required")]
        [StringLength(1000, MinimumLength = 1, ErrorMessage = "Message must be between 1 and 1000 characters")]
        public string Message { get; set; }
    }
}
