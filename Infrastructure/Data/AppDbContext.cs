using System.Net.Http.Headers;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext
{
    private readonly DbContextOptions<AppDbContext> _options = options;
    public DbSet<Product> Products {get; set; }
    public DbSet<Category> Categories {get; set; }
    public DbSet<User> Users {get; set; }
    public DbSet<Favorite> Favorites {get; set; }
    public DbSet<Review> Reviews {get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.Entity<Category>()
            .HasOne(category => category.ParentCategory)
            .WithMany(category => category.Subcategories)
            .HasForeignKey(category => category.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
