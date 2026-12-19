using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("SanPham")]
[Index("MaDanhMuc", "TrangThai", Name = "IX_SanPham_DanhMuc")]
[Index("MaNhaCungCap", Name = "IX_SanPham_NhaCungCap")]
[Index("TenSanPham", Name = "IX_SanPham_Ten")]
[Index("DuongDan", Name = "UQ_SanPham_DuongDan", IsUnique = true)]
[Index("MaSku", Name = "UQ_SanPham_MaSKU", IsUnique = true)]
public partial class SanPham
{
    [Key]
    public int MaSanPham { get; set; }

    public int MaDanhMuc { get; set; }

    public int? MaNhaCungCap { get; set; }

    [Column("MaSKU")]
    [StringLength(50)]
    [Unicode(false)]
    public string MaSku { get; set; } = null!;

    [StringLength(200)]
    public string TenSanPham { get; set; } = null!;

    [StringLength(250)]
    [Unicode(false)]
    public string DuongDan { get; set; } = null!;

    public string? MoTa { get; set; }

    [StringLength(100)]
    public string? ChatLieu { get; set; }

    [StringLength(50)]
    public string? MauSac { get; set; }

    [Column(TypeName = "decimal(8, 2)")]
    public decimal? ChieuDaiCm { get; set; }

    [Column(TypeName = "decimal(8, 2)")]
    public decimal? ChieuRongCm { get; set; }

    [Column(TypeName = "decimal(8, 2)")]
    public decimal? ChieuCaoCm { get; set; }

    [Column(TypeName = "decimal(8, 2)")]
    public decimal? CanNangKg { get; set; }

    public int BaoHanhThang { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaNhap { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaBan { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal PhanTramGiam { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? GiaBanCuoi { get; set; }

    public byte TrangThai { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [Precision(0)]
    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<ChiTietGioHang> ChiTietGioHangs { get; set; } = new List<ChiTietGioHang>();

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = new List<ChiTietPhieuNhap>();

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<ChiTietPhieuXuat> ChiTietPhieuXuats { get; set; } = new List<ChiTietPhieuXuat>();

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<DanhGium> DanhGia { get; set; } = new List<DanhGium>();

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<HinhAnhSanPham> HinhAnhSanPhams { get; set; } = new List<HinhAnhSanPham>();

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<LichSuTonKho> LichSuTonKhos { get; set; } = new List<LichSuTonKho>();

    [ForeignKey("MaDanhMuc")]
    [InverseProperty("SanPhams")]
    public virtual DanhMuc MaDanhMucNavigation { get; set; } = null!;

    [ForeignKey("MaNhaCungCap")]
    [InverseProperty("SanPhams")]
    public virtual NhaCungCap? MaNhaCungCapNavigation { get; set; }

    [InverseProperty("MaSanPhamNavigation")]
    public virtual ICollection<TonKho> TonKhos { get; set; } = new List<TonKho>();
}
