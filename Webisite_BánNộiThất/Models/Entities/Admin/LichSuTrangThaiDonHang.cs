using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("LichSuTrangThaiDonHang")]
[Index("MaDonHang", "NgayThayDoi", Name = "IX_LichSuTrangThaiDonHang_DonHang")]
public partial class LichSuTrangThaiDonHang
{
    [Key]
    public long MaLichSu { get; set; }

    public int MaDonHang { get; set; }

    public byte? TrangThaiCu { get; set; }

    public byte TrangThaiMoi { get; set; }

    public int? NguoiThayDoi { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [Precision(0)]
    public DateTime NgayThayDoi { get; set; }

    [ForeignKey("MaDonHang")]
    [InverseProperty("LichSuTrangThaiDonHangs")]
    public virtual DonHang MaDonHangNavigation { get; set; } = null!;

    [ForeignKey("NguoiThayDoi")]
    [InverseProperty("LichSuTrangThaiDonHangs")]
    public virtual NguoiDung? NguoiThayDoiNavigation { get; set; }
}
