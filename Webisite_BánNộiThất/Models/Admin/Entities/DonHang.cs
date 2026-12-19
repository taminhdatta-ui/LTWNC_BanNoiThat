using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("DonHang")]
[Index("MaKhachHang", "NgayTao", Name = "IX_DonHang_KhachHang_Ngay", IsDescending = new[] { false, true })]
[Index("TrangThaiDon", "NgayTao", Name = "IX_DonHang_TrangThai_Ngay", IsDescending = new[] { false, true })]
[Index("SoDonHang", Name = "UQ_DonHang_SoDonHang", IsUnique = true)]
public partial class DonHang
{
    [Key]
    public int MaDonHang { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string SoDonHang { get; set; } = null!;

    public int MaKhachHang { get; set; }

    public int? MaKhuyenMai { get; set; }

    [StringLength(100)]
    public string TenNguoiNhan { get; set; } = null!;

    [StringLength(15)]
    [Unicode(false)]
    public string SdtNguoiNhan { get; set; } = null!;

    [StringLength(500)]
    public string DiaChiGiaoHang { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TamTinh { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TienGiam { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal PhiVanChuyen { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TongTien { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string PhuongThucThanhToan { get; set; } = null!;

    public byte TrangThaiThanhToan { get; set; }

    public byte TrangThaiDon { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [StringLength(500)]
    public string? LyDoHuy { get; set; }

    public int? NguoiXacNhan { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [Precision(0)]
    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("MaDonHangNavigation")]
    public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

    [InverseProperty("MaDonHangNavigation")]
    public virtual GiaoHang? GiaoHang { get; set; }

    [InverseProperty("MaDonHangNavigation")]
    public virtual ICollection<LichSuTrangThaiDonHang> LichSuTrangThaiDonHangs { get; set; } = new List<LichSuTrangThaiDonHang>();

    [ForeignKey("MaKhachHang")]
    [InverseProperty("DonHangs")]
    public virtual KhachHang MaKhachHangNavigation { get; set; } = null!;

    [ForeignKey("MaKhuyenMai")]
    [InverseProperty("DonHangs")]
    public virtual KhuyenMai? MaKhuyenMaiNavigation { get; set; }

    [ForeignKey("NguoiXacNhan")]
    [InverseProperty("DonHangs")]
    public virtual NguoiDung? NguoiXacNhanNavigation { get; set; }

    [InverseProperty("MaDonHangNavigation")]
    public virtual PhieuXuatKho? PhieuXuatKho { get; set; }

    [InverseProperty("MaDonHangNavigation")]
    public virtual ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();
}
