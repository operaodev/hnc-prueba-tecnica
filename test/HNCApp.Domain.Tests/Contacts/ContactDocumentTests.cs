using HNCApp.Domain.Contacts;

namespace HNCApp.Domain.Tests.Contacts;

public sealed class ContactDocumentTests
{
    [Fact]
    public void Accepts_valid_dni()
    {
        var document = ContactDocument.Create(DocumentType.Dni, "12345678");

        Assert.Equal(DocumentType.Dni, document.Type);
        Assert.Equal("12345678", document.Number);
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("123456789")]
    [InlineData("1234567A")]
    [InlineData("")]
    public void Rejects_invalid_dni(string number)
    {
        Assert.Throws<ContactValidationException>(() => ContactDocument.Create(DocumentType.Dni, number));
    }

    [Fact]
    public void Normalizes_foreigner_card_to_uppercase()
    {
        var document = ContactDocument.Create(DocumentType.ForeignerCard, "ab1234567");

        Assert.Equal("AB1234567", document.Number);
    }

    [Theory]
    [InlineData("AB123456")]
    [InlineData("AB1234567890123")]
    [InlineData("AB-123456")]
    [InlineData("")]
    public void Rejects_invalid_foreigner_card(string number)
    {
        Assert.Throws<ContactValidationException>(
            () => ContactDocument.Create(DocumentType.ForeignerCard, number));
    }
}
