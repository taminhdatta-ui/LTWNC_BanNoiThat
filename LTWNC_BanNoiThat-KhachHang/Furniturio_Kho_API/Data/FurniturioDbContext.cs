using Furniturio_Kho_API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Furniturio_Kho_API.Data;

public class FurniturioDbContext : DbContext
{
    public FurniturioDbContext(DbContextOptions<FurniturioDbContext> options) : base(options) { }

    public DbSet<VaiTro> VaiTros => Set<VaiTro>();
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<NhanVienKho> NhanVienKhos => Set<NhanVienKho>();
    public DbSet<DanhMuc> DanhMucs => Set<DanhMuc>();
    public DbSet<NhaCungCap> NhaCungCaps => Set<NhaCungCap>();
    public DbSet<SanPham> SanPhams => Set<SanPham>();
    public DbSet<HinhAnhSanPham> HinhAnhSanPhams => Set<HinhAnhSanPham>();
    public DbSet<DonHang> DonHangs => Set<DonHang>();
    public DbSet<ChiTietDonHang> ChiTietDonHangs => Set<ChiTietDonHang>();
    public DbSet<LichSuTrangThaiDonHang> LichSuTrangThaiDonHangs => Set<LichSuTrangThaiDonHang>();
    public DbSet<Kho> Khos => Set<Kho>();
    public DbSet<TonKho> TonKhos => Set<TonKho>();
    public DbSet<PhieuNhapKho> PhieuNhapKhos => Set<PhieuNhapKho>();
    public DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps => Set<ChiTietPhieuNhap>();
    public DbSet<PhieuXuatKho> PhieuXuatKhos => Set<PhieuXuatKho>();
    public DbSet<ChiTietPhieuXuat> ChiTietPhieuXuats => Set<ChiTietPhieuXuat>();
    public DbSet<LichSuTonKho> LichSuTonKhos => Set<LichSuTonKho>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TonKho>().HasKey(t => new { t.MaKho, t.MaSanPham });

        modelBuilder.Entity<SanPham>()
            .Property(p => p.GiaBanCuoi)
            .HasComputedColumnSql("CAST(ROUND(GiaBan * (100 - PhanTramGiam) / 100, 0) AS DECIMAL(18,2))", stored: true);

        modelBuilder.Entity<ChiTietDonHang>()
            .Property(d => d.ThanhTien)
            .HasComputedColumnSql("(SoLuong * DonGia)", stored: true);

        modelBuilder.Entity<TonKho>()
            .Property(t => t.SoLuongKhaDung)
            .HasComputedColumnSql("(SoLuongTon - SoLuongGiuCho)", stored: true);

        modelBuilder.Entity<ChiTietPhieuNhap>()
            .Property(c => c.ThanhTien)
            .HasComputedColumnSql("(SoLuong * DonGiaNhap)", stored: true);

        modelBuilder.Entity<NhanVienKho>()
            .HasOne(nv => nv.NguoiDung)
            .WithOne(u => u.NhanVienKho)
            .HasForeignKey<NhanVienKho>(nv => nv.MaNguoiDung);

        modelBuilder.Entity<PhieuXuatKho>()
            .HasOne(p => p.DonHang)
            .WithOne(d => d.PhieuXuatKho)
            .HasForeignKey<PhieuXuatKho>(p => p.MaDonHang);

        modelBuilder.Entity<NhanVienKho>().ToTable(tb => tb.HasTrigger("trg_NhanVienKho_KiemTraVaiTro"));
        modelBuilder.Entity<DonHang>().ToTable(tb => tb.HasTrigger("trg_DonHang_XacNhanBoiQuanTri"));
    }
}
