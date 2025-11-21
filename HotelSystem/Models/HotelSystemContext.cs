using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Scaffolding.Internal;

namespace HotelSystem.Models;

public partial class HotelSystemContext : DbContext
{
    public HotelSystemContext()
    {
    }

    public HotelSystemContext(DbContextOptions<HotelSystemContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Amenity> Amenities { get; set; }

    public virtual DbSet<AmenityType> AmenityTypes { get; set; }

    public virtual DbSet<Asset> Assets { get; set; }

    public virtual DbSet<AssetType> AssetTypes { get; set; }

    public virtual DbSet<Booking> Bookings { get; set; }

    public virtual DbSet<BookingAmenity> BookingAmenities { get; set; }

    public virtual DbSet<BookingService> BookingServices { get; set; }

    public virtual DbSet<BookingStatusType> BookingStatusTypes { get; set; }

    public virtual DbSet<Floor> Floors { get; set; }

    public virtual DbSet<FoodMenu> FoodMenus { get; set; }

    public virtual DbSet<FoodOrder> FoodOrders { get; set; }

    public virtual DbSet<FoodOrderItem> FoodOrderItems { get; set; }

    public virtual DbSet<Hotel> Hotels { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Room> Rooms { get; set; }

    public virtual DbSet<RoomType> RoomTypes { get; set; }

    public virtual DbSet<Service> Services { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
// warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseMySql("server=localhost;port=3306;database=HotelSystem;user=root;password=root", Microsoft.EntityFrameworkCore.ServerVersion.Parse("8.0.42-mysql"));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .UseCollation("utf8mb4_0900_ai_ci")
            .HasCharSet("utf8mb4");

        modelBuilder.Entity<Amenity>(entity =>
        {
            entity.HasKey(e => e.AmenityId).HasName("PRIMARY");

            entity.ToTable("amenities");

            entity.HasIndex(e => e.AmenityTypeId, "Amenity_type_ID");

            entity.HasIndex(e => e.HotelId, "Hotel_ID");

            entity.HasIndex(e => e.RoomId, "Room_ID");

            entity.Property(e => e.AmenityId).HasColumnName("Amenity_ID");
            entity.Property(e => e.AmenityTypeId).HasColumnName("Amenity_type_ID");
            entity.Property(e => e.CurrentPrice)
                .HasPrecision(10, 2)
                .HasColumnName("Current_Price");
            entity.Property(e => e.HotelId).HasColumnName("Hotel_ID");
            entity.Property(e => e.Notes).HasColumnType("text");
            entity.Property(e => e.RoomId).HasColumnName("Room_ID");
            entity.Property(e => e.StandardCost)
                .HasPrecision(10, 2)
                .HasColumnName("Standard_Cost");
            entity.Property(e => e.Status)
                .HasDefaultValueSql("'Available'")
                .HasColumnType("enum('Available','Reserved','InUse','Maintenance')");

            entity.HasOne(d => d.AmenityType).WithMany(p => p.Amenities)
                .HasForeignKey(d => d.AmenityTypeId)
                .HasConstraintName("amenities_ibfk_1");

            entity.HasOne(d => d.Hotel).WithMany(p => p.Amenities)
                .HasForeignKey(d => d.HotelId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("amenities_ibfk_3");

            entity.HasOne(d => d.Room).WithMany(p => p.Amenities)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("amenities_ibfk_2");
        });

        modelBuilder.Entity<AmenityType>(entity =>
        {
            entity.HasKey(e => e.AmenityTypeId).HasName("PRIMARY");

            entity.ToTable("amenity_type");

            entity.Property(e => e.AmenityTypeId).HasColumnName("Amenity_type_ID");
            entity.Property(e => e.AmenityTypeName)
                .HasMaxLength(100)
                .HasColumnName("Amenity_type_name");
            entity.Property(e => e.DefaultPrice)
                .HasPrecision(10, 2)
                .HasColumnName("Default_price");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.ImageUrl).HasMaxLength(255);
            entity.Property(e => e.Model).HasMaxLength(100);
        });

        modelBuilder.Entity<Asset>(entity =>
        {
            entity.HasKey(e => e.AssetId).HasName("PRIMARY");

            entity.ToTable("assets");

            entity.HasIndex(e => e.AssetTypeId, "Asset_type_ID");

            entity.HasIndex(e => e.RoomId, "Room_ID");

            entity.Property(e => e.AssetId).HasColumnName("Asset_ID");
            entity.Property(e => e.AssetCondition)
                .HasMaxLength(50)
                .HasColumnName("Asset_condition");
            entity.Property(e => e.AssetTypeId).HasColumnName("Asset_type_ID");
            entity.Property(e => e.Price).HasPrecision(10, 2);
            entity.Property(e => e.RoomId).HasColumnName("Room_ID");

            entity.HasOne(d => d.AssetType).WithMany(p => p.Assets)
                .HasForeignKey(d => d.AssetTypeId)
                .HasConstraintName("assets_ibfk_2");

            entity.HasOne(d => d.Room).WithMany(p => p.Assets)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("assets_ibfk_1");
        });

        modelBuilder.Entity<AssetType>(entity =>
        {
            entity.HasKey(e => e.AssetTypeId).HasName("PRIMARY");

            entity.ToTable("asset_type");

            entity.Property(e => e.AssetTypeId).HasColumnName("Asset_type_ID");
            entity.Property(e => e.AssetTypeName)
                .HasMaxLength(100)
                .HasColumnName("Asset_type_name");
            entity.Property(e => e.DefaultPrice)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'")
                .HasColumnName("Default_price");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.ImageUrl).HasMaxLength(255);
            entity.Property(e => e.Model).HasMaxLength(100);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(e => e.BookingId).HasName("PRIMARY");

            entity.ToTable("booking");

            entity.HasIndex(e => e.BookingStatusId, "Booking_status_ID");

            entity.HasIndex(e => e.RoomId, "Room_ID");

            entity.HasIndex(e => e.UserId, "User_ID");

            entity.Property(e => e.BookingId).HasColumnName("Booking_ID");
            entity.Property(e => e.BookingStatusId).HasColumnName("Booking_status_ID");
            entity.Property(e => e.CheckIn)
                .HasColumnType("datetime")
                .HasColumnName("Check_in");
            entity.Property(e => e.CheckOut)
                .HasColumnType("datetime")
                .HasColumnName("Check_out");
            entity.Property(e => e.EndDay).HasColumnName("End_day");
            entity.Property(e => e.PaymentCompleted).HasColumnName("Payment_completed");
            entity.Property(e => e.PaymentStatus)
                .HasDefaultValueSql("'Pending'")
                .HasColumnType("enum('Pending','Paid','Refunded')")
                .HasColumnName("Payment_status");
            entity.Property(e => e.RoomDiscount)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'")
                .HasColumnName("Room_discount");
            entity.Property(e => e.RoomId).HasColumnName("Room_ID");
            entity.Property(e => e.StartDay).HasColumnName("Start_day");
            entity.Property(e => e.UserId).HasColumnName("User_ID");

            entity.HasOne(d => d.BookingStatus).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.BookingStatusId)
                .HasConstraintName("booking_ibfk_2");

            entity.HasOne(d => d.Room).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("booking_ibfk_1");

            entity.HasOne(d => d.User).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("booking_ibfk_3");
        });

        modelBuilder.Entity<BookingAmenity>(entity =>
        {
            entity.HasKey(e => new { e.BookingId, e.AmenityId })
                .HasName("PRIMARY")
                .HasAnnotation("MySql:IndexPrefixLength", new[] { 0, 0 });

            entity.ToTable("booking_amenities");

            entity.HasIndex(e => e.AmenityId, "Amenity_ID");

            entity.Property(e => e.BookingId).HasColumnName("Booking_ID");
            entity.Property(e => e.AmenityId).HasColumnName("Amenity_ID");
            entity.Property(e => e.CostAtBooking)
                .HasPrecision(10, 2)
                .HasColumnName("Cost_At_Booking");
            entity.Property(e => e.Discount)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'");
            entity.Property(e => e.Notes).HasColumnType("text");
            entity.Property(e => e.Quantity).HasDefaultValueSql("'1'");

            entity.HasOne(d => d.Amenity).WithMany(p => p.BookingAmenities)
                .HasForeignKey(d => d.AmenityId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("booking_amenities_ibfk_2");

            entity.HasOne(d => d.Booking).WithMany(p => p.BookingAmenities)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("booking_amenities_ibfk_1");
        });

        modelBuilder.Entity<BookingService>(entity =>
        {
            entity.HasKey(e => new { e.BookingId, e.ServiceId })
                .HasName("PRIMARY")
                .HasAnnotation("MySql:IndexPrefixLength", new[] { 0, 0 });

            entity.ToTable("booking_services");

            entity.HasIndex(e => e.ServiceId, "Service_ID");

            entity.Property(e => e.BookingId).HasColumnName("Booking_ID");
            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
            entity.Property(e => e.CostAtBooking)
                .HasPrecision(10, 2)
                .HasColumnName("Cost_at_Booking");
            entity.Property(e => e.Discount)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'");
            entity.Property(e => e.Notes).HasColumnType("text");

            entity.HasOne(d => d.Booking).WithMany(p => p.BookingServices)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("booking_services_ibfk_1");

            entity.HasOne(d => d.Service).WithMany(p => p.BookingServices)
                .HasForeignKey(d => d.ServiceId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("booking_services_ibfk_2");
        });

        modelBuilder.Entity<BookingStatusType>(entity =>
        {
            entity.HasKey(e => e.BookingStatusId).HasName("PRIMARY");

            entity.ToTable("booking_status_type");

            entity.Property(e => e.BookingStatusId).HasColumnName("Booking_status_ID");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.StatusName)
                .HasMaxLength(50)
                .HasColumnName("Status_name");
        });

        modelBuilder.Entity<Floor>(entity =>
        {
            entity.HasKey(e => e.FloorId).HasName("PRIMARY");

            entity.ToTable("floors");

            entity.HasIndex(e => e.HotelId, "Hotel_ID");

            entity.Property(e => e.FloorId).HasColumnName("Floor_ID");
            entity.Property(e => e.FloorName)
                .HasMaxLength(100)
                .HasColumnName("Floor_name");
            entity.Property(e => e.HotelId).HasColumnName("Hotel_ID");

            entity.HasOne(d => d.Hotel).WithMany(p => p.Floors)
                .HasForeignKey(d => d.HotelId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("floors_ibfk_1");
        });

        modelBuilder.Entity<FoodMenu>(entity =>
        {
            entity.HasKey(e => e.MenuId).HasName("PRIMARY");

            entity.ToTable("food_menu");

            entity.Property(e => e.MenuId).HasColumnName("Menu_ID");
            entity.Property(e => e.Category).HasMaxLength(50);
            entity.Property(e => e.FoodDescription)
                .HasColumnType("text")
                .HasColumnName("Food_description");
            entity.Property(e => e.FoodName)
                .HasMaxLength(100)
                .HasColumnName("Food_name");
            entity.Property(e => e.ImageUrl).HasMaxLength(255);
            entity.Property(e => e.Price)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'");
        });

        modelBuilder.Entity<FoodOrder>(entity =>
        {
            entity.HasKey(e => e.FoodOrderId).HasName("PRIMARY");

            entity.ToTable("food_orders");

            entity.HasIndex(e => e.BookingId, "Booking_ID");

            entity.Property(e => e.FoodOrderId).HasColumnName("Food_order_ID");
            entity.Property(e => e.BookingId).HasColumnName("Booking_ID");
            entity.Property(e => e.CostAtBooking)
                .HasPrecision(10, 2)
                .HasColumnName("Cost_at_Booking");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");

            entity.HasOne(d => d.Booking).WithMany(p => p.FoodOrders)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("food_orders_ibfk_1");
        });

        modelBuilder.Entity<FoodOrderItem>(entity =>
        {
            entity.HasKey(e => e.ItemId).HasName("PRIMARY");

            entity.ToTable("food_order_items");

            entity.HasIndex(e => e.FoodOrderId, "Food_order_ID");

            entity.HasIndex(e => e.MenuId, "Menu_ID");

            entity.Property(e => e.ItemId).HasColumnName("Item_ID");
            entity.Property(e => e.CurrentCost)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'")
                .HasColumnName("Current_cost");
            entity.Property(e => e.FoodOrderId).HasColumnName("Food_order_ID");
            entity.Property(e => e.MenuId).HasColumnName("Menu_ID");
            entity.Property(e => e.Quantity).HasDefaultValueSql("'1'");

            entity.HasOne(d => d.FoodOrder).WithMany(p => p.FoodOrderItems)
                .HasForeignKey(d => d.FoodOrderId)
                .HasConstraintName("food_order_items_ibfk_1");

            entity.HasOne(d => d.Menu).WithMany(p => p.FoodOrderItems)
                .HasForeignKey(d => d.MenuId)
                .HasConstraintName("food_order_items_ibfk_2");
        });

        modelBuilder.Entity<Hotel>(entity =>
        {
            entity.HasKey(e => e.HotelId).HasName("PRIMARY");

            entity.ToTable("hotels");

            entity.Property(e => e.HotelId).HasColumnName("Hotel_ID");
            entity.Property(e => e.Address).HasMaxLength(255);
            entity.Property(e => e.HotelName)
                .HasMaxLength(100)
                .HasColumnName("Hotel_name");
            entity.Property(e => e.ImageUrl).HasMaxLength(255);
            entity.Property(e => e.Location).HasMaxLength(100);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId).HasName("PRIMARY");

            entity.ToTable("payments");

            entity.HasIndex(e => e.BookingId, "Booking_ID");

            entity.Property(e => e.PaymentId).HasColumnName("Payment_ID");
            entity.Property(e => e.Amount)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'");
            entity.Property(e => e.BookingId).HasColumnName("Booking_ID");
            entity.Property(e => e.Method).HasMaxLength(50);
            entity.Property(e => e.PaidAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime")
                .HasColumnName("Paid_at");
            entity.Property(e => e.PaymentStatus)
                .HasDefaultValueSql("'Pending'")
                .HasColumnType("enum('Pending','Completed','Failed','Refunded')")
                .HasColumnName("Payment_status");

            entity.HasOne(d => d.Booking).WithMany(p => p.Payments)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("payments_ibfk_1");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PRIMARY");

            entity.ToTable("roles");

            entity.Property(e => e.RoleId).HasColumnName("Role_ID");
            entity.Property(e => e.RoleDescription)
                .HasColumnType("text")
                .HasColumnName("Role_description");
            entity.Property(e => e.RoleName)
                .HasMaxLength(100)
                .HasColumnName("Role_name");
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(e => e.RoomId).HasName("PRIMARY");

            entity.ToTable("rooms");

            entity.HasIndex(e => e.FloorId, "Floor_ID");

            entity.HasIndex(e => e.RoomTypeId, "Room_type_ID");

            entity.Property(e => e.RoomId).HasColumnName("Room_ID");
            entity.Property(e => e.FloorId).HasColumnName("Floor_ID");
            entity.Property(e => e.Price)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'");
            entity.Property(e => e.RoomStatus)
                .HasDefaultValueSql("'Available'")
                .HasColumnType("enum('Available','Occupied','Maintenance','Unavailable')")
                .HasColumnName("Room_status");
            entity.Property(e => e.RoomTypeId).HasColumnName("Room_type_ID");

            entity.HasOne(d => d.Floor).WithMany(p => p.Rooms)
                .HasForeignKey(d => d.FloorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("rooms_ibfk_1");

            entity.HasOne(d => d.RoomType).WithMany(p => p.Rooms)
                .HasForeignKey(d => d.RoomTypeId)
                .HasConstraintName("rooms_ibfk_2");
        });

        modelBuilder.Entity<RoomType>(entity =>
        {
            entity.HasKey(e => e.RoomTypeId).HasName("PRIMARY");

            entity.ToTable("room_type");

            entity.Property(e => e.RoomTypeId).HasColumnName("Room_type_ID");
            entity.Property(e => e.RoomDescription)
                .HasColumnType("text")
                .HasColumnName("Room_description");
            entity.Property(e => e.RoomType1)
                .HasMaxLength(100)
                .HasColumnName("Room_type");
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.HasKey(e => e.ServiceId).HasName("PRIMARY");

            entity.ToTable("services");

            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
            entity.Property(e => e.ServiceDescription)
                .HasMaxLength(255)
                .HasColumnName("Service_description");
            entity.Property(e => e.ServiceName)
                .HasMaxLength(100)
                .HasColumnName("Service_name");
            entity.Property(e => e.StandardCost)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("'0.00'")
                .HasColumnName("Standard_cost");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PRIMARY");

            entity.ToTable("users");

            entity.HasIndex(e => e.DocumentId, "Document_ID").IsUnique();

            entity.HasIndex(e => e.RoleId, "Role_ID");

            entity.HasIndex(e => e.Username, "Username").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("User_ID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DocumentId)
                .HasMaxLength(50)
                .HasColumnName("Document_ID");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.FirstName)
                .HasMaxLength(100)
                .HasColumnName("First_name");
            entity.Property(e => e.LastName)
                .HasMaxLength(100)
                .HasColumnName("Last_name");
            entity.Property(e => e.Password).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.RoleId).HasColumnName("Role_ID");
            entity.Property(e => e.Username).HasMaxLength(100);

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .HasForeignKey(d => d.RoleId)
                .HasConstraintName("users_ibfk_1");
        });

        // 1. Hotel -> Floors (Cascade: Delete Hotel = Delete Floors)
        modelBuilder.Entity<Hotel>()
            .HasMany(h => h.Floors)
            .WithOne(f => f.Hotel)
            .HasForeignKey(f => f.HotelId)
            .OnDelete(DeleteBehavior.Cascade);

        // 2. Floor -> Rooms (Cascade: Delete Floor = Delete Rooms)
        modelBuilder.Entity<Floor>()
            .HasMany(f => f.Rooms)
            .WithOne(r => r.Floor)
            .HasForeignKey(r => r.FloorId)
            .OnDelete(DeleteBehavior.Cascade);

        OnModelCreatingPartial(modelBuilder);
    }
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
