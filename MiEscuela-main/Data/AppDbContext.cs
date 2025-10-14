using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace SchoolSite.Data
{
    public class ApplicationUser : IdentityUser
    {
        public bool IsActive { get; set; } = true;
        public string? FullName { get; set; }
    }

    public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            const int len = 191; // para MySQL índices
            builder.Entity<ApplicationUser>(b=>{
                b.Property(p=>p.UserName).HasMaxLength(len);
                b.Property(p=>p.NormalizedUserName).HasMaxLength(len);
                b.Property(p=>p.Email).HasMaxLength(len);
                b.Property(p=>p.NormalizedEmail).HasMaxLength(len);
            });
            builder.Entity<IdentityRole>(b=>{
                b.Property(p=>p.Name).HasMaxLength(len);
                b.Property(p=>p.NormalizedName).HasMaxLength(len);
            });
        }
    }
}
