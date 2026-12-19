using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Website_BánNộiThất.Data;

[Table("GiaoHang_DonHang")]
public class GiaoHangDonHangRecord
{
    [Key]
    [MaxLength(50)]
    public string OrderCode { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string ShipperId { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string CustomerPhone { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string District { get; set; } = string.Empty;

    public int RouteOrder { get; set; } = 1;

    [Required, MaxLength(50)]
    public string ScheduledWindow { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Status { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal CodAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal ShippingFee { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal InstallationFee { get; set; }

    public bool RequiresInstallation { get; set; }

    [MaxLength(500)]
    public string? ProofImageUrl { get; set; }

    [Column(TypeName = "date")]
    public DateTime AssignedDate { get; set; } = DateTime.Today;

    [Column(TypeName = "date")]
    public DateTime? RescheduledDate { get; set; }

    public List<GiaoHangChiTietDonRecord> ChiTiets { get; set; } = new();
    public List<GiaoHangLichSuRecord> LichSus { get; set; } = new();
    public GiaoHangKyNhanRecord? KyNhan { get; set; }
}

[Table("GiaoHang_ChiTietDon")]
public class GiaoHangChiTietDonRecord
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string OrderCode { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Sku { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }
    public bool RequiresAssembly { get; set; }

    public GiaoHangDonHangRecord? DonHang { get; set; }
}

[Table("GiaoHang_LichSu")]
public class GiaoHangLichSuRecord
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string OrderCode { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.Now;

    [Required, MaxLength(30)]
    public string Status { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Note { get; set; } = string.Empty;

    public GiaoHangDonHangRecord? DonHang { get; set; }
}

[Table("GiaoHang_KyNhan")]
public class GiaoHangKyNhanRecord
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string OrderCode { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string ShipperId { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string ReceiverName { get; set; } = string.Empty;

    [Required]
    public string SignatureDataUrl { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? ProofImageUrl { get; set; }

    public bool AssemblyCompleted { get; set; }

    [MaxLength(500)]
    public string? DeliveryNote { get; set; }

    public DateTime DeliveredAt { get; set; } = DateTime.Now;

    public GiaoHangDonHangRecord? DonHang { get; set; }
}

[Table("GiaoHang_NopCOD")]
public class GiaoHangNopCodRecord
{
    [Key]
    [MaxLength(40)]
    public string RemittanceId { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string ShipperId { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    [Required, MaxLength(80)]
    public string Method { get; set; } = "Tiền mặt tại kho";

    [Required, MaxLength(60)]
    public string Status { get; set; } = "Chờ kế toán xác nhận";

    [MaxLength(300)]
    public string? Note { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.Now;
    public DateTime? ConfirmedAt { get; set; }

    public List<GiaoHangNopCodChiTietRecord> ChiTiets { get; set; } = new();
}

[Table("GiaoHang_NopCOD_ChiTiet")]
public class GiaoHangNopCodChiTietRecord
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(40)]
    public string RemittanceId { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string OrderCode { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal CodAmount { get; set; }

    public GiaoHangNopCodRecord? PhieuNop { get; set; }
    public GiaoHangDonHangRecord? DonHang { get; set; }
}

[Table("GiaoHang_SuCo")]
public class GiaoHangSuCoRecord
{
    [Key]
    [MaxLength(40)]
    public string IncidentId { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string OrderCode { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string ShipperId { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string IncidentType { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string NextAction { get; set; } = "Rescheduled";

    [Column(TypeName = "date")]
    public DateTime? RescheduledDate { get; set; }

    [Required, MaxLength(60)]
    public string ResolutionStatus { get; set; } = "Đang xử lý";

    public DateTime ReportedAt { get; set; } = DateTime.Now;

    public GiaoHangDonHangRecord? DonHang { get; set; }
}
