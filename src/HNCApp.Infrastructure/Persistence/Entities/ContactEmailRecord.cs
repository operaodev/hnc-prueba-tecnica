namespace HNCApp.Infrastructure.Persistence.Entities;

public sealed class ContactEmailRecord
{
    public Guid ContactId { get; set; }

    public string Value { get; set; } = string.Empty;
}
