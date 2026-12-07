# Tài liệu Tích hợp Machine Learning — Hệ thống Gợi ý Sản phẩm Furniturio

> **Giai đoạn:** Giai đoạn 7 — Tích hợp Machine Learning vào Website  
> **Dự án:** Furniturio (`Website_BánNộiThất`, ASP.NET Core 10.0 MVC + RESTful API + SQL Server)  
> **Thư viện ML:** `Microsoft.ML` `5.0.0` & `Microsoft.ML.Recommender` `0.23.0`  
> **Ngày ghi nhận số liệu:** 07/12/2026 (dữ liệu thực tế từ `QuanLyNoiThatDB`, **không tạo dữ liệu giả**)

---

## 1. Mục đích tích hợp Machine Learning

Hệ thống gợi ý sản phẩm thông minh (Smart Product Recommendation System) được tích hợp trực tiếp vào mã nguồn hiện tại của website bán nội thất **Furniturio** nhằm:

1. **Cá nhân hóa trải nghiệm mua sắm:** Phân tích lịch sử mua hàng (`DonHang`, `ChiTietDonHang`), lịch sử đánh giá (`DanhGia`), giỏ hàng hiện tại (`ChiTietGioHang`) và danh mục ưa thích của từng khách hàng để đề xuất những sản phẩm chưa từng trải nghiệm phù hợp nhất.
2. **Hỗ trợ khám phá sản phẩm tương tự:** Khi khách hàng xem chi tiết một mẫu nội thất, tự động gợi ý các mẫu có đặc điểm gần nhất về danh mục, tên/mô tả tiếng Việt, chất liệu, màu sắc, tầm giá và kích thước.
3. **Xếp hạng sản phẩm phổ biến khách quan:** Thay thế cách sắp xếp cảm tính bằng điểm phổ biến có trọng số thực tế (số lượt mua, số lượt đánh giá và điểm đánh giá trung bình làm mượt theo Bayesian).
4. **Đảm bảo tính toàn vẹn hệ thống hiện có:** Không xây dựng lại dự án, không thay đổi cấu trúc bảng CSDL (`QuanLyNoiThatDB`), không ảnh hưởng các chức năng đăng nhập, sản phẩm, đánh giá, giỏ hàng, đặt hàng, kho và giao hàng đã hoàn thiện ở các giai đoạn trước.
5. **Hoạt động an toàn & bền vững:** Chỉ gợi ý sản phẩm đang kinh doanh (`TrangThai = 1`), thuộc danh mục đang hoạt động (`HoatDong = 1`) và còn tồn kho khả dụng (`SoLuongKhaDung > 0`); tự động hạ cấp khi gặp người dùng mới (cold-start), sản phẩm chưa có đánh giá, hoặc khi mô hình gặp lỗi tạm thời.

---

## 2. Kiến trúc hệ thống

