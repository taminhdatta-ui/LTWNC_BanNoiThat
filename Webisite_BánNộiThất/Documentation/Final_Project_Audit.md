# Báo cáo Tổng kết Kiểm tra & Hoàn thiện Project (Giai đoạn 6)

Dự án: **Website Bán Nội Thất Furniturio** (`Website_BánNộiThất`)  
Database: SQL Server LocalDB `(localdb)\MSSQLLocalDB` — `QuanLyNoiThatDB`  
Ngày hoàn thành rà soát: `2026-11-30`

---

## A. Tổng quan

- **Công nghệ sử dụng:**
  - Backend: ASP.NET Core MVC & Web API (`.NET 10.0`), Entity Framework Core `10.0.0`, SQL Server (`Microsoft.EntityFrameworkCore.SqlServer`), `Microsoft.Data.SqlClient` (gọi stored procedures nghiệp vụ).
  - Xác thực & Bảo mật: `CookieAuthentication` (website MVC) kết hợp `JwtBearer` (`10.0.0`) qua `PolicyScheme` `"SmartAuth"`, `PasswordHasher<NguoiDung>` (PBKDF2), `dotnet user-secrets` cho `Jwt:Key`.
  - Tài liệu API: `Swashbuckle.AspNetCore` `11.0.1` (OpenAPI 3.0 / Swagger UI).
  - Frontend: Razor Views, Bootstrap 5, Bootstrap Icons `1.11.3`, Chart.js `4.4.3`, JavaScript thuần (`wwwroot/js/furniturio.js`), Google `<model-viewer>` `3.5.0` (nạp lười cho 3D).
- **Kiến trúc project:** Mô hình MVC + Service Layer (`AuthService`, `DbInitializerService`, `OrderWorkflowService`, `ProductImageHelper`, `JwtTokenService`) kết hợp khu vực RESTful API độc lập tại `Controllers/Api/` và DTO tại `Models/Api/`.
- **Các module chính:**
  - Khách hàng & Công khai: Trang chủ (`HomeController`), Sản phẩm & Đánh giá (`ProductsController`), Giỏ hàng & Thanh toán (`CartController`), Tài khoản/Đơn hàng/Hồ sơ (`AccountController`), Trợ lý tư vấn (`ChatbotController`).
  - Vận hành & Quản trị: Quản trị (`AdminController`), Kho hàng (`WarehouseController`), Giao hàng (`DeliveryController`).
  - RESTful API (`/api/...`): `AuthApiController`, `ProductsApiController`, `CategoriesApiController`, `ReviewsApiController`, `UsersApiController`, `CartApiController`, `OrdersApiController`, `AdminApiController`.

---

## B. Kết quả kiểm tra theo từng hạng mục

