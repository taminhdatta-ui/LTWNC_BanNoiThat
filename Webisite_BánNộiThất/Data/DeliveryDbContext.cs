using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Data;

public class DeliveryDbContext : DbContext
{
    public DeliveryDbContext(DbContextOptions<DeliveryDbContext> options) : base(options)
    {
    }

    public DbSet<GiaoHangDonHangRecord> DonHangs => Set<GiaoHangDonHangRecord>();
    public DbSet<GiaoHangChiTietDonRecord> ChiTietDons => Set<GiaoHangChiTietDonRecord>();
    public DbSet<GiaoHangLichSuRecord> LichSus => Set<GiaoHangLichSuRecord>();
    public DbSet<GiaoHangKyNhanRecord> KyNhans => Set<GiaoHangKyNhanRecord>();
    public DbSet<GiaoHangNopCodRecord> PhieuNopCods => Set<GiaoHangNopCodRecord>();
    public DbSet<GiaoHangNopCodChiTietRecord> ChiTietNopCods => Set<GiaoHangNopCodChiTietRecord>();
    public DbSet<GiaoHangSuCoRecord> SuCos => Set<GiaoHangSuCoRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GiaoHangDonHangRecord>(e =>
        {
            e.HasKey(x => x.OrderCode);
            e.HasOne(x => x.KyNhan)
                .WithOne(k => k.DonHang)
                .HasForeignKey<GiaoHangKyNhanRecord>(k => k.OrderCode)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GiaoHangChiTietDonRecord>(e =>
        {
            e.HasOne(x => x.DonHang)
                .WithMany(d => d.ChiTiets)
                .HasForeignKey(x => x.OrderCode)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GiaoHangLichSuRecord>(e =>
        {
            e.HasOne(x => x.DonHang)
                .WithMany(d => d.LichSus)
                .HasForeignKey(x => x.OrderCode)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GiaoHangKyNhanRecord>(e =>
        {
            e.HasIndex(x => x.OrderCode).IsUnique();
        });

        modelBuilder.Entity<GiaoHangNopCodChiTietRecord>(e =>
        {
            e.HasIndex(x => x.OrderCode).IsUnique();
            e.HasOne(x => x.PhieuNop)
                .WithMany(p => p.ChiTiets)
                .HasForeignKey(x => x.RemittanceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.DonHang)
                .WithMany()
                .HasForeignKey(x => x.OrderCode)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GiaoHangSuCoRecord>(e =>
        {
            e.HasOne(x => x.DonHang)
                .WithMany()
                .HasForeignKey(x => x.OrderCode)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
