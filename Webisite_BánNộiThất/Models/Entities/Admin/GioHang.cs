using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("GioHang")]
[Index("MaKhachHang", Name = "UQ_GioHang_MaKhachHang", IsUnique = true)]
public partial class GioHang
{
    [Key]
    public int MaGioHang { get; set; }

    public int MaKhachHang { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [Precision(0)]
    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("MaGioHangNavigation")]
    public virtual ICollection<ChiTietGioHang> ChiTietGioHangs { get; set; } = new List<ChiTietGioHang>();

    [ForeignKey("MaKhachHang")]
    [InverseProperty("GioHang")]
    public virtual KhachHang MaKhachHangNavigation { get; set; } = null!;
}
