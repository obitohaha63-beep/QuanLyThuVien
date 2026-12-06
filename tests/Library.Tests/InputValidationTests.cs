using Library.Core;

namespace Library.Tests;

public sealed class InputValidationTests
{
    [Theory]
    [InlineData("0901234567", true)]
    [InlineData("+84901234567", true)]
    [InlineData("+84 90-123-4567", true)]
    [InlineData("02 1234 5678", true)]
    [InlineData("09012345", false)]
    [InlineData("1234567890", false)]
    [InlineData("09012345678", false)]
    [InlineData("090abc4567", false)]
    public void VietnamesePhoneRequiresACompleteTenDigitNumber(string phone, bool expected)
        => Assert.Equal(expected, new VietnamesePhoneAttribute().IsValid(phone));

    [Fact]
    public void ProfileUpdateRejectsAnEightDigitPhoneAtServiceValidationBoundary()
        => Assert.Throws<BusinessException>(() =>
            InputValidation.EnsureValid(new ProfileUpdateRequest("Bạn đọc", "09012345", "Địa chỉ")));
}
