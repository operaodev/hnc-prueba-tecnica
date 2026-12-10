using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;

namespace HNCApp.Domain.Tests.Contacts;

public sealed class ContactAccessPolicyTests
{
    [Theory]
    [InlineData(UserRoles.Administrator)]
    [InlineData(UserRoles.Supervisor)]
    public void Managers_can_do_everything(string role)
    {
        var roles = new[] { role };

        Assert.True(ContactAccessPolicy.CanView(roles));
        Assert.True(ContactAccessPolicy.CanCreate(roles, ContactType.Client));
        Assert.True(ContactAccessPolicy.CanCreate(roles, ContactType.Supplier));
        Assert.True(ContactAccessPolicy.CanEdit(roles, ContactType.Client, ContactType.Supplier));
        Assert.True(ContactAccessPolicy.CanEdit(roles, ContactType.Supplier, ContactType.Client));
        Assert.True(ContactAccessPolicy.CanDelete(roles, ContactType.Client));
        Assert.True(ContactAccessPolicy.CanDelete(roles, ContactType.Supplier));
        Assert.True(ContactAccessPolicy.CanChangeType(roles));
    }

    [Fact]
    public void Employee_can_view_and_manage_clients()
    {
        var roles = new[] { UserRoles.Employee };

        Assert.True(ContactAccessPolicy.CanView(roles));
        Assert.True(ContactAccessPolicy.CanCreate(roles, ContactType.Client));
        Assert.True(ContactAccessPolicy.CanEdit(roles, ContactType.Client, ContactType.Client));
        Assert.True(ContactAccessPolicy.CanDelete(roles, ContactType.Client));
        Assert.False(ContactAccessPolicy.CanChangeType(roles));
    }

    [Fact]
    public void Employee_cannot_manage_providers()
    {
        var roles = new[] { UserRoles.Employee };

        Assert.False(ContactAccessPolicy.CanCreate(roles, ContactType.Supplier));
        Assert.False(ContactAccessPolicy.CanEdit(roles, ContactType.Supplier, ContactType.Supplier));
        Assert.False(ContactAccessPolicy.CanDelete(roles, ContactType.Supplier));
    }

    [Fact]
    public void Employee_cannot_change_client_to_supplier()
    {
        var roles = new[] { UserRoles.Employee };

        Assert.False(ContactAccessPolicy.CanEdit(roles, ContactType.Client, ContactType.Supplier));
    }

    [Fact]
    public void Unknown_role_cannot_view()
    {
        Assert.False(ContactAccessPolicy.CanView(["Desconocido"]));
        Assert.Throws<ContactPolicyException>(
            () => ContactAccessPolicy.EnsureCanView(["Desconocido"]));
    }
}