Thay vì triển khai thêm một backend Python độc lập gây phức tạp vận hành, toàn bộ pipeline Machine Learning được tích hợp **trực tiếp trong ASP.NET Core (C#)** bằng **ML.NET**, tái sử dụng trực tiếp `FurniturioDbContext`, các entity (`SanPham`, `DanhMuc`, `DonHang`, `ChiTietDonHang`, `DanhGia`, `TonKho`, `ChiTietGioHang`), `ProductImageHelper`, `AuthService`, cơ chế xác thực `SmartAuth` (Cookie + JWT Bearer) và chuẩn phản hồi `ApiResponse<T>`.

```mermaid
flowchart TD
    DB[("SQL Server LocalDB\nQuanLyNoiThatDB\n(28 bảng, không đổi schema)")]

    subgraph ML["Tầng Machine Learning (Singleton Thread-Safe)"]
        PP["VietnameseTextPreprocessor\n(Unicode FormC, giữ dấu TV, stop words)"]
        RS["RecommendationService\n(IRecommendationService)"]
        CB["Content-Based Pipeline (ML.NET)\nOneHotEncoding + TF-IDF n-gram 1..2 + NormalizeMinMax"]
        CF["Collaborative Filtering (ML.NET)\nMatrixFactorizationTrainer (Bias-Adjusted)\nCó cổng kiểm tra dữ liệu"]
        POP["Bayesian Popularity Scorer\nLượt mua + Số đánh giá + Bayesian Rating"]
        SNAP["RecommendationModelSnapshot\n(Bất biến trong RAM + TTL 10 phút\n+ Fingerprint phát hiện đổi dữ liệu)"]
        ART["App_Data/furniturio-mf-model.zip\n(Artifact mô hình ML.NET)"]
        EVAL["RecommendationEvaluator\n(5-Fold CV, Holdout 80/20, LOO, Coherence)"]
    end

    subgraph API["Tầng RESTful API & MVC"]
        RAPI["RecommendationsApiController\n/api/recommendations/*"]
        PC["ProductsController.Detail\n(SSR fallback trong noscript)"]
    end

    subgraph UI["Tầng Giao diện (Tái sử dụng .fn-product-card)"]
        HOME["Trang chủ\nSản phẩm dành cho bạn + tab Phổ biến"]
        DETAIL["Trang chi tiết SP\nSản phẩm tương tự (% phù hợp)"]
        PROFILE["Trang cá nhân\nGợi ý theo lịch sử mua hàng"]
        JS["furniturio.js\ninitRecommendationWidgets()\nSkeleton loading, Empty state, XSS-safe"]
    end

    DB --> RS
    RS --> PP --> CB
    RS --> CF --> ART
    RS --> POP
    CB --> SNAP
    CF --> SNAP
    POP --> SNAP
    SNAP --> EVAL
    SNAP --> RAPI
    SNAP --> PC
    RAPI --> JS
    JS --> HOME
    JS --> DETAIL
    JS --> PROFILE
    PC --> DETAIL
```

### Danh sách thành phần bổ sung / cập nhật

| Tệp | Vai trò | Loại |
|---|---|---|
| `Website_BánNộiThất.csproj` | Thêm `Microsoft.ML` `5.0.0` và `Microsoft.ML.Recommender` `0.23.0` | Cập nhật |
| `Models/Api/RecommendationDtos.cs` | Các DTO đầu ra JSON (kế thừa `ProductSummaryDto`, không chứa PII) | Mới |
| `Models/ML/RecommendationMlModels.cs` | Schema input/output ML.NET và `RecommendationModelSnapshot` bất biến | Mới |
| `Services/IRecommendationService.cs` | Interface dịch vụ Machine Learning | Mới |
| `Services/VietnameseTextPreprocessor.cs` | Chuẩn hóa văn bản tiếng Việt giữ dấu, gộp đơn vị đo, lọc stop words | Mới |
| `Services/RecommendationService.cs` | Tải dữ liệu, huấn luyện, cache theo fingerprint, sinh gợi ý Hybrid/CB/Popular | Mới |
| `Services/RecommendationEvaluator.cs` | Đánh giá offline (MAE/RMSE 5-Fold CV, Precision/Recall/MAP/NDCG/Coverage@K) | Mới |
| `Controllers/Api/RecommendationsApiController.cs` | Các RESTful API `/api/recommendations/*` kèm phân quyền và validation | Mới |
| `Program.cs` | Đăng ký DI Singleton `IRecommendationService` và warmup khi khởi động | Cập nhật |
| `Controllers/ProductsController.cs` | Dùng `IRecommendationService` cho `RelatedProducts` (SSR `<noscript>`) | Cập nhật |
| `Views/Shared/_ProductCard.cshtml` | Partial tái sử dụng thẻ `.fn-product-card` | Mới |
| `Views/Home/Index.cshtml` | Khu vực **Sản phẩm dành cho bạn** (kèm tab **Phổ biến**) | Cập nhật |
| `Views/Products/Detail.cshtml` | Nâng cấp khu vực cuối trang thành **Sản phẩm tương tự** (ML) | Cập nhật |
| `Views/Account/Profile.cshtml` | Khu vực **Gợi ý dựa trên lịch sử mua hàng** | Cập nhật |
| `wwwroot/css/furniturio.css` | CSS cho badge thuật toán, lý do gợi ý, skeleton loading, responsive mobile | Cập nhật |
| `wwwroot/js/furniturio.js` | `initRecommendationWidgets()` (fetch API, escape HTML chống XSS, fallback) | Cập nhật |
| `.gitignore` | Bỏ qua artifact runtime `App_Data/*.zip` | Cập nhật |

---

## 3. Dữ liệu sử dụng (Khảo sát thực tế)

Kết quả khảo sát trực tiếp trên cơ sở dữ liệu `QuanLyNoiThatDB` (`(localdb)\MSSQLLocalDB`, gồm 28 bảng):

### 3.1. Tổng quan số lượng bản ghi

| Bảng / Nhóm dữ liệu | Số bản ghi thực tế | Ghi chú chất lượng dữ liệu |
|---|---|---|
| `VaiTro` | 4 | `QuanTri`, `KhachHang`, `NhanVienGiaoHang`, `NhanVienKho` |
| `NguoiDung` | 20 | Gồm 17 `KhachHang`, 1 `QuanTri`, 1 `NhanVienKho`, 1 `NhanVienGiaoHang` |
| `KhachHang` | 17 | 7 khách có đánh giá; 2 khách có đơn hàng; 10 tài khoản test chưa có tương tác |
| `DanhMuc` | 8 | Tất cả đang hoạt động (`HoatDong = 1`), cấu trúc phẳng (`MaDanhMucCha = NULL`) |
| `SanPham` | 12 | 12/12 đang kinh doanh (`TrangThai = 1`), 0 ngừng bán |
| `TonKho` | 12 | 12/12 sản phẩm còn tồn kho khả dụng (từ `4` đến `32` sản phẩm) |
| `HinhAnhSanPham` | 19 | 12/12 sản phẩm có ảnh hợp lệ trên đĩa |
| `DonHang` | 4 | 4 đơn hợp lệ (`TrangThaiDon <= 5`), chỉ **1** đơn hoàn thành (`TrangThaiDon = 5`) |
| `ChiTietDonHang` | 5 | Tổng 5 sản phẩm đã đặt từ **2** khách hàng (`ID 2`, `ID 3`) trên **4** sản phẩm (`ID 2, 3, 6, 10`) |
| `DanhGia` | 55 | 55/55 hiển thị (`HienThi = 1`), từ **7** khách hàng trên **11/12** sản phẩm |
| `ChiTietGioHang` | 0 | Hiện chưa có sản phẩm nằm trong giỏ hàng |
| Dữ liệu lượt xem (`LuotXem`) | **Không có** | CSDL chưa có cột/bảng clickstream ghi nhận lượt xem sản phẩm |

### 3.2. Phân bố sản phẩm theo danh mục & dữ liệu khuyết thiếu

| Danh mục | Số sản phẩm | Mã SKU |
|---|---|---|
| Sofa (`1`) | 3 | `SF-001`, `SF-002`, `SF-003` |
| Ghế (`6`) | 3 | `GH-001`, `GH-002`, `GH-003` |
| Bàn ăn (`2`) | 1 | `BA-001` |
| Giường ngủ (`3`) | 1 | `GN-001` |
| Tủ quần áo (`4`) | 1 | `TQ-001` |
| Bàn làm việc (`5`) | 1 | `BL-001` |
| Đèn (`7`) | 1 | `DN-001` (**0 đánh giá — item cold-start**) |
| Kệ & Tủ TV (`8`) | 1 | `KE-001` |

- **Thiếu mô tả (`MoTa = NULL`):** **5/12** sản phẩm (`ID 1–5`: `SF-001`, `BA-001`, `GN-001`, `TQ-001`, `BL-001`) chưa có mô tả chi tiết; 7/12 sản phẩm (`ID 6–12`) có mô tả tiếng Việt dài 70–133 ký tự.
- **Thuộc tính cấu trúc đầy đủ:** 12/12 sản phẩm đều có `TenSanPham`, `MaDanhMuc`, `ChatLieu`, `MauSac`, `ChieuDaiCm`, `ChieuRongCm`, `ChieuCaoCm`, `CanNangKg`, `GiaBan`, `PhanTramGiam`, `GiaBanCuoi`, `BaoHanhThang`.
- **Cột phương sai bằng 0:** `BaoHanhThang = 12` giống nhau ở cả 12 sản phẩm (cần chuẩn hóa an toàn để tránh chia cho 0 / `NaN`).

### 3.3. Phân bố ma trận đánh giá (`DanhGia`)

- **Phân bố số sao:** `1★`: 2 | `2★`: 4 | `3★`: 10 | `4★`: 20 | `5★`: 19 — Điểm trung bình toàn cục $C = \frac{215}{55} \approx 3.9091$.
- **Mật độ ma trận toàn bộ** ($17 \times 12 = 204$ ô): $55 / 204 = 26.96\%$.
- **Mật độ ma trận con có đánh giá** ($7 \times 11 = 77$ ô): $55 / 77 = 71.43\%$.
- **Thiên lệch thang điểm cá nhân:** `khach1` (`ID 2`) đánh giá `5.00★` cho cả 7 sản phẩm (độ lệch chuẩn = 0); `khach2` (`ID 3`) trung bình `4.88★`; ngược lại `khach6` (`ID 4009`) trung bình `2.75★` và `khach7` (`ID 4010`) trung bình `2.57★`.

### 3.4. Đánh giá mức độ đủ dữ liệu

| Khía cạnh | Mức độ sẵn sàng | Kết luận kỹ thuật |
|---|---|---|
| Nội dung & thuộc tính sản phẩm | **Đủ (100% SP có thuộc tính)** | Phù hợp triển khai **Content-Based Filtering** làm trụ cột chính; xử lý thiếu `MoTa` bằng tên, danh mục, chất liệu, màu sắc. |
| Lịch sử mua hàng (`DonHang`) | **Rất ít (4 đơn / 2 khách)** | **Không đủ** để huấn luyện Collaborative Filtering thuần theo mua hàng; chỉ dùng làm tín hiệu sở thích (trọng số dương mạnh) trong hồ sơ cá nhân và tính độ phổ biến. |
| Đánh giá tường minh (`DanhGia`) | **Nhỏ nhưng dày ở nhóm con (55 / 7×11)** | Đủ ngưỡng tối thiểu để bật **Matrix Factorization có điều chuẩn mạnh** (`rank = 4`, `lambda = 0.2`) làm thành phần bổ trợ trong **Hybrid**, nhưng không đủ lớn để dùng độc lập. |

---

## 4. Thuật toán được lựa chọn

Hệ thống áp dụng kiến trúc **Hybrid Recommendation thích ứng (Adaptive Hybrid)** kết hợp 3 thành phần:

### 4.1. Content-Based Filtering (Trụ cột chính — ML.NET)

Với mỗi sản phẩm $i$, trích xuất 5 nhóm đặc trưng thông qua pipeline `ML.NET`:

1. **Danh mục ($s_{\text{cat}}$):** `OneHotEncoding` trên `MaDanhMuc` (khớp chính xác = `1.0`) và `MaDanhMucCha` (cùng danh mục cha = `0.5`).
2. **Ngữ liệu văn bản ($s_{\text{text}}$):** `FeaturizeText` (Word TF-IDF n-gram `1..2`, chuẩn hóa `L2`, giữ nguyên dấu tiếng Việt) trên chuỗi `2 × TenSanPham + TenDanhMuc + MoTa`. Đo bằng **Cosine Similarity**.
3. **Thuộc tính chất liệu & màu sắc ($s_{\text{attr}}$):** `FeaturizeText` (Word TF-IDF n-gram `1..2`, chuẩn hóa `L2`) trên `ChatLieu + MauSac`. Đo bằng **Cosine Similarity**.
4. **Khoảng cách giá ($s_{\text{price}}$):** Chuẩn hóa Min-Max trên $\ln(1 + \text{GiaBanCuoi})$ (dùng thang log để phản ánh đúng tỉ lệ giá giữa 1,3 triệu và 11,2 triệu VNĐ), tính tương đồng bằng hàm RBF:
   $$s_{\text{price}}(i, j) = \exp\!\left(-\frac{|\hat{p}_i - \hat{p}_j|}{0.45}\right)$$
5. **Kích thước, khối lượng & thông số số ($s_{\text{dim}}$):** Chuẩn hóa Min-Max trên `ChieuDaiCm`, `ChieuRongCm`, `ChieuCaoCm`, `CanNangKg`, `PhanTramGiam`, `BaoHanhThang`, tính bằng khoảng cách RMS-RBF:
   $$s_{\text{dim}}(i, j) = \exp\!\left(-\frac{\sqrt{\frac{1}{m}\sum_{k=1}^{m}(\hat{d}_{ik}-\hat{d}_{jk})^2}}{0.55}\right)$$

> **Lý do dùng RBF thay vì Cosine cho đặc trưng số:** Với vector số Min-Max dương (ví dụ giá thấp `[0.1, 0.1]` và giá cao `[0.9, 0.9]`), Cosine Similarity vẫn cho ra `1.0` do cùng hướng, trong khi RBF phản ánh đúng mức độ gần nhau về giá và kích thước.

**Công thức độ tương đồng nội dung tổng hợp:**

$$s_{\text{CB}}(i, j) = 0.30\,s_{\text{cat}} + 0.25\,s_{\text{text}} + 0.20\,s_{\text{attr}} + 0.15\,s_{\text{price}} + 0.10\,s_{\text{dim}} \in [0, 1]$$

Ngưỡng lọc tối thiểu mặc định cho gợi ý sản phẩm tương tự: `DefaultMinSimilarity = 0.08` (có thể cấu hình qua query `minSimilarity`).

### 4.2. Collaborative Filtering (Bổ trợ có cổng kiểm tra — ML.NET Matrix Factorization)

**Cổng kiểm tra dữ liệu (Data-Sufficiency Gate):** Chỉ kích hoạt khi đồng thời thỏa:
- Số khách hàng có đánh giá $\ge 5$ (hiện có **7**)
- Số sản phẩm có đánh giá $\ge 5$ (hiện có **11**)
- Tổng số đánh giá hợp lệ $\ge 20$ (hiện có **55**)

Nếu dữ liệu chưa đạt ngưỡng, hệ thống tự động tắt CF và chạy hoàn toàn bằng Content-Based + Popularity.

**Mô hình:** Bias-Adjusted Matrix Factorization (`Microsoft.ML.Recommender` — `MatrixFactorizationTrainer`):
1. Tính trung bình toàn cục $\mu$ và độ lệch có làm mượt (`damping = 2.0`) cho từng user $b_u$ và item $b_i$:
   $$b_u = \frac{\sum_{i \in I_u}(r_{ui} - \mu)}{|I_u| + 2}, \qquad b_i = \frac{\sum_{u \in U_i}(r_{ui} - \mu)}{|U_i| + 2}$$
2. Huấn luyện `MatrixFactorizationTrainer` (tối ưu SGD đơn luồng `NumberOfThreads = 1`, `seed = 42` để tái lập kết quả chính xác) trên phần dư $e_{ui} = r_{ui} - (\mu + b_u + b_i)$ với siêu tham số phù hợp dữ liệu nhỏ:
   - `ApproximationRank = 4`
   - `NumberOfIterations = 40`
   - `LearningRate = 0.05`
   - `Lambda = 0.2` (điều chuẩn L2 mạnh giảm overfitting)
3. Dự đoán điểm sao: $\hat{r}_{u,j} = \text{clamp}(\mu + b_u + b_j + \hat{e}_{u,j},\; 1,\; 5)$, chuẩn hóa về $[0, 1]$ bằng $s_{\text{CF}}(u, j) = \frac{\hat{r}_{u,j} - 1}{4}$.

### 4.3. Bayesian Popularity Scoring (Sản phẩm phổ biến & Cold-Start Fallback)

Dùng công thức trung bình có trọng số kiểu IMDB/Bayesian với tham số làm mượt $m = 3$:

$$R_{\text{bayes}}(i) = \frac{v_i \cdot R_i + m \cdot C}{v_i + m}$$

Trong đó $v_i$ là số đánh giá hiển thị của sản phẩm $i$, $R_i$ là điểm sao trung bình và $C$ là trung bình toàn cục (`3.9091`).

**Điểm phổ biến tổng hợp:**

$$s_{\text{pop}}(i) = 0.40 \cdot \frac{\ln(1 + q_i)}{\max_k \ln(1 + q_k)} + 0.35 \cdot \frac{R_{\text{bayes}}(i)}{5.0} + 0.25 \cdot \frac{\ln(1 + v_i)}{\max_k \ln(1 + v_k)}$$

Trong đó $q_i$ là tổng số lượng mua có trọng số từ đơn hàng hợp lệ (`TrangThaiDon <= 5`, đơn hoàn thành `= 5` nhân `1.2`, đơn đang xử lý `0..4` nhân `0.9`).

### 4.4. Hồ sơ người dùng & Trộn điểm Hybrid thích ứng (`For You`)

Hệ thống tổng hợp tương tác trực tiếp của người dùng hiện tại:
- **Mua hàng (`TrangThaiDon <= 5`):** `1.2` (hoàn thành) hoặc `0.9` (đang xử lý) × hệ số số lượng $(1 + 0.2\min(\text{qty}-1, 3))$ × suy giảm thời gian $\frac{1}{1 + \Delta\text{days}/180}$.
- **Đánh giá (`HienThi = 1`):** `5★ → +1.0`, `4★ → +0.65`, `3★ → +0.15`, `2★ → -0.5`, `1★ → -0.8`.
- **Giỏ hàng (`ChiTietGioHang`):** `+0.4` (tín hiệu quan tâm ngầm).

Điểm Content-Based của ứng viên $j$ (loại bỏ toàn bộ sản phẩm người dùng đã mua/đánh giá/thêm giỏ):
- Có cả tín hiệu dương & âm: $\text{clamp}(\bar{s}_{\text{pos}} - 0.35\,\bar{s}_{\text{neg}},\; 0,\; 1)$
- Chỉ có tín hiệu dương: $\bar{s}_{\text{pos}}$
- Chỉ có tín hiệu âm (người dùng chỉ đánh giá 1–2★): $1 - \bar{s}_{\text{neg}}$ (tránh đề xuất mẫu giống sản phẩm bị chê)

**Chiến lược trộn điểm thích ứng:**

| Trường hợp | Chiến lược (`strategy`) | Công thức |
|---|---|---|
| User có lịch sử & cặp `(u, j)` có dự đoán CF | `Hybrid` | $0.55\,s_{\text{CB}} + 0.30\,s_{\text{CF}} + 0.15\,s_{\text{pop}}$ |
| User có lịch sử, nhưng user/item là cold-start với CF (vd: `DN-001`) | `ContentBased` | $0.80\,s_{\text{CB}} + 0.20\,s_{\text{pop}}$ |
| Khách mới (0 tương tác) & `includePopularFallback = true` | `PopularityFallback` | $s_{\text{pop}}$ |
| Khách mới & `includePopularFallback = false` (Trang cá nhân) | `None` | Trả danh sách rỗng kèm `notice` |

---

## 5. Quy trình tiền xử lý và huấn luyện

1. **Tải dữ liệu (`AsNoTracking`):** Đọc `SanPham`, `DanhMuc`, `HinhAnhSanPham`, `TonKho`, `DanhGia` (`HienThi = 1`), `ChiTietDonHang` (`TrangThaiDon <= 5`), `ChiTietGioHang`.
2. **Xử lý giá trị khuyết thiếu (Imputation):**
   - Các cột số (`ChieuDaiCm`, `ChieuRongCm`, `ChieuCaoCm`, `CanNangKg`) nếu `NULL` được điền bằng **trung vị (median)** của danh mục sản phẩm.
   - `MoTa = NULL` được xử lý thành chuỗi rỗng; ngữ liệu vẫn giữ được từ khóa từ `TenSanPham` (lặp ×2), `TenDanhMuc`, `ChatLieu` và `MauSac`.
   - Giá trị `NaN`/`Infinity` phát sinh từ cột hằng số (`BaoHanhThang = 12`) được chuẩn hóa về `0.0f` qua `SanitizeFinite()`.
3. **Tiền xử lý văn bản tiếng Việt (`VietnameseTextPreprocessor`):**
   - Chuẩn hóa Unicode `FormC` và chuyển chữ thường theo locale `vi-VN`.
   - Gộp đơn vị đo (`180 cm` → `180cm`).
   - Loại bỏ ký tự đặc biệt, từ đơn 1 ký tự (trừ chữ số) và 48 stop words tiếng Việt phổ biến.
   - **Giữ nguyên dấu tiếng Việt (`KeepDiacritics = true`):** Tránh gộp nhầm ngữ nghĩa thực tế trong chính dữ liệu Furniturio (ví dụ **`đèn`** trong *Đèn sàn Lumi* và **`đen`** trong màu *Đen nhám* / *Bàn Loft Đen*, hay `bàn`/`bán`, `gỗ`/`gõ`).
4. **Huấn luyện ML.NET & Lưu ảnh chụp thread-safe:**
   - Chạy warmup tự động khi khởi động ứng dụng (`Program.cs`).
   - Lưu trước ma trận tương đồng cặp sản phẩm và bảng dự đoán CF vào `RecommendationModelSnapshot` bất biến trong RAM (tránh lỗi race condition do `PredictionEngine` của ML.NET không thread-safe).
   - Đồng thời xuất artifact ML.NET tại `App_Data/furniturio-mf-model.zip` (~4.143 bytes).
   - Thời gian huấn luyện thực tế: ~`2.147 ms` lần đầu (gồm JIT cold-start) và ~`386 ms` cho mỗi lần `retrain` kế tiếp.
5. **Tự động cập nhật & lọc khả dụng thời gian thực:**
   - Bộ nhớ đệm có `TTL = 10 phút` kết hợp khóa `SemaphoreSlim` chống huấn luyện trùng lặp.
   - Cơ chế **Data Fingerprint** nhẹ kiểm tra tổng số sản phẩm, số sản phẩm hoạt động, `NgayCapNhat`, tổng tồn kho, số/tổng sao đánh giá và số lượng đơn hợp lệ — tự động huấn luyện lại khi dữ liệu DB thay đổi.
   - Mỗi lần truy vấn gợi ý đều đối chiếu trạng thái khả dụng thực tế trong DB (`TrangThai = 1`, `DanhMuc.HoatDong = 1`, `SoLuongKhaDung > 0`), đảm bảo **không bao giờ** gợi ý sản phẩm vừa ngừng kinh doanh hoặc vừa hết hàng.
6. **Chịu lỗi (Graceful Degradation):** Mọi ngoại lệ trong quá trình huấn luyện/dự đoán đều được bắt, ghi log qua `ILogger`, giữ lại snapshot cũ (nếu có) hoặc trả `RecommendationResultDto` rỗng với `isModelTrained = false` và `notice` thân thiện — website không bao giờ bị lỗi trang.

---

## 6. Cách tích hợp vào website

Toàn bộ giao diện giữ nguyên hệ thống màu ngọc lục bảo (`#006436`, `#17533f`, `#edf7f1`) & vàng (`#f6b800`), tái sử dụng lớp thẻ `.fn-product-card` hiện có và bổ sung partial dùng chung `Views/Shared/_ProductCard.cshtml`.

| Vị trí | Tệp View | Endpoint gọi | Hành vi hiển thị |
|---|---|---|---|
| **Trang chủ** | `Views/Home/Index.cshtml` (`#home-rec-section`) | Khách hàng: `/api/recommendations/for-you?limit=4&includePopularFallback=true`<br>Khách vãng lai / NV: `/api/recommendations/popular?limit=4` | Hiển thị tiêu đề **"Sản phẩm dành cho bạn"**, badge thuật toán (`Hybrid ML` / `Phổ biến · Khách mới` / `Phổ biến nhất`), pill danh mục quan tâm, lý do gợi ý, và 2 tab chuyển **Dành cho bạn / Phổ biến** (với khách hàng). Khách chưa đăng nhập thấy lời mời đăng nhập để cá nhân hóa. |
| **Trang chi tiết sản phẩm** | `Views/Products/Detail.cshtml` (`#detail-similar-section`) | `/api/recommendations/similar/{id}?limit=4` | Nâng cấp khu vực cuối trang thành **"Sản phẩm tương tự"**, hiển thị badge `Content-Based ML`, nhãn **`XX% phù hợp`** ở góc phải ảnh, lý do tương đồng ngắn gọn, kèm `<noscript>` SSR từ `ProductsController.Detail`. |
| **Trang cá nhân** | `Views/Account/Profile.cshtml` (`#profile-rec-section`) | `/api/recommendations/for-you?limit=4&includePopularFallback=false` | Hiển thị **"Gợi ý dựa trên lịch sử mua hàng"** nếu khách hàng đã có đơn/đánh giá/giỏ hàng. Nếu là khách mới chưa có dữ liệu, hiển thị thông báo rỗng thân thiện kèm nút **"Xem sản phẩm phổ biến"** để tải `/popular` ngay tại chỗ. |

**Trải nghiệm & bảo mật giao diện (`furniturio.js` + `furniturio.css`):**
- **Trạng thái loading:** Hiển thị 4 thẻ skeleton shimmer (`.fn-rec-skeleton`, đúng tỉ lệ ảnh `4:3`) trong lúc gọi API để tránh giật bố cục (CLS).
- **Trạng thái rỗng / lỗi:** Hiển thị thông báo rõ ràng kèm nút **Thử lại** khi mất kết nối/API lỗi; ảnh lỗi tự động chuyển về `/images/products/placeholder.svg`.
- **Chống XSS:** Mọi chuỗi từ API (`tenSanPham`, `tenDanhMuc`, `chatLieu`, `lyDoGoiY`, `preferredCategories`) đều được escape bằng `escapeHtmlRec()`, URL ảnh kiểm tra qua `sanitizeImgUrlRec()`.
- **Responsive Mobile (`@media (max-width: 575.98px)`):** Lưới 2 cột (`col-6`), giới hạn 2 dòng tiêu đề (`-webkit-line-clamp: 2`), thu gọn padding/cỡ chữ/badge hợp lý, không tràn ngang.

---

## 7. API liên quan

Tất cả endpoint đều trả về JSON theo chuẩn thống nhất `ApiResponse<T>` (`success`, `message`, `data`, `errors`), hỗ trợ xác thực `SmartAuth` (**JWT Bearer** hoặc **Cookie**) và đã được đăng ký tự động trên **Swagger** (`/swagger`).

| Method | Endpoint | Quyền truy cập | Query Params | Mô tả |
|---|---|---|---|---|
| `GET` | `/api/recommendations/for-you` | `KhachHang` (`401`/`403`) | `limit` (1–20, mặc định `4`), `includePopularFallback` (mặc định `true`), `includeBreakdown` (mặc định `false`) | Gợi ý cá nhân hóa cho khách hàng đang đăng nhập |
| `GET` | `/api/recommendations/similar/{productId}` | Công khai | `limit` (1–20, mặc định `4`), `minSimilarity` (0.0–1.0), `includeBreakdown` | Gợi ý sản phẩm tương tự theo Content-Based ML |
| `GET` | `/api/recommendations/popular` | Công khai | `limit` (1–20, mặc định `8`), `includeBreakdown` | Danh sách sản phẩm phổ biến (Bayesian) |
| `GET` | `/api/recommendations/model-info` | `QuanTri` (`401`/`403`) | — | Xem trạng thái huấn luyện & báo cáo đánh giá ML |
| `POST` | `/api/recommendations/retrain` | `QuanTri` (`401`/`403`) | — | Huấn luyện lại và đánh giá lại mô hình ML |

### Chính sách bảo vệ quyền riêng tư (Zero-PII)
Các DTO gợi ý (`RecommendationResultDto`, `RecommendedProductDto`, `UserInteractionSummaryDto`, `ModelEvaluationReportDto`) **tuyệt đối không** trả về `email`, `hoTen`, `soDienThoai`, `diaChi`, `matKhauMaHoa` hay `maKhachHang`. Phần tóm tắt lịch sử chỉ gồm các số đếm tổng hợp ẩn danh (`validOrderCount`, `purchasedProductCount`, `reviewCount`, `preferredCategories`).

### Ví dụ Response `GET /api/recommendations/for-you?limit=2&includeBreakdown=true` (`khach1`)

```json
{
  "success": true,
  "message": "Lấy danh sách gợi ý cá nhân hóa thành công.",
  "data": {
    "strategy": "Hybrid",
    "strategyLabel": "Gợi ý lai cá nhân hóa (Hybrid ML)",
    "isPersonalized": true,
    "isModelTrained": true,
    "trainedAtUtc": "2026-12-07T13:35:27.2361677Z",
    "preferredCategories": ["Ghế", "Sofa", "Bàn ăn"],
    "userInteractionSummary": {
      "validOrderCount": 3,
      "purchasedProductCount": 3,
      "reviewCount": 7,
      "positiveReviewCount": 7,
      "negativeReviewCount": 0,
      "cartItemCount": 0,
      "totalDistinctInteractedProducts": 8
    },
    "notice": null,
    "items": [
      {
        "maSanPham": 7,
        "maSKU": "SF-003",
        "tenSanPham": "Sofa Eiro 3 chỗ",
        "tenDanhMuc": "Sofa",
        "giaBanCuoi": 2195000,
        "saoTrungBinh": 4.5,
        "soDanhGia": 4,
        "tongKhaDung": 18,
        "soLuotMua": 0,
        "diemGoiY": 0.5113,
        "doTuongDongPhanTram": 51,
        "thuatToan": "Hybrid",
        "lyDoGoiY": "Thuộc danh mục Sofa bạn thích · Dự đoán 5.0★",
        "chiTietDiem": {
          "contentScore": 0.25,
          "collaborativeScore": 1.0,
          "predictedRating": 5.0,
          "popularityScore": 0.504,
          "bayesianRating": 4.25
        }
      }
    ]
  },
  "errors": null
}
```

### Mã lỗi xử lý
- `400 Bad Request`: `limit` ngoài `[1..20]`, `productId <= 0`, `minSimilarity` ngoài `[0.0..1.0]`.
- `401 Unauthorized`: Chưa đăng nhập hoặc JWT không hợp lệ/hết hạn (luôn trả JSON, không redirect HTML).
- `403 Forbidden`: Vai trò không phù hợp (vd: `QuanTri`/`NhanVienGiaoHang` gọi `/for-you`, hoặc `KhachHang` gọi `/model-info`, `/retrain`).
- `404 Not Found`: Sản phẩm trong `/similar/{productId}` không tồn tại hoặc đã ngừng kinh doanh (`TrangThai != 1`).

---

## 8. Kết quả kiểm thử và đánh giá mô hình

Toàn bộ số liệu dưới đây được sinh **trực tiếp từ dữ liệu thực tế** của `QuanLyNoiThatDB` (`seed = 42`, `NumberOfThreads = 1`, tái lập chính xác 100% giữa các lần chạy, không rò rỉ dữ liệu test vào tập train).

### 8.1. Đánh giá dự đoán điểm sao — Stratified 5-Fold Cross-Validation (`N = 55`, `Skip = 0`)

| Mô hình | MAE ↓ | RMSE ↓ | Nhận xét |
|---|---:|---:|---|
| `GlobalMean Baseline` | `0.8223` | `1.0725` | Mốc cơ sở dự đoán trung bình toàn cục |
| `UserMean Baseline (Damped)` | **`0.5165`** | **`0.6775`** | Rất mạnh trên tập 55 dòng do độ lệch thang điểm cá nhân lớn |
| `ML.NET MatrixFactorization (Raw)` | `0.5819` | `0.7103` | Giảm **29,2% MAE** và **33,8% RMSE** so với GlobalMean |
| `ML.NET MatrixFactorization (Bias-Adjusted)` | `0.5571` | `0.7164` | Giảm **32,3% MAE** và **33,2% RMSE** so với GlobalMean; tốt hơn Raw MF `0.0248` MAE |

> **Phân tích trung thực:** Cả hai biến thể Matrix Factorization đều vượt trội rõ rệt so với `GlobalMean Baseline`, nhưng chưa vượt được `UserMean Baseline (Damped)` ở quy mô 55 lượt đánh giá (7 khách hàng). Nguyên nhân thực tế: các khách hàng có biên độ đánh giá rất tách biệt (vd: `khach1` toàn `5★`, `khach6` TB `2.75★`, `khach7` TB `2.57★`), nên khi dữ liệu còn ít, việc ước lượng thêm nhân tố ẩn (`rank = 4`) tạo ra phương sai nhẹ. Vì vậy hệ thống **chỉ gán trọng số `0.30` cho CF** và ưu tiên **`0.55` cho Content-Based**.

### 8.2. Đánh giá xếp hạng Top-K (Ngưỡng phù hợp: `SoSao >= 4`, `U = 6` khách hàng đủ điều kiện)

> Ghi chú: `khach7` (`ID 4010`) chỉ có 1 đánh giá `>= 4★` nên không đủ điều kiện tách train/test dương đồng thời ở 2 giao thức.

#### A. Per-User Holdout (80/20 — 10 mục dương kiểm thử)

| Thuật toán | P@3 | R@3 | MAP@3 | NDCG@3 | Cov@3 | P@5 | R@5 | MAP@5 | NDCG@5 | Cov@5 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `PopularityBaseline` | 0.3333 | 0.5833 | 0.3056 | 0.4167 | 0.7500 | 0.3333 | 1.0000 | 0.4556 | 0.6115 | 0.9167 |
| `ContentBased` | **0.3889** | **0.6667** | **0.4722** | **0.5566** | 0.7500 | 0.3000 | 0.8333 | **0.5472** | 0.6401 | 0.9167 |
| `CollaborativeFiltering` | 0.3333 | 0.5833 | 0.3611 | 0.4489 | 0.7500 | 0.3333 | 1.0000 | 0.5111 | 0.6438 | 0.9167 |
| `Hybrid` | 0.3333 | 0.5833 | 0.3750 | 0.4678 | 0.7500 | **0.3333** | **1.0000** | 0.5250 | **0.6626** | 0.9167 |

#### B. Leave-One-Out (giữ lại đánh giá `>= 4★` mới nhất — 6 mục kiểm thử)

| Thuật toán | P@3 | R@3 | MAP@3 | NDCG@3 | Cov@3 | P@5 | R@5 | MAP@5 | NDCG@5 | Cov@5 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `PopularityBaseline` | 0.2222 | 0.6667 | 0.4722 | 0.5218 | 0.8333 | 0.2000 | 1.0000 | **0.5556** | **0.6654** | 0.9167 |
| `ContentBased` | **0.3333** | **1.0000** | **0.5278** | **0.6488** | 0.8333 | 0.2000 | 1.0000 | 0.5278 | 0.6488 | 0.9167 |
| `CollaborativeFiltering` | 0.2222 | 0.6667 | 0.3889 | 0.4603 | 0.7500 | 0.2000 | 1.0000 | 0.4722 | 0.6039 | 0.9167 |
| `Hybrid` | 0.2778 | 0.8333 | 0.4722 | 0.5655 | 0.8333 | 0.2000 | 1.0000 | 0.5056 | 0.6299 | 0.9167 |

> **Lưu ý về `R@5 = 1.0000`:** Do danh mục chỉ có 12 sản phẩm và mỗi user đã đánh giá 7–9 sản phẩm, tập ứng viên chưa thấy chỉ còn **4–6 sản phẩm**. Do đó `K = 5` gần như phủ toàn bộ tập ứng viên — cần xem **kết hợp** `MAP@3`, `NDCG@3`, `P@3` và `MAE/RMSE`, không lấy một chỉ số đơn lẻ để kết luận. Ở `K = 3`, `ContentBased` và `Hybrid` đều vượt `PopularityBaseline` rõ rệt.

### 8.3. Đánh giá chất lượng gợi ý sản phẩm tương tự (Content-Based)

| Chỉ số | Giá trị | Ghi chú |
|---|---:|---|
| Số sản phẩm đánh giá | 12 | Toàn bộ sản phẩm đang kinh doanh |
| Số sản phẩm có sản phẩm cùng danh mục | 6 | 3 `Sofa` + 3 `Ghế` (6 danh mục còn lại mỗi loại chỉ có 1 SP) |
| `SameCategoryHit@1` | **1.0000** (6/6) | 100% sản phẩm top-1 thuộc đúng danh mục khi có bạn đồng loại |
| `SameCategoryPrecision@2` | **1.0000** (12/12) | 100% cả 2 sản phẩm top-2 thuộc đúng danh mục |
| `AverageTop1Similarity` | `0.3479` | Trung bình thấp do 6 danh mục chỉ có 1 sản phẩm (`s_cat = 0`) |
| `AverageTop4Similarity` | `0.2552` | — |
| `CatalogCoverage@4` | **1.0000** (12/12) | Mọi sản phẩm đều có cơ hội được gợi ý, không bị "điểm mù" |

### 8.4. Kết quả gợi ý thực tế tiêu biểu

- **Sản phẩm phổ biến Top-4 (`GET /api/recommendations/popular`):**
  1. `#10 Ghế thư giãn Niadroso` — `Pop = 0.8903` (Đã bán `2`, `3.6★` / 5 đánh giá, `Bayes = 3.72`)
  2. `#6 Sofa Ervio Corteliaz` — `Pop = 0.7989` (Đã bán `1`, `3.8★` / 6 đánh giá, `Bayes = 3.86`)
  3. `#2 Bàn ăn 6 ghế Oslo` — `Pop = 0.7435` (Đã bán `1`, `4.2★` / 5 đánh giá, `Bayes = 4.09`)
  4. `#3 Giường ngủ 1m8 Nordic` — `Pop = 0.7085` (Đã bán `1`, `3.4★` / 5 đánh giá, `Bayes = 3.59`)
- **Sản phẩm tương tự `#6 Sofa Ervio Corteliaz`:**
  1. `#7 Sofa Eiro 3 chỗ` (`Sofa`, `0.5347` — Cùng danh mục Sofa · cùng tầm giá)
  2. `#1 Sofa góc chữ L Milano` (`Sofa`, `0.4257` — Cùng danh mục Sofa)
  3. `#5 Bàn làm việc chân sắt Loft` (`0.1827` — Cùng tầm giá)
  4. `#9 Ghế Wishbone` (`0.1771` — Cùng tầm giá)
- **Gợi ý cá nhân hóa `khach1` (`ID 2`, đã tương tác 8/12 SP, ưa thích `Ghế, Sofa, Bàn ăn`):**
  1. `#7 Sofa Eiro 3 chỗ` (`Hybrid`, `0.5113`, dự đoán `5.0★`)
  2. `#3 Giường ngủ 1m8 Nordic` (`Hybrid`, `0.4354`, dự đoán `4.5★`)
  3. `#12 Kệ tivi gỗ Ona` (`Hybrid`, `0.4340`, dự đoán `4.8★`)
  4. `#11 Đèn sàn Lumi` (`ContentBased`, `0.1587` — tự hạ cấp CB vì `DN-001` có **0 đánh giá**)

### 8.5. Kết quả kiểm thử chức năng & biên (**44/44 PASS**)

| Nhóm kiểm thử | Trường hợp đã kiểm tra | Kết quả |
|---|---|---|
| Biên dịch | `dotnet build --no-restore` | **PASS** (0 lỗi, 0 cảnh báo) |
| Phân quyền & Auth | Chưa đăng nhập gọi `/for-you`, `/model-info` → `401 JSON`; `QuanTri`/`Shipper` gọi `/for-you` → `403`; `KhachHang` gọi `/model-info`, `/retrain` → `403` | **PASS** |
| Người dùng mới (cold-start) | `test232612@gmail.com` (0 đơn, 0 đánh giá): `fallback=true` → `PopularityFallback` (4 SP); `fallback=false` → `None` (0 SP + `notice`) | **PASS** |
| Người dùng có lịch sử | `khach1`, `khach2`, `khach6` (có đánh giá `1★–2★`): trả đúng `Hybrid`, không lặp lại SP đã mua/đánh giá | **PASS** |
| Sản phẩm 0 đánh giá | `/similar/11` (`DN-001` — 0 đánh giá, danh mục đơn): trả 4 SP hợp lệ; trong `/for-you` tự hạ cấp sang `ContentBased` | **PASS** |
| Sản phẩm nhiều đánh giá | `/similar/6` (`SF-002` — 6 đánh giá), `/similar/8` (`GH-001` — 5 đánh giá): top-2 đúng danh mục | **PASS** |
| Không có SP tương tự | `/similar/6?minSimilarity=0.99` → `200 OK`, `items: []`, có `notice` rõ ràng | **PASS** |
| SP ngừng kinh doanh (khôi phục ngay sau test) | Tạm đặt `TrangThai = 0` cho `ID 7` → `/similar/7` trả `404`; `ID 7` bị loại khỏi `/similar/6`, `/popular`, `/for-you` | **PASS** |
| SP hết tồn kho (khôi phục ngay sau test) | Tạm đặt `SoLuongTon = 0` cho `ID 12` → `ID 12` bị loại khỏi `/popular`, `/for-you` | **PASS** |
| Dữ liệu khuyết thiếu & tham số sai | `ID 1` (`MoTa = NULL`) không lỗi/`NaN`; `limit=0/50/99`, `productId=0/-5`, `minSimilarity=1.5` → `400`; `productId=9999` → `404` | **PASS** |
| Bảo mật PII | Kiểm tra JSON `/for-you` không chứa email, SĐT, địa chỉ, họ tên, mật khẩu, `maKhachHang` | **PASS** |
| Luồng MVC + Cookie | Đăng nhập Cookie `khach1` & `test232612`, kiểm tra HTML `/`, `/Products/Detail/6`, `/Products/Detail/11`, `/Products/Detail/1`, `/Account/Profile` và gọi `/api/recommendations/for-you` bằng cùng session Cookie | **PASS** |
| Kiểm tra JS & tài nguyên | `node --check wwwroot/js/furniturio.js` (exit `0`), 12/12 ảnh tồn tại trên đĩa, `App_Data/furniturio-mf-model.zip` (`4.143 bytes`) | **PASS** |
| Kiểm thử hồi quy | Swagger `/swagger/v1/swagger.json`, `/api/products`, `/api/categories`, `/api/products/6/reviews`, `/api/cart`, `/api/orders` đều `200 OK` | **PASS** |
| Hiển thị trình duyệt trực quan (Chrome DevTools) | Tự động mở Chrome kiểm tra layout desktop/mobile | **CHƯA CHẠY** *(bị chặn do Chrome cục bộ chưa bật remote debugging `chrome://inspect/#remote-debugging` — cần kiểm tra trực quan thủ công trên trình duyệt)* |

---

## 9. Hạn chế và hướng phát triển

### Hạn chế hiện tại
1. **Quy mô danh mục còn nhỏ:** 12 sản phẩm trên 8 danh mục (6 danh mục chỉ có đúng 1 sản phẩm), làm hẹp không gian ứng viên khi loại trừ sản phẩm đã tương tác và kéo `AverageTop1Similarity` xuống `0.3479`.
2. **Dữ liệu đơn hàng rất ít:** 4 đơn hàng / 5 dòng chi tiết từ 2 khách hàng — chưa đủ để khai thác luật kết hợp (Association Rules / "Thường được mua cùng nhau") hay Implicit Collaborative Filtering.
3. **Dữ liệu đánh giá quy mô nhỏ & thiên lệch thang điểm:** 55 đánh giá từ 7 khách hàng cho phép bật `MatrixFactorization` có điều chuẩn nhưng phương sai Cross-Validation còn cao (`MAE = 0.5571` so với `UserMean = 0.5165`).
4. **Thiếu mô tả sản phẩm:** 5/12 sản phẩm (`ID 1–5`) có `MoTa = NULL`, giảm độ giàu thông tin TF-IDF.
5. **Chưa theo dõi lượt xem (clickstream):** Chưa có bảng `LichSuXemSanPham` nên chưa phản ánh được sở thích duyệt trang ngắn hạn hoặc độ phổ biến theo lượt xem.
6. **Chưa tách từ ghép tiếng Việt chuyên sâu:** Bộ tách từ hiện tại dựa trên khoảng trắng + n-gram `1..2`, chưa dùng tokenizer chuyên biệt cho tiếng Việt (như `VnCoreNLP` / `underthesea`).

### Hướng phát triển tiếp theo
1. **Bổ sung mô tả sản phẩm đầy đủ** cho 5 mẫu `ID 1–5` và mở rộng danh mục (tối thiểu 5–10 sản phẩm mỗi danh mục, gắn thêm thẻ phong cách như *Bắc Âu, Tối giản, Hiện đại, Tân cổ điển*).
2. **Ghi nhận hành vi xem/nhấp sản phẩm** (bảng `LichSuXemSanPham` có giới hạn lưu trữ/TTL) để cải thiện độ phổ biến và cá nhân hóa cho khách chưa mua hàng.
3. **Tăng cường dữ liệu đơn hàng thực tế** để bổ sung bài toán **Frequently Bought Together** (FP-Growth / Co-occurrence) ngay tại trang giỏ hàng.
4. **Học nhúng ngữ nghĩa (Semantic Embeddings):** Khi danh mục mở rộng, nâng cấp TF-IDF bằng vector embedding đa ngôn ngữ tiếng Việt để hiểu các từ đồng nghĩa (*sofa* ↔ *ghế dài*, *tối giản* ↔ *minimalist*).
5. **Đánh giá trực tuyến (A/B Testing):** Theo dõi CTR (tỉ lệ nhấp vào thẻ gợi ý), Add-to-Cart rate và Conversion rate để tinh chỉnh trọng số Hybrid (`0.55 / 0.30 / 0.15`) theo hành vi thực.
6. **Huấn luyện nền định kỳ (`BackgroundService`):** Khi số lượng sản phẩm/tương tác đạt hàng chục nghìn, chuyển bước huấn luyện sang worker nền độc lập theo lịch thay vì đồng bộ theo fingerprint.
