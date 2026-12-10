namespace HNCApp.Application.Contacts.Import;

public sealed record ContactImportAddResult(
    IReadOnlyList<int> AddedRowNumbers,
    IReadOnlyList<ContactImportAddError> Errors)
{
    public int AddedCount => AddedRowNumbers.Count;
}
