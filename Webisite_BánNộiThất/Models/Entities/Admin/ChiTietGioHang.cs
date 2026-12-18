using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("ChiTietGioHang")]
[Index("MaSanPham", Name = "IX_ChiTietGioHang_SanPham")]
[Index("MaGioHang", "MaSanPham", Name = "UQ_ChiTietGioHang_GioHang_SanPham", IsUnique = true)]
public partial class ChiTietGioHang
{
    [Key]
    public int MaChiTietGioHang { get; set; }

    public int MaGioHang { get; set; }

    public int MaSanPham { get; set; }

    public int SoLuong { get; set; }

    [Precision(0)]
    public DateTime NgayThem { get; set; }

    [ForeignKey("MaGioHang")]
    [InverseProperty("ChiTietGioHangs")]
    public virtual GioHang MaGioHangNavigation { get; set; } = null!;

    [ForeignKey("MaSanPham")]
    [InverseProperty("ChiTietGioHangs")]
    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
