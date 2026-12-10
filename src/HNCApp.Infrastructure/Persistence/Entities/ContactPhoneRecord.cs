namespace HNCApp.Infrastructure.Persistence.Entities;

public sealed class ContactPhoneRecord
{
    public Guid ContactId { get; set; }

    public string Value { get; set; } = string.Empty;
}
