using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using DoAnWebBanDoHo.Models;
using DoAnWebBanDoHo.Areas.Identity.Data;

namespace DoAnWebBanDoHo.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        public DbSet<Banner> Banners { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<FavoriteProduct> FavoriteProducts { get; set; }   // <-- SỬA Ở ĐÂY
        public DbSet<ProductReview> ProductReviews { get; set; }
        public DbSet<Discount> Discounts { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Order - OrderItems
            builder.Entity<Order>()
                .HasMany(o => o.OrderItems)
                .WithOne(oi => oi.Order)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Order - User
            builder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // (tuỳ chọn) cấu hình FavoriteProduct rõ ràng hơn
            // builder.Entity<FavoriteProduct>()
            //     .HasOne(fp => fp.Product)
            //     .WithMany()
            //     .HasForeignKey(fp => fp.ProductId)
            //     .OnDelete(DeleteBehavior.Cascade);
            //
            // builder.Entity<FavoriteProduct>()
            //     .HasOne(fp => fp.User)
            //     .WithMany()
            //     .HasForeignKey(fp => fp.UserId)
            //     .OnDelete(DeleteBehavior.Cascade);
        }
    }
}