using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("KhuyenMai")]
[Index("MaCode", Name = "UQ_KhuyenMai_Ma", IsUnique = true)]
public partial class KhuyenMai
{
    [Key]
    public int MaKhuyenMai { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string MaCode { get; set; } = null!;

    [StringLength(300)]
    public string? MoTa { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string LoaiGiam { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaTriGiam { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? GiamToiDa { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DonToiThieu { get; set; }

    [Precision(0)]
    public DateTime NgayBatDau { get; set; }

    [Precision(0)]
    public DateTime NgayKetThuc { get; set; }

    public int? GioiHanSuDung { get; set; }

    public int DaSuDung { get; set; }

    public bool HoatDong { get; set; }

    [InverseProperty("MaKhuyenMaiNavigation")]
    public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
}
