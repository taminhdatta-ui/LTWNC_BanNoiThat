using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("PhieuXuatKho")]
[Index("MaKho", "TrangThai", "NgayTao", Name = "IX_PhieuXuatKho_Kho_TrangThai", IsDescending = new[] { false, false, true })]
[Index("SoPhieuXuat", Name = "UQ_PhieuXuatKho_Ma", IsUnique = true)]
[Index("MaDonHang", Name = "UQ_PhieuXuatKho_MaDonHang", IsUnique = true)]
public partial class PhieuXuatKho
{
    [Key]
    public int MaPhieuXuat { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string SoPhieuXuat { get; set; } = null!;

    public int MaDonHang { get; set; }

    public int MaKho { get; set; }

    public int NguoiTao { get; set; }

    public byte TrangThai { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [Precision(0)]
    public DateTime? NgayXuat { get; set; }

    [InverseProperty("MaPhieuXuatNavigation")]
    public virtual ICollection<ChiTietPhieuXuat> ChiTietPhieuXuats { get; set; } = new List<ChiTietPhieuXuat>();

    [ForeignKey("MaDonHang")]
    [InverseProperty("PhieuXuatKho")]
    public virtual DonHang MaDonHangNavigation { get; set; } = null!;

    [ForeignKey("MaKho")]
    [InverseProperty("PhieuXuatKhos")]
    public virtual Kho MaKhoNavigation { get; set; } = null!;

    [ForeignKey("NguoiTao")]
    [InverseProperty("PhieuXuatKhos")]
    public virtual NhanVienKho NguoiTaoNavigation { get; set; } = null!;
}
