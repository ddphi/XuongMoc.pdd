using DevXuongMoc.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DevXuongMoc.Infrastructure.Data;

public partial class AppDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.Property(x => x.Id).HasMaxLength(450).ValueGeneratedNever();
        user.Property(x => x.FullName).HasMaxLength(100);
        user.Property(x => x.NormalizedEmail).HasMaxLength(256);
        user.Property(x => x.RoleName).HasMaxLength(20);
        user.Property(x => x.PasswordHash).HasColumnType("nvarchar(max)");
        user.Property(x => x.SecurityStamp).HasMaxLength(128);
        user.Property(x => x.ConcurrencyStamp).HasMaxLength(64).IsConcurrencyToken();
        user.Property(x => x.LockoutEnd).HasColumnType("datetimeoffset(7)");
        user.Property(x => x.AccessFailedCount).ValueGeneratedNever();

        user.Property(x => x.IsActive).ValueGeneratedNever();
        user.Property(x => x.LockoutEnabled).ValueGeneratedNever();
        user.Property(x => x.MustChangePassword).ValueGeneratedNever();
        user.HasIndex(x => x.NormalizedEmail, "UX_Users_StaffEmail")
            .IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");

        var log = modelBuilder.Entity<AuditLog>();
        log.Property(x => x.IpAddress).HasMaxLength(45);
        log.Property(x => x.EntityId).HasMaxLength(450);
    }
}
