using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using factorycapacityexchange.Models;

namespace factorycapacityexchange.Data;

public partial class FactoryDbContext : DbContext
{
    public FactoryDbContext(DbContextOptions<FactoryDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Company> Companies { get; set; }

    public virtual DbSet<Factory> Factories { get; set; }

    public virtual DbSet<Machine> Machines { get; set; }

    public virtual DbSet<MachineAvailability> MachineAvailabilities { get; set; }

    public virtual DbSet<MachineTypeCategory> MachineTypeCategories { get; set; }

    public virtual DbSet<ManufacturingCategory> ManufacturingCategories { get; set; }

    public virtual DbSet<ManufacturingRequest> ManufacturingRequests { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderStatusHistory> OrderStatusHistories { get; set; }

    public virtual DbSet<Quotation> Quotations { get; set; }

    public virtual DbSet<Rating> Ratings { get; set; }

    public virtual DbSet<RequestFile> RequestFiles { get; set; }

    public virtual DbSet<User> Users { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.CompanyId).HasName("PK__Companie__2D971CACBECBCAC0");

            entity.HasIndex(e => e.UserId, "UQ__Companie__1788CC4DEA28C2C7").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(250);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.CompanyName).HasMaxLength(150);
            entity.Property(e => e.Description).HasMaxLength(500);

            entity.HasOne(d => d.User).WithOne(p => p.Company)
                .HasForeignKey<Company>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Companies_Users");
        });

        modelBuilder.Entity<Factory>(entity =>
        {
            entity.HasKey(e => e.FactoryId).HasName("PK__Factorie__732C8F7D1A6F8CEB");

            entity.HasIndex(e => e.UserId, "UQ__Factorie__1788CC4D664D264D").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(250);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.FactoryName).HasMaxLength(150);
            entity.Property(e => e.OnTimeDeliveryRate).HasColumnType("decimal(5, 3)");
            entity.Property(e => e.VerificationStatus)
                .HasMaxLength(30)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.User).WithOne(p => p.Factory)
                .HasForeignKey<Factory>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Factories_Users");

            entity.HasMany(d => d.Categories).WithMany(p => p.Factories)
                .UsingEntity<Dictionary<string, object>>(
                    "FactoryCategory",
                    r => r.HasOne<ManufacturingCategory>().WithMany()
                        .HasForeignKey("CategoryId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_FactoryCategories_Categories"),
                    l => l.HasOne<Factory>().WithMany()
                        .HasForeignKey("FactoryId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_FactoryCategories_Factories"),
                    j =>
                    {
                        j.HasKey("FactoryId", "CategoryId");
                        j.ToTable("FactoryCategories");
                    });
        });

        modelBuilder.Entity<Machine>(entity =>
        {
            entity.HasKey(e => e.MachineId).HasName("PK__Machines__44EE5B387E36CA25");

            entity.HasIndex(e => e.MachineCode, "UQ__Machines__DB84B5B8A1F61E4B").IsUnique();

            entity.Property(e => e.Capacity).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.HealthScore).HasColumnType("decimal(5, 1)");
            entity.Property(e => e.MachineCode).HasMaxLength(20);
            entity.Property(e => e.MachineName).HasMaxLength(150);
            entity.Property(e => e.MachineType).HasMaxLength(100);
            entity.Property(e => e.Manufacturer).HasMaxLength(100);

            entity.HasOne(d => d.Factory).WithMany(p => p.Machines)
                .HasForeignKey(d => d.FactoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Machines_Factories");
        });

        modelBuilder.Entity<MachineAvailability>(entity =>
        {
            entity.HasKey(e => e.AvailabilityId).HasName("PK__MachineA__DA3979B1BF43E60C");

            entity.ToTable("MachineAvailability");

            entity.Property(e => e.AvailableHours).HasColumnType("decimal(8, 2)");
            entity.Property(e => e.PricePerHour).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Machine).WithMany(p => p.MachineAvailabilities)
                .HasForeignKey(d => d.MachineId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MachineAvailability_Machines");
        });

        modelBuilder.Entity<MachineTypeCategory>(entity =>
        {
            entity.HasKey(e => e.MachineType).HasName("PK__MachineT__12E6FAA99F40C6AD");

            entity.Property(e => e.MachineType).HasMaxLength(100);

            entity.HasOne(d => d.Category).WithMany(p => p.MachineTypeCategories)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MTC_Categories");
        });

        modelBuilder.Entity<ManufacturingCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("PK__Manufact__19093A0BB47F3BEB");

            entity.HasIndex(e => e.CategoryName, "UQ__Manufact__8517B2E088DDEEE2").IsUnique();

            entity.Property(e => e.CategoryName).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(300);
        });

        modelBuilder.Entity<ManufacturingRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId).HasName("PK__Manufact__33A8517AF38B83F6");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Material).HasMaxLength(100);
            entity.Property(e => e.ProductName).HasMaxLength(150);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValue("Open");

            entity.HasOne(d => d.Category).WithMany(p => p.ManufacturingRequests)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ManufacturingRequests_Categories");

            entity.HasOne(d => d.Company).WithMany(p => p.ManufacturingRequests)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ManufacturingRequests_Companies");
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.MessageId).HasName("PK__Messages__C87C0C9C1A969802");

            entity.Property(e => e.Content).HasMaxLength(2000);
            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.SentAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Order).WithMany(p => p.Messages)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_Orders");

            entity.HasOne(d => d.Receiver).WithMany(p => p.MessageReceivers)
                .HasForeignKey(d => d.ReceiverId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_Receiver");

            entity.HasOne(d => d.Sender).WithMany(p => p.MessageSenders)
                .HasForeignKey(d => d.SenderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_Sender");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotificationId).HasName("PK__Notifica__20CF2E121D1B0A90");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Message).HasMaxLength(500);
            entity.Property(e => e.Title).HasMaxLength(150);

            entity.HasOne(d => d.User).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Notifications_Users");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("PK__Orders__C3905BCF13E55377");

            entity.HasIndex(e => e.RequestId, "UQ__Orders__33A8517B2E87540A").IsUnique();

            entity.HasIndex(e => e.QuotationId, "UQ__Orders__E197529260024928").IsUnique();

            entity.Property(e => e.CurrentStatus)
                .HasMaxLength(30)
                .HasDefaultValue("Confirmed");
            entity.Property(e => e.OrderDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.TotalPrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Company).WithMany(p => p.Orders)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Orders_Companies");

            entity.HasOne(d => d.Factory).WithMany(p => p.Orders)
                .HasForeignKey(d => d.FactoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Orders_Factories");

            entity.HasOne(d => d.Quotation).WithOne(p => p.Order)
                .HasForeignKey<Order>(d => d.QuotationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Orders_Quotations");

            entity.HasOne(d => d.Request).WithOne(p => p.Order)
                .HasForeignKey<Order>(d => d.RequestId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Orders_Requests");
        });

        modelBuilder.Entity<OrderStatusHistory>(entity =>
        {
            entity.HasKey(e => e.StatusHistoryId).HasName("PK__OrderSta__DB973491CFEABCE7");

            entity.ToTable("OrderStatusHistory");

            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.Status).HasMaxLength(30);
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderStatusHistories)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderStatusHistory_Orders");
        });

        modelBuilder.Entity<Quotation>(entity =>
        {
            entity.HasKey(e => e.QuotationId).HasName("PK__Quotatio__E1975293BC8B0219");

            entity.HasIndex(e => new { e.RequestId, e.FactoryId }, "UQ_Quotations_RequestFactory").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.Factory).WithMany(p => p.Quotations)
                .HasForeignKey(d => d.FactoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Quotations_Factories");

            entity.HasOne(d => d.Request).WithMany(p => p.Quotations)
                .HasForeignKey(d => d.RequestId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Quotations_Requests");
        });

        modelBuilder.Entity<Rating>(entity =>
        {
            entity.HasKey(e => e.RatingId).HasName("PK__Ratings__FCCDF87CCC47F6EC");

            entity.HasIndex(e => e.OrderId, "UQ__Ratings__C3905BCE535CB984").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Review).HasMaxLength(500);

            entity.HasOne(d => d.Company).WithMany(p => p.Ratings)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ratings_Companies");

            entity.HasOne(d => d.Factory).WithMany(p => p.Ratings)
                .HasForeignKey(d => d.FactoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ratings_Factories");

            entity.HasOne(d => d.Order).WithOne(p => p.Rating)
                .HasForeignKey<Rating>(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ratings_Orders");
        });

        modelBuilder.Entity<RequestFile>(entity =>
        {
            entity.HasKey(e => e.FileId).HasName("PK__RequestF__6F0F98BF7A1BC9A0");

            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.FilePath).HasMaxLength(500);
            entity.Property(e => e.FileType).HasMaxLength(50);
            entity.Property(e => e.UploadedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Request).WithMany(p => p.RequestFiles)
                .HasForeignKey(d => d.RequestId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RequestFiles_Requests");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CC4C9837DE20");

            entity.HasIndex(e => e.Email, "UQ__Users__A9D105345FF59E3F").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.Role).HasMaxLength(20);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
