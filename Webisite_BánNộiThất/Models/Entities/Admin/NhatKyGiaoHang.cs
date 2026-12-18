using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("NhatKyGiaoHang")]
[Index("MaGiaoHang", "NgayTao", Name = "IX_NhatKyGiaoHang_GiaoHang")]
public partial class NhatKyGiaoHang
{
    [Key]
    public long MaNhatKy { get; set; }

    public int MaGiaoHang { get; set; }

    public byte TrangThai { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    public int? NguoiTao { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaGiaoHang")]
    [InverseProperty("NhatKyGiaoHangs")]
    public virtual GiaoHang MaGiaoHangNavigation { get; set; } = null!;

    [ForeignKey("NguoiTao")]
    [InverseProperty("NhatKyGiaoHangs")]
    public virtual NguoiDung? NguoiTaoNavigation { get; set; }
}
