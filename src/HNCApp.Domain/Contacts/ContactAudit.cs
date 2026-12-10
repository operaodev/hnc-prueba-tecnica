namespace HNCApp.Domain.Contacts;

public sealed record ContactAudit(Guid? UserId, string? UserName, DateTimeOffset At)
{
    public static ContactAudit System(DateTimeOffset? at = null)
        => new(null, null, at ?? DateTimeOffset.UtcNow);
}
