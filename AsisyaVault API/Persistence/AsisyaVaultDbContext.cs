using System.Security.Claims;
using System.Text.Json;
using AsisyaVault_API.Entities;
using Microsoft.EntityFrameworkCore;

namespace AsisyaVault_API.Persistence
{
    public class AsisyaVaultDbContext : DbContext
    {
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public AsisyaVaultDbContext(
            DbContextOptions<AsisyaVaultDbContext> options,
            IHttpContextAccessor? httpContextAccessor = null)
            : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Shipper> Shippers => Set<Shipper>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
        public DbSet<UserSession> UserSessions => Set<UserSession>();
        public DbSet<AuthorizationRequest> Authorizations => Set<AuthorizationRequest>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<User> Users => Set<User>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Llave compuesta para OrderDetail
            modelBuilder.Entity<OrderDetail>()
                .HasKey(od => new { od.OrderId, od.ProductId });

            // Auto-relación de Employee (ReportsTo -> Manager)
            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Manager)
                .WithMany(e => e.Subordinates)
                .HasForeignKey(e => e.ReportsTo)
                .OnDelete(DeleteBehavior.Restrict);

            // Relación Order -> Shipper (ShipVia)
            modelBuilder.Entity<Order>()
                .HasOne(o => o.Shipper)
                .WithMany(s => s.Orders)
                .HasForeignKey(o => o.ShipVia)
                .OnDelete(DeleteBehavior.Restrict);

            // Índices para optimizar GET /Products (100.000+ registros)
            modelBuilder.Entity<Product>()
                .HasIndex(p => p.ProductName);

            modelBuilder.Entity<Product>()
                .HasIndex(p => p.CategoryId);

            modelBuilder.Entity<UserSession>()
                .HasKey(u => u.SessionId);

            modelBuilder.Entity<AuthorizationRequest>(entity =>
            {
                entity.ToTable("Authorizations");
                entity.HasKey(a => a.AuthorizationId);
                entity.HasIndex(a => a.TokenHash);
            });

            modelBuilder.Entity<Role>(entity =>
            {
                entity.HasKey(r => r.RoleId);
                entity.HasIndex(r => r.RoleName).IsUnique();
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(u => u.UserId);
                entity.HasIndex(u => u.Username).IsUnique();

                entity.HasOne(u => u.Role)
                    .WithMany(r => r.Users)
                    .HasForeignKey(u => u.RoleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(u => u.Employee)
                    .WithMany()
                    .HasForeignKey(u => u.EmployeeId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(a => a.AuditId);
                entity.HasIndex(a => a.EntityName);
                entity.HasIndex(a => a.PerformedBy);
                entity.HasIndex(a => a.Timestamp);
            });
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var performedBy = _httpContextAccessor?.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? _httpContextAccessor?.HttpContext?.User?.FindFirstValue("sub")
                ?? "system";

            var auditEntries = new List<AuditLog>();

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.Entity is AuditLog || entry.Entity is UserSession || entry.Entity is AuthorizationRequest)
                    continue;

                if (entry.Entity is BaseEntity baseEntity && entry.State == EntityState.Modified)
                    baseEntity.UpdatedAt = DateTime.UtcNow;

                if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                    continue;

                var action = entry.State switch
                {
                    EntityState.Added => "CREATE",
                    EntityState.Modified => "UPDATE",
                    EntityState.Deleted => "DELETE",
                    _ => "UNKNOWN"
                };

                var keyValues = entry.Properties
                    .Where(p => p.Metadata.IsPrimaryKey())
                    .Select(p => p.CurrentValue?.ToString() ?? string.Empty);

                var oldValues = new Dictionary<string, object?>();
                var newValues = new Dictionary<string, object?>();

                foreach (var prop in entry.Properties)
                {
                    var name = prop.Metadata.Name;
                    if (name is "PasswordHash" or "Picture" or "Photo")
                        continue;

                    if (entry.State == EntityState.Added)
                    {
                        newValues[name] = prop.CurrentValue;
                    }
                    else if (entry.State == EntityState.Deleted)
                    {
                        oldValues[name] = prop.OriginalValue;
                    }
                    else if (entry.State == EntityState.Modified && prop.IsModified)
                    {
                        oldValues[name] = prop.OriginalValue;
                        newValues[name] = prop.CurrentValue;
                    }
                }

                auditEntries.Add(new AuditLog
                {
                    EntityName = entry.Entity.GetType().Name,
                    EntityId = string.Join(":", keyValues),
                    Action = action,
                    PerformedBy = performedBy,
                    OldValues = oldValues.Count > 0 ? JsonSerializer.Serialize(oldValues) : null,
                    NewValues = newValues.Count > 0 ? JsonSerializer.Serialize(newValues) : null,
                    Timestamp = DateTime.UtcNow
                });
            }

            if (auditEntries.Count > 0)
                AuditLogs.AddRange(auditEntries);

            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}
