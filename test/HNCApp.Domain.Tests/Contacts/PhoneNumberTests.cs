using HNCApp.Domain.Contacts;

namespace HNCApp.Domain.Tests.Contacts;

public sealed class PhoneNumberTests
{
    [Fact]
    public void Accepts_peruvian_mobile()
    {
        var phone = PhoneNumber.Create("+51987654321");

        Assert.Equal("+51987654321", phone.Value);
    }

    [Theory]
    [InlineData("+5198765432")]
    [InlineData("+519876543210")]
    [InlineData("51987654321")]
    [InlineData("+51ABC54321")]
    [InlineData("")]
    public void Rejects_invalid_peruvian_phone(string value)
    {
        Assert.Throws<ContactValidationException>(() => PhoneNumber.Create(value));
    }

    [Theory]
    [InlineData("+12025550123")]
    [InlineData("+441234567890")]
    [InlineData("+123456789012345")]
    public void Accepts_international_phone(string value)
    {
        Assert.Equal(value, PhoneNumber.Create(value).Value);
    }

    [Fact]
    public void Rejects_phone_over_e164_limit()
    {
        Assert.Throws<ContactValidationException>(() => PhoneNumber.Create("+1234567890123456"));
    }
}
