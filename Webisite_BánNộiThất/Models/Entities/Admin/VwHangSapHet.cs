using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Keyless]
public partial class VwHangSapHet
{
    public int MaKho { get; set; }

    [StringLength(100)]
    public string TenKho { get; set; } = null!;

    public int MaSanPham { get; set; }

    [Column("MaSKU")]
    [StringLength(50)]
    [Unicode(false)]
    public string MaSku { get; set; } = null!;

    [StringLength(200)]
    public string TenSanPham { get; set; } = null!;

    public int SoLuongTon { get; set; }

    public int SoLuongGiuCho { get; set; }

    public int? SoLuongKhaDung { get; set; }

    public int MucTonToiThieu { get; set; }
}