- **Giao diện (UI/UX & Responsive):** Kiểm tra bằng Edge headless CDP trên 3 kích thước Desktop (`1366×800`), Tablet (`768×1024`), Mobile (`390×844`) cho toàn bộ trang công khai, trang khách hàng (`/Account/Profile`, `/Account/Orders`, `/Account/OrderDetail/1`) và trang nội bộ (`/Admin/*`, `/Warehouse`, `/Delivery`): `0` lỗi JS console/uncaught exception, `0` ảnh vỡ (bao gồm ảnh `loading="lazy"` sau khi cuộn trang), `0px` tràn ngang trên mobile.
- **Tài khoản & Navbar (Giai đoạn 1):** Hiển thị đúng nút Đăng nhập / Đăng ký cho khách; tự động cập nhật tên tài khoản ngay sau Đăng ký / Đăng nhập / Cập nhật hồ sơ (giữ `RememberMe`); ẩn icon Yêu thích với vai trò không phải `KhachHang`; giữ trạng thái khi F5 và chuyển trang; xóa sạch khi Đăng xuất.
- **Sản phẩm & Hình ảnh 2D (Giai đoạn 3):** Lọc, tìm kiếm, sắp xếp, chi tiết sản phẩm hoạt động đúng. Đã thay thế bộ ảnh mờ của `SF-002` bằng 4 ảnh `1024×1024`, bổ sung ảnh phụ cho `SF-001` và `BA-001`, hoàn thiện Product Gallery (zoom rê chuột, trước/sau, thumbnail active, Lightbox toàn màn hình, vuốt cảm ứng) và fallback `placeholder.svg` khi thiếu/lỗi đường dẫn ảnh.
- **Hình ảnh 3D (Giai đoạn 4):** Tích hợp `<model-viewer>` nạp lười cho sản phẩm có mô hình `.glb` (`BA-001.glb`, `DN-001.glb`), chuyển đổi 2D ↔ 3D mượt, xoay 360°, phóng to/thu nhỏ, tự xoay, khôi phục góc nhìn mặc định, xử lý lỗi 404/file hỏng có nút quay về 2D; sản phẩm chưa có 3D giữ nguyên giao diện 2D.
- **Đánh giá sản phẩm (Giai đoạn 2):** Đã bổ sung `53` đánh giá hợp lệ qua `Database/Seed_ProductReviews.sql` (tổng `55` đánh giá trên `11/12` sản phẩm, `DN-001` giữ `0` đánh giá để kiểm thử trạng thái trống). Hiển thị đúng điểm trung bình, tổng lượt, phân bố 1★–5★, tên người dùng, ngày và kiểm tra chặt điều kiện gửi/sửa/xóa đánh giá.
- **Giỏ hàng & Đặt hàng:** Đã sửa lỗi thiếu kiểm tra tồn kho khi cập nhật số lượng ở `CartController.UpdateQuantity`, đồng bộ phương thức thanh toán (`COD`, `BANK_TRANSFER`, `E_WALLET`, `CARD`), bổ sung chống gửi trùng form đặt hàng và kiểm tra giá/tồn kho/tổng tiền hoàn toàn phía Server (`sp_DatHang`).
- **Admin & Phân quyền:** Đã thêm chặn Admin tự khóa tài khoản đang đăng nhập và chặn trùng `MaSKU` trong `SaveProduct`. Các route `/Admin/*`, `/Warehouse`, `/Delivery` và API quản trị đều chặn truy cập trái phép (`AccessDenied` / `401` / `403`).
- **Database:** `DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS` và truy vấn kiểm tra bản ghi mồ côi trên toàn bộ bảng đạt `0` lỗi; không có dữ liệu đơn hàng hay tồn kho sai lệch.
- **RESTful API & Swagger (Giai đoạn 5):** 27 endpoint hoạt động đúng chuẩn HTTP method, status code (`200`, `201`, `400`, `401`, `403`, `404`, `409`), xác thực JWT Bearer + Cookie, kiểm tra token hết hạn, Swagger UI hoạt động tại `/swagger` trong môi trường Development.
- **Bảo mật & Hiệu năng:** Sử dụng EF Core parameterized queries và `SqlCommand` parameters (chống SQL Injection), loại bỏ `@Html.Raw` trong `onclick` ở `Checkout.cshtml` (chống XSS), áp dụng `[ValidateAntiForgeryToken]` trên các MVC POST mutating endpoints, không lộ `MatKhauMaHoa` hay `Jwt:Key`, áp dụng `loading="lazy"` cho ảnh ngoài vùng nhìn thấy đầu và nạp lười `<model-viewer>`.

---

## C. Danh sách lỗi đã phát hiện & xử lý trong toàn bộ rà soát

