using System;

namespace CricketCreationsRepository.Models
{
    public class ResetCodeRateLimitException : Exception
    {
        public ResetCodeRateLimitException(TimeSpan retryAfter)
            : base("Too many reset code attempts.")
        {
            RetryAfter = retryAfter;
        }

        public TimeSpan RetryAfter { get; }
    }
}
