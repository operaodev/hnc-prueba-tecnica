using HNCApp.Domain.Contacts;

namespace HNCApp.Domain.Tests.Contacts;

public sealed class EmailAddressTests
{
    [Fact]
    public void Normalizes_email_to_lowercase()
    {
        var email = EmailAddress.Create("  Ana.Perez@Example.COM  ");

        Assert.Equal("ana.perez@example.com", email.Value);
    }

    [Theory]
    [InlineData("sin-arroba")]
    [InlineData("@example.com")]
    [InlineData("ana@")]
    [InlineData("")]
    public void Rejects_invalid_email(string value)
    {
        Assert.Throws<ContactValidationException>(() => EmailAddress.Create(value));
    }
}
