using System;
using System.Net;

namespace CricketCreationsRepository.Models
{
    /// <summary>
    /// Represents a failure to deliver a password reset email.
    /// </summary>
    public class PasswordResetDeliveryException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PasswordResetDeliveryException"/> class.
        /// </summary>
        /// <param name="statusCode">The HTTP status returned by the email provider.</param>
        public PasswordResetDeliveryException(HttpStatusCode statusCode)
            : base($"The password reset email provider rejected the delivery with status {(int)statusCode} ({statusCode}).")
        {
            StatusCode = statusCode;
        }

        /// <summary>
        /// Gets the HTTP status returned by the email provider.
        /// </summary>
        public HttpStatusCode StatusCode { get; }
    }
}
