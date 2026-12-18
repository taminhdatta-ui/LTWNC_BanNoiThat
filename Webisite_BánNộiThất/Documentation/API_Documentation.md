# Tài liệu RESTful API — Furniturio

Phiên bản: `v1`  
Base URL (Development): `http://localhost:5196` / `https://localhost:7208`  
Swagger UI (Development): `/swagger` (`http://localhost:5196/swagger`)  
OpenAPI JSON: `/swagger/v1/swagger.json`

---

## 1. Chuẩn phản hồi & Xác thực

### Cấu trúc Response JSON chuẩn (`ApiResponse<T>`)

```json
{
  "success": true,
  "message": "Lấy danh sách sản phẩm thành công.",
  "data": {},
  "errors": null
}
```

### Cơ chế xác thực (`SmartAuth`: JWT Bearer hoặc Cookie)

- **JWT Bearer Token (khuyên dùng cho API / Mobile / Swagger / Postman):**
  1. Gọi `POST /api/auth/login` (hoặc `POST /api/auth/register`) để nhận `accessToken`.
  2. Gửi header `Authorization: Bearer <accessToken>` cho các endpoint yêu cầu đăng nhập.
  3. Thời hạn mặc định: `120` phút (`Jwt:ExpiresMinutes` trong `appsettings.json`).
  4. Khóa ký `Jwt:Key` (>= 32 bytes) được lưu an toàn qua `dotnet user-secrets` (Development) hoặc biến môi trường `Jwt__Key` (Production), không hardcode trong mã nguồn.
- **Cookie Authentication:** Các phiên đã đăng nhập trên website MVC cũng có thể gọi trực tiếp `/api/...` cùng trình duyệt. Khi chưa đăng nhập hoặc thiếu quyền, `/api/...` luôn trả JSON `401 Unauthorized` / `403 Forbidden` (không redirect HTML).

### Mã trạng thái HTTP

| Mã | Ý nghĩa |
|---|---|
| `200 OK` | Thực hiện thành công (GET, PUT, PATCH, DELETE, Cancel) |
| `201 Created` | Tạo tài nguyên mới thành công (Register, AddReview, AddCartItem, CreateOrder) |
| `400 Bad Request` | Dữ liệu đầu vào hoặc tham số không hợp lệ |
| `401 Unauthorized` | Chưa xác thực, token sai hoặc token đã hết hạn |
| `403 Forbidden` | Đã xác thực nhưng không đủ vai trò hoặc không sở hữu tài nguyên |
| `404 Not Found` | Không tìm thấy tài nguyên |
| `409 Conflict` | Xung đột dữ liệu (trùng email/SĐT, đã đánh giá sản phẩm, vượt tồn kho) |
| `500 Internal Server Error` | Lỗi hệ thống |

---

## 2. Nhóm Auth (`/api/auth`)

### 2.1. Đăng nhập lấy JWT Token
- **Endpoint:** `POST /api/auth/login`
- **Xác thực:** Công khai
- **Request Body:**
  ```json
  {
    "email": "khach1@gmail.com",
    "password": "123456"
  }
  ```
- **Response `200 OK`:** Trả về `accessToken`, `tokenType: "Bearer"`, `expiresAtUtc`, và thông tin `user` (`UserProfileDto`, không chứa mật khẩu).
- **Lỗi:** `400` (dữ liệu thiếu/sai định dạng), `401` (sai email/mật khẩu hoặc tài khoản bị khóa).

### 2.2. Đăng ký tài khoản Khách hàng
- **Endpoint:** `POST /api/auth/register`
- **Xác thực:** Công khai
- **Request Body:**
  ```json
  {
    "hoTen": "Nguyễn Văn A",
    "email": "nguyenvana@gmail.com",
    "soDienThoai": "0905123456",
    "password": "123456"
  }
  ```
- **Response `201 Created`:** Trả về `AuthTokenResponse` kèm token.
- **Lỗi:** `400` (validation), `409 Conflict` (email hoặc số điện thoại đã tồn tại).

---

## 3. Nhóm Sản phẩm (`/api/products`)

### 3.1. Danh sách sản phẩm (lọc, sắp xếp, phân trang)
- **Endpoint:** `GET /api/products`
- **Xác thực:** Công khai
- **Query Parameters:**
  - `keyword` (string, tùy chọn): tìm theo tên, SKU, chất liệu
  - `category` (string, tùy chọn): slug danh mục (vd: `sofa`, `ban-an`)
  - `categoryId` (int, tùy chọn): mã danh mục
  - `sale` (bool, tùy chọn): `true` để lọc sản phẩm đang giảm giá
  - `minPrice`, `maxPrice` (decimal, tùy chọn): khoảng giá bán cuối
  - `sort` (string, tùy chọn): `price_asc`, `price_desc`, `discount`, mặc định mới nhất
  - `page` (int, mặc định `1`), `pageSize` (int, mặc định `12`, tối đa `50`)
