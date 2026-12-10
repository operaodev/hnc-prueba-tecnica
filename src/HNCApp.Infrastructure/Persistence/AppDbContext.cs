using HNCApp.Infrastructure.Identity;
using HNCApp.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HNCApp.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<ContactRecord> Contacts => Set<ContactRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(user => user.IsActive)
                .HasDefaultValue(true);

            entity.HasIndex(user => user.IsActive);
        });

        builder.Entity<ContactRecord>(entity =>
        {
            entity.ToTable("Contacts");
            entity.HasKey(contact => contact.Id);

            entity.Property(contact => contact.Names)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(contact => contact.Surnames)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(contact => contact.DocumentNumber)
                .HasMaxLength(12)
                .IsRequired();

            entity.Property(contact => contact.PhotoUrl)
                .HasMaxLength(500);

            entity.Property(contact => contact.CreatedByName)
                .HasMaxLength(150);

            entity.Property(contact => contact.UpdatedByName)
                .HasMaxLength(150);

            entity.HasIndex(contact => new { contact.DocumentType, contact.DocumentNumber })
                .IsUnique();

            entity.HasMany(contact => contact.Phones)
                .WithOne()
                .HasForeignKey(phone => phone.ContactId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(contact => contact.Emails)
                .WithOne()
                .HasForeignKey(email => email.ContactId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ContactPhoneRecord>(entity =>
        {
            entity.ToTable("ContactPhones");
            entity.HasKey(phone => new { phone.ContactId, phone.Value });

            entity.Property(phone => phone.Value)
                .HasMaxLength(16)
                .IsRequired();
        });

        builder.Entity<ContactEmailRecord>(entity =>
        {
            entity.ToTable("ContactEmails");
            entity.HasKey(email => new { email.ContactId, email.Value });

            entity.Property(email => email.Value)
                .HasMaxLength(254)
                .IsRequired();
        });
    }
}
