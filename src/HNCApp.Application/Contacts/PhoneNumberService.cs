using System.Globalization;
using PhoneNumbers;

namespace HNCApp.Application.Contacts;

public sealed class PhoneNumberService
{
    public const string DefaultRegion = "PE";

    private static readonly PhoneNumberUtil Util = PhoneNumberUtil.GetInstance();

    public PhoneNumberService()
    {
        var countries = Util.GetSupportedRegions()
            .Select(region => new PhoneCountry(
                region,
                GetName(region),
                Util.GetCountryCodeForRegion(region)))
            .OrderBy(country => country.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var peruIndex = countries.FindIndex(country => country.Region == DefaultRegion);
        if (peruIndex > 0)
        {
            var peru = countries[peruIndex];
            countries.RemoveAt(peruIndex);
            countries.Insert(0, peru);
        }

        Countries = countries;
    }

    public IReadOnlyList<PhoneCountry> Countries { get; }

    public bool TryNormalize(
        string region,
        string input,
        out string e164,
        out string? error)
    {
        e164 = string.Empty;
        error = null;

        try
        {
            var parsed = Util.Parse(input, region);

            if (!Util.IsValidNumber(parsed))
            {
                error = $"El teléfono no es válido para {GetName(region)}.";
                return false;
            }

            e164 = Util.Format(parsed, PhoneNumberFormat.E164);

            if (e164.Length is < 8 or > 16)
            {
                error = $"El teléfono no es válido para {GetName(region)}.";
                return false;
            }

            // El dominio exige +51 + 9 dígitos para Perú.
            if (region == DefaultRegion && e164.Length != 12)
            {
                error = "Para Perú ingresá un celular de 9 dígitos.";
                return false;
            }

            return true;
        }
        catch (NumberParseException)
        {
            error = $"El teléfono no es válido para {GetName(region)}.";
            return false;
        }
    }

    public string GetNationalPlaceholder(string region)
    {
        var example = Util.GetExampleNumberForType(region, PhoneNumberType.MOBILE)
            ?? Util.GetExampleNumber(region);

        if (example is null)
        {
            return "Número local";
        }

        return Util.Format(example, PhoneNumberFormat.NATIONAL);
    }

    public (string Region, string Number) Split(string e164)
    {
        try
        {
            var parsed = Util.Parse(e164, "ZZ");
            var region = Util.GetRegionCodeForNumber(parsed);

            if (!string.IsNullOrEmpty(region)
                && Countries.Any(country => country.Region == region))
            {
                return (region, Util.GetNationalSignificantNumber(parsed));
            }
        }
        catch (NumberParseException)
        {
            // Se muestra el valor original y la validación avisará al guardar.
        }

        return (DefaultRegion, e164);
    }

    private static string GetName(string region)
    {
        if (region == DefaultRegion)
        {
            return "Perú";
        }

        try
        {
            return new RegionInfo(region).DisplayName;
        }
        catch (ArgumentException)
        {
            return region;
        }
    }
}

public sealed record PhoneCountry(string Region, string Name, int DialCode);