- **Response `200 OK`:** `PagedResult<ProductSummaryDto>` (`items`, `page`, `pageSize`, `totalItems`, `totalPages`).
- **Lỗi:** `400` nếu `minPrice > maxPrice`.

### 3.2. Chi tiết sản phẩm
- **Endpoint:** `GET /api/products/{id}`
- **Xác thực:** Công khai
- **Response `200 OK`:** `ProductDetailDto` (thông số kỹ thuật, `galleryImages`, `model3DUrl` nếu có, `saoTrungBinh`, `soDanhGia`, `starDistribution` 1..5, `tongKhaDung`).
- **Lỗi:** `404 Not Found` nếu sản phẩm không tồn tại hoặc ngừng bán.

### 3.3. Tìm kiếm sản phẩm
- **Endpoint:** `GET /api/products/search?keyword=...`
- **Xác thực:** Công khai
- **Query Parameters:** `keyword` (bắt buộc), `sort`, `page`, `pageSize`.
- **Response `200 OK`:** `PagedResult<ProductSummaryDto>`.
- **Lỗi:** `400 Bad Request` nếu `keyword` rỗng.

### 3.4. Sản phẩm theo danh mục
- **Endpoint:** `GET /api/products/category/{id}`
- **Xác thực:** Công khai
- **Query Parameters:** `sort`, `page`, `pageSize`.
- **Response `200 OK`:** `PagedResult<ProductSummaryDto>`.
- **Lỗi:** `404 Not Found` nếu danh mục không tồn tại.

---

## 4. Nhóm Danh mục (`/api/categories`)

### 4.1. Danh sách danh mục
- **Endpoint:** `GET /api/categories`
- **Xác thực:** Công khai
- **Response `200 OK`:** Danh sách `CategoryDto` đang hoạt động kèm `soSanPham`.

### 4.2. Chi tiết danh mục
- **Endpoint:** `GET /api/categories/{id}`
- **Xác thực:** Công khai
- **Response `200 OK`:** `CategoryDto`.
- **Lỗi:** `404 Not Found`.

### 4.3. Sản phẩm thuộc danh mục
- **Endpoint:** `GET /api/categories/{id}/products`
- **Xác thực:** Công khai
- **Query Parameters:** `sort`, `page`, `pageSize`.
- **Response `200 OK`:** `PagedResult<ProductSummaryDto>`.
- **Lỗi:** `404 Not Found`.

---

## 5. Nhóm Đánh giá (`/api/products/{id}/reviews`, `/api/reviews`)

### 5.1. Danh sách đánh giá của sản phẩm
- **Endpoint:** `GET /api/products/{id}/reviews`
- **Xác thực:** Công khai
- **Response `200 OK`:** `ProductReviewsDto` (`saoTrungBinh`, `soDanhGia`, `starDistribution`, `reviews`).
- **Lỗi:** `404 Not Found`.

### 5.2. Thêm đánh giá sản phẩm
- **Endpoint:** `POST /api/products/{id}/reviews`
- **Xác thực:** Bắt buộc (`KhachHang` đã có đơn hàng hoàn tất `TrangThaiDon = 5` chứa sản phẩm `id`)
- **Request Body:**
  ```json
  {
    "soSao": 5,
    "binhLuan": "Sản phẩm đẹp, chắc chắn, giao hàng nhanh."
  }
  ```
- **Response `201 Created`:** `ReviewDto`.
- **Lỗi:** `400` (`soSao` ngoài 1..5 hoặc `binhLuan` rỗng), `401`, `403` (chưa mua/hoàn tất đơn hoặc sai vai trò), `404`, `409 Conflict` (đã đánh giá sản phẩm này rồi).

### 5.3. Cập nhật đánh giá
- **Endpoint:** `PUT /api/reviews/{id}`
- **Xác thực:** Bắt buộc (`KhachHang` là chủ sở hữu đánh giá)
- **Request Body:** `UpsertReviewRequest` (`soSao`, `binhLuan`).
- **Response `200 OK`:** `ReviewDto`.
- **Lỗi:** `400`, `401`, `403 Forbidden` (sửa đánh giá của người khác), `404`.

### 5.4. Xóa đánh giá
- **Endpoint:** `DELETE /api/reviews/{id}`
- **Xác thực:** Bắt buộc (`KhachHang` sở hữu đánh giá hoặc `QuanTri`)
- **Response `200 OK`:** Xác nhận đã xóa.
- **Lỗi:** `401`, `403 Forbidden`, `404`.

