using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[PrimaryKey("MaKho", "MaSanPham")]
[Table("TonKho")]
[Index("MaSanPham", Name = "IX_TonKho_SanPham")]
public partial class TonKho
{
    [Key]
    public int MaKho { get; set; }

    [Key]
    public int MaSanPham { get; set; }

    public int SoLuongTon { get; set; }

    public int SoLuongGiuCho { get; set; }

    public int? SoLuongKhaDung { get; set; }

    public int MucTonToiThieu { get; set; }

    [Precision(0)]
    public DateTime NgayCapNhat { get; set; }

    [ForeignKey("MaKho")]
    [InverseProperty("TonKhos")]
    public virtual Kho MaKhoNavigation { get; set; } = null!;

    [ForeignKey("MaSanPham")]
    [InverseProperty("TonKhos")]
    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
