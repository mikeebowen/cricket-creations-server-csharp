using System.ComponentModel.DataAnnotations;
using CricketCreations.Models;
using Xunit;

namespace CricketCreations.Tests
{
    public class IsValidBase64Tests
    {
        [Theory]
        [InlineData("SGVsbG8=", true)]
        [InlineData("data:image/png;base64,SGVsbG8=", true)]
        [InlineData("!not-base64!", false)]
        [InlineData("SGVsbG8", false)]
        [InlineData("data:image/png;base64,!not-base64!", false)]
        [InlineData(null, true)]
        public void Validation_AcceptsValidInputAndRejectsMalformedInput(string value, bool expectedValid)
        {
            IsValidBase64 attribute = new IsValidBase64();
            ValidationContext context = new ValidationContext(new NewUser());

            ValidationResult result = attribute.GetValidationResult(value, context);

            if (expectedValid)
            {
                Assert.Equal(ValidationResult.Success, result);
            }
            else
            {
                Assert.NotNull(result);
                Assert.Equal("Invalid base64 string", result.ErrorMessage);
            }
        }
    }
}