| STT | Tên lỗi | Mức độ | Nguyên nhân | Cách xử lý | Trạng thái |
|---|---|---|---|---|---|
| 1 | `CreateOrderRequest` thiếu `CARD` và viết sai `EWALLET` thay vì `E_WALLET` | **High** | Regex trong `ApiDtos.cs` chưa khớp `CK_DonHang_PhuongThucThanhToan` (`COD`, `BANK_TRANSFER`, `E_WALLET`, `CARD`) | Cập nhật regex thành `^(COD\|BANK_TRANSFER\|E_WALLET\|CARD)$` và kiểm thử thành công `POST /api/orders` với `E_WALLET` | **Đã sửa** |
| 2 | `CartController.UpdateQuantity` không kiểm tra tồn kho `TonKhaDung` | **High** | Chỉ `Add` kiểm tra tồn kho, còn `UpdateQuantity` cho phép tăng tối đa tới `999` | Truy vấn `TonKhos.Sum(t => t.SoLuongKhaDung)`, giới hạn số lượng và thông báo rõ cho người dùng | **Đã sửa** |
| 3 | `CheckoutVm` thiếu kiểm tra regex cho `SdtNguoiNhan` và `PaymentMethod` | **High** | Dữ liệu sai định dạng vượt qua `ModelState` gây lỗi SQL `CHECK` constraint `500` | Thêm `[RegularExpression]` khớp ràng buộc DB trên `CheckoutVm` | **Đã sửa** |
| 4 | Nguy cơ XSS / vỡ chuỗi JS ở nút chọn địa chỉ trong `Checkout.cshtml` | **Medium** | Dùng `@Html.Raw(...)` trực tiếp trong chuỗi `onclick="..."` | Chuyển sang thuộc tính `data-*` an toàn và gắn sự kiện bằng JS; đồng thời xóa `SelectedDiaChiId` khi sửa tay và khóa nút gửi chống double-submit | **Đã sửa** |
| 5 | `AccountController.UpdateProfile` chưa kiểm tra SĐT trùng / rỗng và mất `RememberMe` | **Medium** | Chỉ dùng `FindAsync` và truyền `false` vào `SignInUserAsync`; không kiểm tra trùng `UQ_NguoiDung_SoDienThoai` | Kiểm tra rỗng, regex SĐT, trùng SĐT, load `VaiTro` và giữ nguyên `IsPersistent` | **Đã sửa** |
| 6 | `AdminController.ToggleUserLock` cho phép Admin tự khóa chính mình; `SaveProduct` chưa chặn trùng `MaSKU` | **Medium** | Thiếu kiểm tra `id == currentUserId` và `AnyAsync(p => p.MaSKU == ...)` | Bổ sung kiểm tra và báo lỗi thân thiện qua `TempData["Error"]` | **Đã sửa** |
| 7 | Navbar không hiển thị tên tài khoản / nút Đăng nhập & Đăng ký rõ ràng (Giai đoạn 1) | **Medium** | `_Layout.cshtml` dùng cùng một icon người cho cả khách và người đã đăng nhập | Tách rõ giao diện khách (`Đăng nhập` + `Đăng ký`) và người dùng (`Tên` + dropdown theo vai trò), ẩn Yêu thích với nhân viên/Admin | **Đã sửa** |
| 8 | Điểm trung bình giả `5.0` và sao cứng `★★★★★` khi chưa có đánh giá (Giai đoạn 2) | **Medium** | Fallback `: 5.0` và chuỗi sao tĩnh trong `Detail.cshtml`, `Home/Index.cshtml` | Đổi fallback về `0.0`, tạo `_StarRating.cshtml`, bổ sung biểu đồ phân bố 1★–5★ và trạng thái trống | **Đã sửa** |
| 9 | Bộ ảnh `SF-002` dùng thumbnail `37×37` / `160×160` và thiếu `placeholder.svg` (Giai đoạn 3) | **Medium** | Dữ liệu seed cũ trỏ tới `sofa-ervio-*.png` độ phân giải thấp | Thay bằng 4 ảnh `1024×1024`, nâng cấp Product Gallery + Lightbox và thêm `ProductImageHelper` + `placeholder.svg` | **Đã sửa** |
| 10 | `UseStaticFiles` đặt sau `UseRouting` khiến `.glb` trả về `application/octet-stream` (Giai đoạn 4) | **Low** | `MapStaticAssets()` bắt request trước `UseStaticFiles` | Đưa `UseStaticFiles` (có MIME `.glb`/`.gltf`) lên trước `UseRouting()` | **Đã sửa** |
| 11 | Lỗi 401/403 API trả JSON PascalCase (`Success`) lệch chuẩn camelCase (Giai đoạn 5) | **Low** | `JsonSerializer.Serialize` mặc định trong `WriteApiAuthErrorAsync` | Dùng `new JsonSerializerOptions(JsonSerializerDefaults.Web)` thống nhất camelCase | **Đã sửa** |

*(Lưu ý dữ liệu hiện tại: Trong bảng `dbo.NguoiDung`/`dbo.KhachHang` còn một số tài khoản test `Khach Thu ...` phát sinh từ các lượt chạy kiểm thử đăng ký ở Giai đoạn 1; không xóa để tuân thủ nguyên tắc bảo toàn dữ liệu hiện có, không ảnh hưởng tới các ràng buộc hay luồng nghiệp vụ).*

---

## D. Thay đổi source code (tổng hợp Giai đoạn 1–6)

