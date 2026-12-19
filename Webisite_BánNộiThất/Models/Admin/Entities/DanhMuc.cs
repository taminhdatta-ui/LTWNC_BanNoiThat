using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("DanhMuc")]
[Index("MaDanhMucCha", Name = "IX_DanhMuc_Cha")]
[Index("DuongDan", Name = "UQ_DanhMuc_DuongDan", IsUnique = true)]
public partial class DanhMuc
{
    [Key]
    public int MaDanhMuc { get; set; }

    public int? MaDanhMucCha { get; set; }

    [StringLength(100)]
    public string TenDanhMuc { get; set; } = null!;

    [StringLength(150)]
    [Unicode(false)]
    public string DuongDan { get; set; } = null!;

    [StringLength(500)]
    public string? MoTa { get; set; }

    [StringLength(500)]
    [Unicode(false)]
    public string? DuongDanAnh { get; set; }

    public int ThuTuHienThi { get; set; }

    public bool HoatDong { get; set; }

    [InverseProperty("MaDanhMucChaNavigation")]
    public virtual ICollection<DanhMuc> InverseMaDanhMucChaNavigation { get; set; } = new List<DanhMuc>();

    [ForeignKey("MaDanhMucCha")]
    [InverseProperty("InverseMaDanhMucChaNavigation")]
    public virtual DanhMuc? MaDanhMucChaNavigation { get; set; }

    [InverseProperty("MaDanhMucNavigation")]
    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}
