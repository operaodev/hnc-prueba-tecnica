using HNCApp.Application.Contacts;

namespace HNCApp.Application.Tests.Contacts;

public sealed class PhoneNumberServiceTests
{
    private readonly PhoneNumberService _service = new();

    [Fact]
    public void Peru_is_first_and_countries_have_dial_codes()
    {
        var first = _service.Countries[0];

        Assert.Equal("PE", first.Region);
        Assert.Equal(51, first.DialCode);
        Assert.Contains(_service.Countries, country => country.Region == "US" && country.DialCode == 1);
        Assert.Contains(_service.Countries, country => country.Region == "AR" && country.DialCode == 54);
    }

    [Theory]
    [InlineData("987654321", "+51987654321")]
    [InlineData("+51 987 654 321", "+51987654321")]
    [InlineData("(51) 987-654-321", "+51987654321")]
    public void Normalizes_peruvian_numbers(string input, string expected)
    {
        Assert.True(_service.TryNormalize("PE", input, out var e164, out var error), error);
        Assert.Equal(expected, e164);
    }

    [Theory]
    [InlineData("US", "6502530000", "+16502530000")]
    [InlineData("ES", "612345678", "+34612345678")]
    [InlineData("AR", "91123456789", "+5491123456789")]
    public void Normalizes_international_numbers(string region, string input, string expected)
    {
        Assert.True(_service.TryNormalize(region, input, out var e164, out var error), error);
        Assert.Equal(expected, e164);
    }

    [Fact]
    public void Split_recovers_region_and_national_number()
    {
        Assert.Equal(("PE", "987654321"), _service.Split("+51987654321"));
        Assert.Equal(("US", "6502530000"), _service.Split("+16502530000"));
    }

    [Theory]
    [InlineData("PE", "912 345 678")]
    [InlineData("US", "(201) 555-0123")]
    [InlineData("ES", "612 34 56 78")]
    public void Placeholder_uses_a_real_example_number_for_the_country(string region, string expected)
    {
        Assert.Equal(expected, _service.GetNationalPlaceholder(region));
    }

    [Theory]
    [InlineData("PE", "123")]
    [InlineData("PE", "9876543210")]
    [InlineData("US", "123")]
    public void Rejects_invalid_numbers(string region, string input)
    {
        Assert.False(_service.TryNormalize(region, input, out _, out var error));
        Assert.NotNull(error);
        Assert.Contains("válido", error);
    }
}