- **File thêm mới:**
  - `Database/Seed_ProductReviews.sql` — Bổ sung 53 đánh giá sản phẩm và 5 tài khoản khách hàng mẫu (idempotent).
  - `Database/Upgrade_ProductImages.sql` — Nâng cấp bộ ảnh `SF-002` và bổ sung ảnh phụ `SF-001`, `BA-001`.
  - `Services/ProductImageHelper.cs` — Chuẩn hóa đường dẫn ảnh, fallback ảnh thiếu, phát hiện file 3D `.glb`/`.gltf`.
  - `Services/JwtTokenService.cs` — Tạo JWT Bearer token từ `Jwt:Key` trong User Secrets / biến môi trường.
  - `Views/Shared/_StarRating.cshtml` — Partial hiển thị 1–5 sao theo điểm thực tế.
  - `Models/Api/ApiResponse.cs`, `Models/Api/ApiDtos.cs` — Chuẩn phản hồi và DTO cho RESTful API.
  - `Controllers/Api/` (`AuthApiController.cs`, `ProductsApiController.cs`, `CategoriesApiController.cs`, `ReviewsApiController.cs`, `UsersApiController.cs`, `CartApiController.cs`, `OrdersApiController.cs`, `AdminApiController.cs`).
  - `wwwroot/images/products/placeholder.svg` và 7 ảnh gallery `1024×1024` (`BA-001-2.jpg`, `BA-001-3.jpg`, `SF-001-2.jpg`, `SF-001-3.jpg`, `SF-002-2.jpg`, `SF-002-3.jpg`, `SF-002-4.jpg`).
  - `wwwroot/models/products/BA-001.glb`, `wwwroot/models/products/DN-001.glb` — 2 mô hình 3D định dạng glTF binary.
  - `Documentation/API_Documentation.md` — Tài liệu chi tiết RESTful API.
  - `Documentation/Final_Project_Audit.md` — Báo cáo tổng kết kiểm tra Giai đoạn 6.
- **File đã chỉnh sửa:**
  - `Website_BánNộiThất.csproj`, `appsettings.json`, `Program.cs` — Cấu hình `UserSecretsId`, XML docs, MIME `.glb`/`.gltf`, `SmartAuth` (Cookie + JWT Bearer) và Swagger UI.
  - `Views/Shared/_Layout.cshtml`, `wwwroot/css/furniturio.css`, `wwwroot/js/furniturio.js` — Sửa Navbar, CSS responsive, Gallery + Lightbox, bộ nạp 3D `<model-viewer>`.
  - `Controllers/AccountController.cs`, `Controllers/AdminController.cs`, `Controllers/CartController.cs`, `Controllers/HomeController.cs`, `Controllers/ProductsController.cs`, `Services/DbInitializerService.cs` — Hoàn thiện kiểm tra hợp lệ, phân quyền, ảnh, đánh giá và giỏ hàng.
  - `Models/ViewModels/ViewModels.cs` — Cập nhật `ProductDetailVm` và bổ sung validation cho `CheckoutVm`.
  - `Views/Home/Index.cshtml`, `Views/Products/Index.cshtml`, `Views/Products/Detail.cshtml`, `Views/Cart/Index.cshtml`, `Views/Cart/Checkout.cshtml`, `Views/Admin/Index.cshtml`, `Views/Admin/Products.cshtml`, `Views/Account/Orders.cshtml`, `Views/Account/OrderDetail.cshtml`, `Views/Account/Profile.cshtml` — Ảnh fallback/lazy-loading, đánh giá, gallery 2D/3D, bảo mật XSS/double-submit khi thanh toán.

---

## E. Kết quả kiểm thử (chạy sau lần sửa cuối cùng)

### 1. Đã kiểm thử thành công
- **Build:** `dotnet build` thành công (`0 Warning(s)`, `0 Error(s)`).
- **Database:** `DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS` và 12 truy vấn kiểm tra toàn vẹn khóa ngoại/tồn kho/tổng tiền/đánh giá: `0` lỗi.
- **Bộ kiểm thử tự động Giai đoạn 1 (`navtest.py`):** **48/48 đạt** (Guest, Register auto-login, Login, Logout, F5, UpdateProfile `RememberMe`, phân quyền 4 vai trò).
- **Bộ kiểm thử tự động Giai đoạn 2 (`reviewtest.py`):** **119/119 đạt** (12 sản phẩm, phân bố sao, trạng thái trống sản phẩm 11, validate & phân quyền `AddReview`, chặn trùng).
- **Bộ kiểm thử tự động Giai đoạn 3 (`imagetest.py`):** **105/105 đạt** (mọi URL ảnh `200`, sản phẩm 1 ảnh / nhiều ảnh / 0 ảnh / đường dẫn lỗi, Giỏ hàng, Admin).
- **Bộ kiểm thử tự động Giai đoạn 4 (`test3d.py`):** **24/24 đạt** (MIME `model/gltf-binary`, lazy-load, WebGL rendering desktop/mobile, xoay chuột, zoom in/out, tự xoay, reset, fallback lỗi 404 & file hỏng).
- **Bộ kiểm thử tự động Giai đoạn 5 (`apitest.py`):** **56/56 đạt** (Swagger UI & Spec, toàn bộ API công khai và bảo vệ, JWT hết hạn, Cookie auth, phân quyền & sở hữu, đặt & hủy đơn).
- **Bộ kiểm thử QA tổng thể Giai đoạn 6 (`full_qa.py`):** **83/83 đạt** (kiểm tra tồn kho khi cập nhật giỏ hàng, `ModelState` checkout, đặt đơn `E_WALLET` qua MVC & API, chặn tự khóa Admin, chặn trùng SĐT profile, RBAC MVC, toàn bộ 23 trang trên Desktop `1366px`, Tablet `768px`, Mobile `390px` với `0` lỗi JS console, `0` ảnh lỗi kể cả `loading="lazy"` và `0px` tràn ngang).

