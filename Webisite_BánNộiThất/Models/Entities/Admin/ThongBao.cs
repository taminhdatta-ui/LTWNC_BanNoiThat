using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("ThongBao")]
[Index("MaNguoiDung", "DaDoc", "NgayTao", Name = "IX_ThongBao_NguoiDung_DaDoc", IsDescending = new[] { false, false, true })]
public partial class ThongBao
{
    [Key]
    public long MaThongBao { get; set; }

    public int MaNguoiDung { get; set; }

    [StringLength(200)]
    public string TieuDe { get; set; } = null!;

    [StringLength(1000)]
    public string? NoiDung { get; set; }

    public bool DaDoc { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("ThongBaos")]
    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;
}
