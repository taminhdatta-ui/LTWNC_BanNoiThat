using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("PhieuNhapKho")]
[Index("MaKho", "TrangThai", "NgayTao", Name = "IX_PhieuNhapKho_Kho_TrangThai", IsDescending = new[] { false, false, true })]
[Index("MaNhaCungCap", Name = "IX_PhieuNhapKho_NhaCungCap")]
[Index("SoPhieuNhap", Name = "UQ_PhieuNhapKho_Ma", IsUnique = true)]
public partial class PhieuNhapKho
{
    [Key]
    public int MaPhieuNhap { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string SoPhieuNhap { get; set; } = null!;

    public int MaNhaCungCap { get; set; }

    public int MaKho { get; set; }

    public int NguoiTao { get; set; }

    public byte TrangThai { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TongTien { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [Precision(0)]
    public DateTime? NgayHoanTat { get; set; }

    [InverseProperty("MaPhieuNhapNavigation")]
    public virtual ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = new List<ChiTietPhieuNhap>();

    [ForeignKey("MaKho")]
    [InverseProperty("PhieuNhapKhos")]
    public virtual Kho MaKhoNavigation { get; set; } = null!;

    [ForeignKey("MaNhaCungCap")]
    [InverseProperty("PhieuNhapKhos")]
    public virtual NhaCungCap MaNhaCungCapNavigation { get; set; } = null!;

    [ForeignKey("NguoiTao")]
    [InverseProperty("PhieuNhapKhos")]
    public virtual NhanVienKho NguoiTaoNavigation { get; set; } = null!;
}
