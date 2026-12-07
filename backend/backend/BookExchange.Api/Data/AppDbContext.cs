using BookExchange.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookExchange.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Book> Books => Set<Book>();
    public DbSet<ExchangeRequest> Requests => Set<ExchangeRequest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.DisplayName).HasMaxLength(80);
        });

        builder.Entity<Book>(e =>
        {
            e.Property(b => b.Title).HasMaxLength(120).IsRequired();
            e.Property(b => b.Author).HasMaxLength(120).IsRequired();
            e.Property(b => b.Genre).HasMaxLength(50).IsRequired();
            e.Property(b => b.Condition).HasMaxLength(50).IsRequired();
            e.Property(b => b.Type).HasMaxLength(20).IsRequired();
            e.Property(b => b.City).HasMaxLength(80).IsRequired();
            e.Property(b => b.Description).HasMaxLength(2000).IsRequired();
            e.Property(b => b.ImageUrl).HasMaxLength(500);
            e.Property(b => b.Price).HasPrecision(10, 2);

            e.HasOne(b => b.Owner)
                .WithMany()
                .HasForeignKey(b => b.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(b => b.Requests)
                .WithOne(r => r.Book)
                .HasForeignKey(r => r.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ExchangeRequest>(e =>
        {
            e.Property(r => r.Type).HasMaxLength(20).IsRequired();
            e.Property(r => r.Status).HasMaxLength(20).IsRequired();
            e.Property(r => r.Message).HasMaxLength(1000).IsRequired();

            e.HasOne(r => r.Sender)
                .WithMany()
                .HasForeignKey(r => r.SenderId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}