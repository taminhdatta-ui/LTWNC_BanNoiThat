using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Keyless]
public partial class VwDonCanChuanBi
{
    public int MaDonHang { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string SoDonHang { get; set; } = null!;

    public byte TrangThaiDon { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    public int MaSanPham { get; set; }

    [StringLength(200)]
    public string TenSanPham { get; set; } = null!;

    public int SoLuong { get; set; }

    public int? MaPhieuXuat { get; set; }

    public int? MaKho { get; set; }

    public byte? TrangThaiPhieuXuat { get; set; }
}