### 2. Đã kiểm thử nhưng thất bại
- Không có test case thất bại nào còn tồn đọng sau các lần sửa lỗi cuối cùng.

### 3. Chưa thể kiểm thử trực tiếp
- Chưa thực hiện kiểm thử bằng tay trên thiết bị di động vật lý (các kịch bản cảm ứng/responsive được kiểm thử bằng giả lập thiết bị di động `390×844` và `420×850` qua Edge CDP).

### 4. Chưa triển khai (nằm ngoài phạm vi hoặc giữ nguyên theo thiết kế)
- Chưa triển khai API riêng cho luồng nội bộ `Warehouse` / `Delivery` và CRUD quản trị sản phẩm/danh mục (đã ghi chú trong `Documentation/API_Documentation.md`).
- Chưa tạo mô hình 3D cho 10/12 sản phẩm còn lại (mới có `BA-001.glb` và `DN-001.glb`; các sản phẩm khác giữ chế độ xem ảnh 2D theo đúng nguyên tắc không dùng mô hình giả).
- Tính năng "Quên mật khẩu?" trên `Account/Login` vẫn là nhãn tĩnh theo giao diện gốc (không nằm trong phạm vi 6 giai đoạn).

---

## F. Các vấn đề còn tồn tại

1. **Thư viện 3D phụ thuộc CDN:** `<model-viewer>` được nạp động từ `ajax.googleapis.com`; nếu triển khai ở mạng nội bộ không có Internet cần tải về `wwwroot/lib/`.
2. **Độ phủ mô hình 3D:** Hiện mới có `2/12` sản phẩm có file `.glb` thực tế; cần bổ sung file `.glb` chuẩn vào `wwwroot/models/products/{MaSKU}.glb` cho các sản phẩm còn lại khi có dữ liệu 3D.
3. **Bản ghi tài khoản test cũ trong DB:** Còn 9 tài khoản khách test (`Khach Thu ...`) tạo ra trong lúc kiểm thử Giai đoạn 1 chưa dọn vì tuân thủ quy tắc không tự ý xóa dữ liệu.

---

## G. Hướng dẫn vận hành

1. **Kiểm tra Database:** Đảm bảo SQL Server LocalDB `(localdb)\MSSQLLocalDB` có database `QuanLyNoiThatDB` (đã chạy các script trong `File prompt/Query/`, kèm `Database/Seed_ProductReviews.sql` và `Database/Upgrade_ProductImages.sql`).
2. **Cấu hình JWT Key (khi chạy trên máy mới):**
   ```powershell
   dotnet user-secrets set "Jwt:Key" "<chuoi-bi-mat-toi-thieu-32-ky-tu>"
   ```
   *(Hoặc thiết lập biến môi trường `Jwt__Key` cho môi trường Production).*
3. **Chạy project:**
   ```powershell
   dotnet run --launch-profile http
   ```
4. **Truy cập hệ thống:**
   - **Website:** `http://localhost:5196` (hoặc `https://localhost:7208`)
   - **Swagger UI (Development):** `http://localhost:5196/swagger`
   - **Tài khoản mẫu (mật khẩu `123456`):**
     - Khách hàng: `khach1@gmail.com`, `khach2@gmail.com`, `khach3@gmail.com`..`khach7@gmail.com`
     - Quản trị viên: `admin@noithat.vn`
     - Nhân viên kho: `kho1@noithat.vn`
     - Nhân viên giao hàng: `shipper1@noithat.vn`
