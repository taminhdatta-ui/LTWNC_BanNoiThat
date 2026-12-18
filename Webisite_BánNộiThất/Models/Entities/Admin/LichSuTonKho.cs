using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("LichSuTonKho")]
[Index("MaKho", "MaSanPham", "NgayTao", Name = "IX_LichSuTonKho_Kho_SanPham_Ngay", IsDescending = new[] { false, false, true })]
public partial class LichSuTonKho
{
    [Key]
    public long MaGiaoDichKho { get; set; }

    public int MaKho { get; set; }

    public int MaSanPham { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string LoaiGiaoDich { get; set; } = null!;

    public int SoLuongThayDoi { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string? LoaiThamChieu { get; set; }

    public int? MaThamChieu { get; set; }

    public int? NguoiTao { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaKho")]
    [InverseProperty("LichSuTonKhos")]
    public virtual Kho MaKhoNavigation { get; set; } = null!;

    [ForeignKey("MaSanPham")]
    [InverseProperty("LichSuTonKhos")]
    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;

    [ForeignKey("NguoiTao")]
    [InverseProperty("LichSuTonKhos")]
    public virtual NguoiDung? NguoiTaoNavigation { get; set; }
}
