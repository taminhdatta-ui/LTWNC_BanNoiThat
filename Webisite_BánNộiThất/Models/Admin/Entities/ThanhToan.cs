using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("ThanhToan")]
[Index("MaDonHang", Name = "IX_ThanhToan_DonHang")]
public partial class ThanhToan
{
    [Key]
    public int MaThanhToan { get; set; }

    public int MaDonHang { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string PhuongThucThanhToan { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal SoTien { get; set; }

    public byte TrangThai { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? MaGiaoDich { get; set; }

    [Precision(0)]
    public DateTime? NgayThanhToan { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaDonHang")]
    [InverseProperty("ThanhToans")]
    public virtual DonHang MaDonHangNavigation { get; set; } = null!;
}