---

## 6. Nhóm Người dùng (`/api/users`)

### 6.1. Lấy thông tin cá nhân hiện tại
- **Endpoint:** `GET /api/users/me`
- **Xác thực:** Bắt buộc (mọi vai trò hợp lệ)
- **Response `200 OK`:** `UserProfileDto` (không bao giờ trả `MatKhauMaHoa`).
- **Lỗi:** `401`, `404`.

### 6.2. Cập nhật thông tin cá nhân
- **Endpoint:** `PUT /api/users/me`
- **Xác thực:** Bắt buộc
- **Request Body:**
  ```json
  {
    "hoTen": "Trần Văn Khách",
    "soDienThoai": "0900000002",
    "gioiTinh": "M",
    "ngaySinh": "1998-05-15"
  }
  ```
- **Response `200 OK`:** `UserProfileDto` sau cập nhật.
- **Lỗi:** `400`, `401`, `409 Conflict` (trùng số điện thoại với tài khoản khác).

---

## 7. Nhóm Giỏ hàng (`/api/cart`)

### 7.1. Lấy giỏ hàng
- **Endpoint:** `GET /api/cart`
- **Xác thực:** Bắt buộc (`KhachHang`)
- **Response `200 OK`:** `CartDto` (`items`, `totalQuantity`, `subtotal`).

### 7.2. Thêm sản phẩm vào giỏ
- **Endpoint:** `POST /api/cart/items`
- **Xác thực:** Bắt buộc (`KhachHang`)
- **Request Body:**
  ```json
  {
    "maSanPham": 2,
    "soLuong": 1
  }
  ```
- **Response `201 Created`:** `CartDto` mới nhất.
- **Lỗi:** `400`, `401`, `403`, `404`, `409 Conflict` (hết hàng hoặc vượt tồn kho khả dụng).

### 7.3. Cập nhật số lượng sản phẩm trong giỏ
- **Endpoint:** `PUT /api/cart/items/{id}` (`id` = `MaSanPham`)
- **Xác thực:** Bắt buộc (`KhachHang`)
- **Request Body:** `{ "soLuong": 2 }` (`0` để xóa khỏi giỏ)
- **Response `200 OK`:** `CartDto` mới nhất.
- **Lỗi:** `400`, `401`, `403`, `404`, `409 Conflict` (vượt tồn kho).

### 7.4. Xóa sản phẩm khỏi giỏ
- **Endpoint:** `DELETE /api/cart/items/{id}` (`id` = `MaSanPham`)
- **Xác thực:** Bắt buộc (`KhachHang`)
- **Response `200 OK`:** `CartDto` mới nhất.
- **Lỗi:** `401`, `403`, `404`.

---

## 8. Nhóm Đơn hàng (`/api/orders`)

### 8.1. Tạo đơn hàng từ giỏ hàng
- **Endpoint:** `POST /api/orders`
- **Xác thực:** Bắt buộc (`KhachHang`)
- **Lưu ý bảo mật:** Giá bán, tạm tính, tiền giảm giá (`maCode`), phí vận chuyển và tổng tiền đều do Server và stored procedure `dbo.sp_DatHang` tính toán và kiểm tra tồn kho.
- **Request Body:**
  ```json
  {
    "maDiaChi": 1,
    "phuongThucThanhToan": "COD",
    "maCode": "WELCOME10",
    "ghiChu": "Giao giờ hành chính"
  }
  ```
  *(Phương thức thanh toán hỗ trợ: `COD`, `BANK_TRANSFER`, `E_WALLET`, `CARD`. Nếu không truyền `maDiaChi`, có thể truyền đầy đủ `tenNguoiNhan`, `sdtNguoiNhan`, `tinhThanh`, `quanHuyen`, `phuongXa`, `diaChiCuThe` để tạo địa chỉ mới).*
- **Response `201 Created`:** `OrderDetailDto`.
- **Lỗi:** `400` (giỏ trống, địa chỉ hoặc mã giảm giá không hợp lệ), `401`, `403`, `409 Conflict` (không đủ tồn kho).

### 8.2. Danh sách đơn hàng của tôi
- **Endpoint:** `GET /api/orders`
- **Xác thực:** Bắt buộc (`KhachHang`)
- **Query Parameters:** `status` (`0..7`, tùy chọn), `page`, `pageSize`.
- **Response `200 OK`:** `PagedResult<OrderSummaryDto>`.

