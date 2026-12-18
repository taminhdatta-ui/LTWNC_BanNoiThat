using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("ChiTietDonHang")]
[Index("MaSanPham", Name = "IX_ChiTietDonHang_SanPham")]
[Index("MaDonHang", "MaSanPham", Name = "UQ_ChiTietDonHang_DonHang_SanPham", IsUnique = true)]
public partial class ChiTietDonHang
{
    [Key]
    public int MaChiTietDon { get; set; }

    public int MaDonHang { get; set; }

    public int MaSanPham { get; set; }

    [StringLength(200)]
    public string TenSanPham { get; set; } = null!;

    public int SoLuong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DonGia { get; set; }

    [Column(TypeName = "decimal(29, 2)")]
    public decimal? ThanhTien { get; set; }

    [ForeignKey("MaDonHang")]
    [InverseProperty("ChiTietDonHangs")]
    public virtual DonHang MaDonHangNavigation { get; set; } = null!;

    [ForeignKey("MaSanPham")]
    [InverseProperty("ChiTietDonHangs")]
    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
