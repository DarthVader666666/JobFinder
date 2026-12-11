using JobFinders.Domain.Entities;
using JobFinders.Domain.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using System.Text.Json;

namespace JobFinders.DAL
{
    public class JobFinderDbContext(DbContextOptions options) : DbContext(options)
    {
        private const int maxLength = 300;

        private static string? Serialize<T>(T? target)
        { 
            return target is null ? null : JsonSerializer.Serialize(target);
        }

        private static T? Deserialize<T>(string line)
        { 
            return string.IsNullOrEmpty(line) ? default : JsonSerializer.Deserialize<T>(line);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(user =>
            {
                user.HasKey(u => u.UserId);
                user.Property(u => u.UserId).ValueGeneratedOnAdd();
                user.Property(u => u.Confirmed).HasDefaultValue(false);
                user.HasIndex(u => u.Email).IsUnique();
                user.Property(u => u.Email).IsRequired(true).HasMaxLength(maxLength);
                user.Property(u => u.Name).HasMaxLength(maxLength);
                user.Property(u => u.Password).HasMaxLength(maxLength);
                user.Property(u => u.DateCreated).IsRequired(true);
            });

            modelBuilder.Entity<Role>(role =>
            {
                role.HasKey(u => u.RoleId);
                role.Property(r => r.RoleName).IsRequired(true).HasMaxLength(maxLength);
                role.HasData(
                    new Role { RoleId = 1, RoleName = "User" },
                    new Role { RoleId = 2, RoleName = "Admin" },
                    new Role { RoleId = 3, RoleName = "Owner" }
                    );
            });

            modelBuilder.Entity<UserRole>(userRole =>
            {
                userRole.HasKey(ur => new { ur.UserId, ur.RoleId });

                userRole.Property(ur => ur.RoleId).HasDefaultValue(1);

                userRole.HasOne(ur => ur.User)
                        .WithMany(u => u.UserRoles)
                        .HasForeignKey(ur => ur.UserId);

                userRole.HasOne(ur => ur.Role)
                        .WithMany(r => r.UserRoles)
                        .HasForeignKey(ur => ur.RoleId);
            });

            modelBuilder.Entity<ConfirmationCode>(code =>
            {
                code.HasKey(c => c.CodeId);
                code.Property(c => c.CodeId).ValueGeneratedOnAdd();
                code.HasOne(c => c.User).WithOne(u => u.ConfirmationCode).HasForeignKey<ConfirmationCode>(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
                code.Property(c => c.ExpirationTime).IsRequired(true);
                code.Property(c => c.Code).IsRequired(true);
            });

            modelBuilder.Entity<RefreshToken>(rt =>
            {
                rt.HasKey(rt => rt.TokenId);
                rt.HasOne(rt => rt.User).WithMany(u => u.RefreshTokens).HasForeignKey(rt => rt.UserId).OnDelete(DeleteBehavior.Cascade);
                rt.Property(rt => rt.UserId).IsRequired(true);
                rt.Property(rt => rt.Token).IsRequired(true);
                rt.Property(rt => rt.ExpiryDate).IsRequired(true);
            });

            modelBuilder.Entity<SearchResult>(sr =>
            {
                sr.HasKey(sr => sr.Id);
                sr.HasOne(sr => sr.User).WithMany(u => u.JobSearchRequests).HasForeignKey(sr => sr.UserId).OnDelete(DeleteBehavior.Cascade);
                sr.Property(sr => sr.UserId).IsRequired(true);
                sr.Property(sr => sr.Sources).HasConversion(to => Serialize(to), from => Deserialize<string[]>(from!)).IsRequired(false);
                sr.Property(sr => sr.TimeSent).IsRequired(true);
            });

            modelBuilder.Entity<AutoSearchSetting>(ass =>
            {
                ass.HasKey(ass => ass.Id);
                ass.HasOne(ass => ass.User).WithOne(u => u.AutoSearchSetting).HasForeignKey<AutoSearchSetting>("UserId").OnDelete(DeleteBehavior.Cascade);
                ass.Property(ass => ass.UserId).IsRequired(true);
                ass.Property(ass => ass.DaysSpan).IsRequired(false);
                ass.Property(ass => ass.NextSearchDate).IsRequired(false);
                ass.Property(ass => ass.Speciality).IsRequired(false);
                ass.Property(ass => ass.Location).IsRequired(false);
                ass.Property(ass => ass.Sources).HasConversion(to => Serialize(to), from => Deserialize<string[]>(from!)).IsRequired(false);
                ass.Property(ass => ass.Enabled).IsRequired(true);
            });

            var jobGroupsComparer = new ValueComparer<Job[][]?>(
                (c1, c2) => JsonSerializer.Serialize(c1, (JsonSerializerOptions?)null) == JsonSerializer.Serialize(c2, (JsonSerializerOptions?)null),
                c => c == null ? 0 : JsonSerializer.Serialize(c, (JsonSerializerOptions?)null).GetHashCode(),
                c => c == null ? null : JsonSerializer.Deserialize<Job[][]>(JsonSerializer.Serialize(c, (JsonSerializerOptions?)null), (JsonSerializerOptions?)null));

            modelBuilder.Entity<SuggestedJobs>(sj =>
            {
                sj.HasKey(sj => sj.Id);
                sj.HasOne(sj => sj.User).WithMany(u => u.SuggestedJobs).HasForeignKey(sj => sj.UserId).OnDelete(DeleteBehavior.Cascade);
                sj.Property(sj => sj.UserId).IsRequired(true);
                sj.Property(sj => sj.SuggestedJobGroups)
                    .HasConversion(
                        new ValueConverter<Job[][]?, string?>(v => Serialize(v), v => Deserialize<Job[][]>(v!)),
                        jobGroupsComparer); // <-- Enables automatic deep change tracking
                sj.Property(sj => sj.DateSuggested).IsRequired(true);
            });

            modelBuilder.Entity<SavedJobs>(sj =>
            {
                sj.HasKey(sj => sj.Id);
                sj.HasOne(sj => sj.User).WithOne(u => u.SavedJobs).HasForeignKey<SavedJobs>("UserId").OnDelete(DeleteBehavior.Cascade);
                sj.Property(sj => sj.UserId).IsRequired(true);
                sj.Property(sj => sj.SavedJobsJSON).HasConversion(new ValueConverter<Job[]?, string?>(v => Serialize(v), v => Deserialize<Job[]>(v!)));
                sj.Property(sj => sj.DateSaved).IsRequired(false);
            });
        }

        public virtual DbSet<User> Users { get; set; }
        public virtual DbSet<Role> Roles { get; set; }
        public virtual DbSet<UserRole> UserRoles { get; set; }
        public virtual DbSet<ConfirmationCode> ConfirmationCodes { get; set; }
        public virtual DbSet<RefreshToken> RefreshTokens { get; set; }
        public virtual DbSet<SearchResult> SearchResults { get; set; }
        public virtual DbSet<AutoSearchSetting> AutoSearchSettings { get; set; }
        public virtual DbSet<SuggestedJobs> SuggestedJobs { get; set; }
    }
}