### 8.3. Chi tiết đơn hàng
- **Endpoint:** `GET /api/orders/{id}`
- **Xác thực:** Bắt buộc (`KhachHang` chủ đơn hoặc `QuanTri`)
- **Response `200 OK`:** `OrderDetailDto`.
- **Lỗi:** `401`, `403 Forbidden` (xem đơn của người khác), `404`.

### 8.4. Hủy đơn hàng
- **Endpoint:** `POST /api/orders/{id}/cancel`
- **Xác thực:** Bắt buộc (`KhachHang` chủ đơn)
- **Request Body:** `{ "lyDoHuy": "Đổi ý không mua nữa" }`
- **Response `200 OK`:** `OrderDetailDto` sau khi hủy.
- **Lỗi:** `400` (trạng thái đơn không còn cho phép hủy), `401`, `403`, `404`.

---

## 9. Nhóm Khuyến mãi (Store)

- `GET /api/promotions/validate?code=WELCOME10&subtotal=5000000` — Kiểm tra mã giảm giá (Công khai).

---

## 10. Nhóm Quản trị (`/api/admin`, nhóm Swagger `admin-v1`, yêu cầu `QuanTri`)

- **Dashboard & Báo cáo:**
  - `GET /api/admin/dashboard` — Thống kê KPI & 10 đơn hàng gần nhất.
  - `GET /api/admin/reports/revenue?fromDate=&toDate=` — Doanh thu theo ngày (`vw_DoanhThuTheoNgay`).
  - `GET /api/admin/reports/inventory` — Danh sách hàng sắp hết (`vw_HangSapHet`).
- **Sản phẩm:** `GET /api/admin/products`, `GET /api/admin/products/{id}`, `POST /api/admin/products`, `PUT /api/admin/products/{id}`, `DELETE /api/admin/products/{id}`.
- **Danh mục:** `GET /api/admin/categories`, `GET /api/admin/categories/{id}`, `POST /api/admin/categories`, `PUT /api/admin/categories/{id}`, `DELETE /api/admin/categories/{id}`.
- **Nhà cung cấp:** `GET /api/admin/suppliers`, `GET /api/admin/suppliers/{id}`, `POST /api/admin/suppliers`, `PUT /api/admin/suppliers/{id}`, `DELETE /api/admin/suppliers/{id}`.
- **Đơn hàng:** `GET /api/admin/orders`, `GET /api/admin/orders/{id}`, `PATCH /api/admin/orders/{id}/status` (gọi `sp_CapNhatTrangThaiDon`).
- **Người dùng:** `GET /api/admin/users`, `GET /api/admin/users/{id}`, `PATCH /api/admin/users/{id}` (khóa/mở khóa, đổi vai trò, chặn tự khóa).
- **Khuyến mãi:** `GET /api/admin/promotions`, `GET /api/admin/promotions/{id}`, `POST /api/admin/promotions`, `PUT /api/admin/promotions/{id}`, `DELETE /api/admin/promotions/{id}`.
- **Đánh giá:** `GET /api/admin/reviews`, `PATCH /api/admin/reviews/{id}/visibility`, `DELETE /api/admin/reviews/{id}`.

---

## 11. Nhóm Kho hàng (`/api/warehouse`, nhóm Swagger `warehouse-v1`)

- **Xác thực & Hồ sơ Kho:** `POST /api/warehouse/auth/login`, `GET /api/warehouse/auth/profile`, `GET /api/warehouse/auth/staffs`, `PUT /api/warehouse/auth/profile`, `POST /api/warehouse/auth/change-password`.
- **Tổng quan & Đơn cần xử lý:** `GET /api/warehouse/badges`, `GET /api/warehouse/dashboard`, `GET /api/warehouse/orders`, `GET /api/warehouse/orders/{id}`, `POST /api/warehouse/orders/{id}/start-preparing`, `POST /api/warehouse/orders/{id}/export`.
- **Tồn kho & Kiểm kê:** `GET /api/warehouse/inventory`, `POST /api/warehouse/inventory/adjust`.
- **Nhập kho & Xuất kho:** `GET/POST /api/warehouse/imports`, `GET /api/warehouse/imports/{id}`, `POST /api/warehouse/imports/{id}/items`, `DELETE /api/warehouse/imports/{id}/items/{detailId}`, `POST /api/warehouse/imports/{id}/complete`, `POST /api/warehouse/imports/{id}/cancel`, `GET /api/warehouse/exports`, `GET /api/warehouse/exports/{id}`.
- **Hàng lỗi & Lịch sử:** `GET/POST /api/warehouse/defects`, `POST /api/warehouse/defects/{id}/resolve`, `GET /api/warehouse/history`.
