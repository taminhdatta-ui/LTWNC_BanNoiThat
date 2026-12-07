using Microsoft.ML;
using Microsoft.ML.Data;

namespace Website_BánNộiThất.Models.ML;

/// <summary>
/// Dữ liệu đầu vào trích xuất đặc trưng nội dung sản phẩm cho pipeline ML.NET.
/// </summary>
internal sealed class ProductContentMlInput
{
    public int ProductId { get; set; }
    public string CategoryKey { get; set; } = string.Empty;
    public string ParentCategoryKey { get; set; } = string.Empty;
    public string TextCorpus { get; set; } = string.Empty;
    public string AttributeCorpus { get; set; } = string.Empty;
    public float LogPrice { get; set; }
    public float DiscountPct { get; set; }
    public float LengthCm { get; set; }
    public float WidthCm { get; set; }
    public float HeightCm { get; set; }
    public float WeightKg { get; set; }
    public float WarrantyMonths { get; set; }
}

/// <summary>
/// Vector đầu ra từ pipeline ML.NET (OneHotEncoding, TF-IDF FeaturizeText, NormalizeMinMax).
/// </summary>
internal sealed class ProductContentMlOutput
{
    public int ProductId { get; set; }
    public VBuffer<float> CategoryEncoded { get; set; }
    public VBuffer<float> ParentCategoryEncoded { get; set; }
    public VBuffer<float> TextFeatures { get; set; }
    public VBuffer<float> AttributeFeatures { get; set; }
    public float LogPriceNorm { get; set; }
    public float DiscountPctNorm { get; set; }
    public float LengthCmNorm { get; set; }
    public float WidthCmNorm { get; set; }
    public float HeightCmNorm { get; set; }
    public float WeightKgNorm { get; set; }
    public float WarrantyMonthsNorm { get; set; }
}

/// <summary>
/// Dữ liệu tương tác đánh giá tường minh (1..5 sao) cho ML.NET Matrix Factorization.
/// </summary>
internal sealed class RatingMlInput
{
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public float Label { get; set; }
}

/// <summary>
/// Kết quả dự đoán điểm sao từ mô hình Matrix Factorization.
/// </summary>
internal sealed class RatingMlPrediction
{
    public float Score { get; set; }
}

/// <summary>
/// Bản ghi sản phẩm đã chuẩn hóa đặc trưng trong bộ nhớ đệm mô hình.
/// </summary>
internal sealed class ProductProfileRecord
{
    public int MaSanPham { get; init; }
    public string MaSKU { get; init; } = string.Empty;
    public string TenSanPham { get; init; } = string.Empty;
    public string DuongDan { get; init; } = string.Empty;
    public int MaDanhMuc { get; init; }
    public int? MaDanhMucCha { get; init; }
    public string TenDanhMuc { get; init; } = string.Empty;
    public bool CategoryActive { get; init; }
    public string? MoTa { get; init; }
    public string? ChatLieu { get; init; }
    public string? MauSac { get; init; }
    public string? KichThuoc { get; init; }
    public decimal GiaBan { get; init; }
    public decimal PhanTramGiam { get; init; }
    public decimal GiaBanCuoi { get; init; }
    public byte TrangThai { get; init; }
    public DateTime NgayTao { get; init; }
    public string AnhChinh { get; init; } = string.Empty;
    public string? Model3DUrl { get; init; }
    public int TongKhaDung { get; init; }

    public bool IsRecommendable => TrangThai == 1 && CategoryActive && TongKhaDung > 0;

    // Thống kê thực tế cho độ phổ biến
    public int SoLuotMua { get; init; }
    public double WeightedPurchaseUnits { get; init; }
    public int SoDanhGia { get; init; }
    public double SaoTrungBinh { get; init; }
    public double BayesianRating { get; init; }
    public double PopularityScore { get; init; }

    // Các vector đặc trưng sinh bởi ML.NET
    public float[] CategoryVector { get; init; } = Array.Empty<float>();
    public float[] ParentCategoryVector { get; init; } = Array.Empty<float>();
    public float[] TextVector { get; init; } = Array.Empty<float>();
    public float[] AttributeVector { get; init; } = Array.Empty<float>();
    public float LogPriceNorm { get; init; }
    public float[] DimensionVector { get; init; } = Array.Empty<float>();
}

/// <summary>
/// Các thành phần độ tương đồng nội dung giữa hai sản phẩm.
/// </summary>
internal readonly record struct ContentSimilarityParts(
    double Total,
    double Category,
    double Text,
    double Attribute,
    double Price,
    double Dimension);

/// <summary>
/// Tương tác người dùng - sản phẩm tổng hợp từ đơn hàng, đánh giá và giỏ hàng.
/// </summary>
internal sealed class UserRatingRow
{
    public int UserId { get; init; }
    public int ProductId { get; init; }
    public byte Rating { get; init; }
    public DateTime CreatedAt { get; init; }
}

internal sealed class UserPurchaseRow
{
    public int UserId { get; init; }
    public int OrderId { get; init; }
    public int ProductId { get; init; }
    public int Quantity { get; init; }
    public byte OrderStatus { get; init; }
    public DateTime CreatedAt { get; init; }
}

internal sealed class UserCartRow
{
    public int UserId { get; init; }
    public int ProductId { get; init; }
    public int Quantity { get; init; }
}

/// <summary>
/// Ảnh chụp bất biến (thread-safe) của mô hình ML đã huấn luyện.
/// </summary>
internal sealed class RecommendationModelSnapshot
{
    public DateTime TrainedAtUtc { get; init; }
    public long TrainingDurationMs { get; init; }
    public bool CollaborativeFilteringEnabled { get; init; }
    public string CollaborativeFilteringGateNote { get; init; } = string.Empty;
    public string? ModelArtifactPath { get; init; }
    public double GlobalAverageRating { get; init; }
    public Dictionary<int, ProductProfileRecord> ProductsById { get; init; } = new();
    public List<ProductProfileRecord> AllProducts { get; init; } = new();
    public Dictionary<(int, int), ContentSimilarityParts> SimilarityMatrix { get; init; } = new();
    public HashSet<int> CfKnownUsers { get; init; } = new();
    public HashSet<int> CfKnownItems { get; init; } = new();
    public Dictionary<(int UserId, int ProductId), double> CfPredictions { get; init; } = new();
    public ITransformer? CfModel { get; init; }
    public object CfLock { get; } = new();
    public MLContext MlContext { get; init; } = new(42);
    public Models.Api.DatasetSummaryDto DatasetSummary { get; init; } = new();
    public List<UserRatingRow> Ratings { get; init; } = new();
    public List<UserPurchaseRow> Purchases { get; init; } = new();
    public List<UserCartRow> CartItems { get; init; } = new();
}
