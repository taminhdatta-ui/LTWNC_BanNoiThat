using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.WebEncoders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Dữ liệu không hợp lệ." : e.ErrorMessage)
                .Distinct()
                .ToList();
            return new BadRequestObjectResult(ApiResponse<object>.Fail("Dữ liệu đầu vào không hợp lệ.", errors));
        };
    });

builder.Services.Configure<WebEncoderOptions>(options =>
{
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All);
});

builder.Services.AddDbContext<FurniturioDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<QuanLyNoiThatContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<DeliveryDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "FurniturioApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "FurniturioClients";
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Thiếu cấu hình Jwt:Key (>= 32 bytes). Vui lòng thiết lập qua 'dotnet user-secrets set \"Jwt:Key\" \"...\"' hoặc biến môi trường Jwt__Key.");
}

static Task WriteApiAuthErrorAsync(HttpContext ctx, int statusCode, string message)
{
    ctx.Response.StatusCode = statusCode;
    ctx.Response.ContentType = "application/json; charset=utf-8";
    return ctx.Response.WriteAsync(JsonSerializer.Serialize(
        ApiResponse<object>.Fail(message),
        new JsonSerializerOptions(JsonSerializerDefaults.Web)));
}

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "SmartAuth";
        options.DefaultAuthenticateScheme = "SmartAuth";
        options.DefaultChallengeScheme = "SmartAuth";
    })
    .AddPolicyScheme("SmartAuth", "Cookie or JWT Bearer", options =>
    {
        options.ForwardDefaultSelector = ctx =>
        {
            var auth = ctx.Request.Headers.Authorization.ToString();
            return auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? JwtBearerDefaults.AuthenticationScheme
                : CookieAuthenticationDefaults.AuthenticationScheme;
        };
    })
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                    return WriteApiAuthErrorAsync(ctx.HttpContext, StatusCodes.Status401Unauthorized, "Vui lòng đăng nhập hoặc cung cấp Bearer token hợp lệ.");
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                    return WriteApiAuthErrorAsync(ctx.HttpContext, StatusCodes.Status403Forbidden, "Bạn không có quyền truy cập tài nguyên này.");
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            }
        };
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                var msg = ctx.AuthenticateFailure is SecurityTokenExpiredException
                    ? "Token đã hết hạn."
                    : "Token không hợp lệ hoặc thiếu xác thực.";
                return WriteApiAuthErrorAsync(ctx.HttpContext, StatusCodes.Status401Unauthorized, msg);
            },
            OnForbidden = ctx =>
                WriteApiAuthErrorAsync(ctx.HttpContext, StatusCodes.Status403Forbidden, "Bạn không có quyền thực hiện thao tác này.")
        };
    });

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(12);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<OrderWorkflowService>();
builder.Services.AddScoped<KhoOrderWorkflowService>();
builder.Services.AddScoped<IDeliveryPortalService, SqlDeliveryPortalService>();
builder.Services.AddHttpClient<KhoApiClient>(client =>
{
    var baseUrl = builder.Configuration["ApiSettings:BaseUrl"];
    if (!string.IsNullOrWhiteSpace(baseUrl))
        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(30);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
});
builder.Services.AddSingleton<IRecommendationService, RecommendationService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.DocInclusionPredicate((docName, apiDesc) =>
    {
        var path = apiDesc.RelativePath;
        if (string.IsNullOrEmpty(path) || !path.StartsWith("api/", StringComparison.OrdinalIgnoreCase))
            return false;

        return docName switch
        {
            "store-v1" => !path.StartsWith("api/admin", StringComparison.OrdinalIgnoreCase)
                       && !path.StartsWith("api/warehouse", StringComparison.OrdinalIgnoreCase),
            "admin-v1" => path.StartsWith("api/admin", StringComparison.OrdinalIgnoreCase),
            "warehouse-v1" => path.StartsWith("api/warehouse", StringComparison.OrdinalIgnoreCase),
            _ => true
        };
    });

    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Furniturio RESTful API (Toàn hệ thống)",
        Version = "v1",
        Description = "Toàn bộ RESTful API cho hệ thống Furniturio: Khách hàng (Storefront & ML), Quản trị (Admin), và Quản lý kho (Warehouse)."
    });
    options.SwaggerDoc("store-v1", new OpenApiInfo
    {
        Title = "Furniturio Storefront & ML API",
        Version = "v1",
        Description = "RESTful API dành cho Khách hàng, Giỏ hàng, Đơn hàng, Đánh giá, Mã giảm giá và Gợi ý ML.NET."
    });
    options.SwaggerDoc("admin-v1", new OpenApiInfo
    {
        Title = "Furniturio Admin API",
        Version = "v1",
        Description = "RESTful API quản trị hệ thống: Dashboard, Sản phẩm, Danh mục, Nhà cung cấp, Đơn hàng, Người dùng, Khuyến mãi, Đánh giá."
    });
    options.SwaggerDoc("warehouse-v1", new OpenApiInfo
    {
        Title = "Furniturio Warehouse API",
        Version = "v1",
        Description = "RESTful API quản lý kho: Tổng quan kho, Chuẩn bị & xuất đơn, Tồn kho, Nhập kho, Xuất kho, Hàng lỗi, Lịch sử tồn kho."
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT Bearer token lấy từ POST /api/auth/login (chỉ cần dán token, không cần gõ chữ Bearer)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

await DbInitializerService.EnsureSeededAsync(app.Services);
await app.Services.GetRequiredService<IRecommendationService>().EnsureTrainedAsync();
using (var scope = app.Services.CreateScope())
{
    var deliveryDb = scope.ServiceProvider.GetRequiredService<DeliveryDbContext>();
    var creator = deliveryDb.Database.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
    try
    {
        await deliveryDb.DonHangs.AsNoTracking().Take(1).ToListAsync();
    }
    catch
    {
        await creator.CreateTablesAsync();
    }

    if (!await deliveryDb.DonHangs.AnyAsync())
    {
        var mainDb = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();
        var shipperUser = await mainDb.NguoiDungs.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == "shipper1@noithat.vn");
        var shipperId = shipperUser != null ? shipperUser.MaNguoiDung.ToString() : "4";

        var realOrders = await mainDb.DonHangs
            .AsNoTracking()
            .Include(d => d.ChiTiets)
                .ThenInclude(c => c.SanPham)
            .Where(d => d.TrangThaiDon == 3 || d.TrangThaiDon == 4 || d.TrangThaiDon == 5)
            .OrderBy(d => d.TrangThaiDon == 3 || d.TrangThaiDon == 4 ? 0 : 1)
            .ThenByDescending(d => d.MaDonHang)
            .Take(6)
            .ToListAsync();

        int routeIdx = 1;
        foreach (var d in realOrders)
        {
            var status = d.TrangThaiDon switch
            {
                3 => "Assigned",
                4 => "Delivering",
                _ => "Delivered"
            };
            var cod = string.Equals(d.PhuongThucThanhToan, "COD", StringComparison.OrdinalIgnoreCase)
                ? d.TongTien
                : 0m;

            var rec = new Website_BánNộiThất.Data.GiaoHangDonHangRecord
            {
                OrderCode = d.SoDonHang,
                ShipperId = shipperId,
                CustomerName = d.TenNguoiNhan,
                CustomerPhone = d.SdtNguoiNhan,
                DeliveryAddress = d.DiaChiGiaoHang,
                District = "Đà Nẵng",
                RouteOrder = routeIdx++,
                ScheduledWindow = "08:30 - 11:30",
                Status = status,
                CodAmount = cod,
                ShippingFee = d.PhiVanChuyen,
                InstallationFee = 0m,
                RequiresInstallation = false,
                AssignedDate = DateTime.Today,
                ChiTiets = d.ChiTiets.Select(c => new Website_BánNộiThất.Data.GiaoHangChiTietDonRecord
                {
                    OrderCode = d.SoDonHang,
                    Sku = c.SanPham?.MaSKU ?? $"SP-{c.MaSanPham}",
                    ProductName = c.TenSanPham,
                    Quantity = c.SoLuong,
                    RequiresAssembly = false
                }).ToList(),
                LichSus =
                [
                    new()
                    {
                        OrderCode = d.SoDonHang,
                        Timestamp = d.NgayCapNhat ?? d.NgayTao,
                        Status = status,
                        Note = $"Đồng bộ từ đơn hàng {d.SoDonHang}."
                    }
                ]
            };
            deliveryDb.DonHangs.Add(rec);
        }

        await deliveryDb.SaveChangesAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Toàn hệ thống (v1)");
        options.SwaggerEndpoint("/swagger/store-v1/swagger.json", "Khách hàng & ML (store-v1)");
        options.SwaggerEndpoint("/swagger/admin-v1/swagger.json", "Quản trị (admin-v1)");
        options.SwaggerEndpoint("/swagger/warehouse-v1/swagger.json", "Kho hàng (warehouse-v1)");
        options.RoutePrefix = "swagger";
    });
}
else
{
    app.UseExceptionHandler(errApp =>
    {
        errApp.Run(async ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                await WriteApiAuthErrorAsync(ctx, StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.");
                return;
            }
            ctx.Response.Redirect("/Home/Error");
        });
    });
    app.UseHsts();
}

// Bắt lỗi chưa xử lý riêng cho /api trong cả Development để luôn trả JSON chuẩn thay vì trang HTML
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/api"))
    {
        await next();
        return;
    }

    try
    {
        await next();
    }
    catch (Exception)
    {
        if (!ctx.Response.HasStarted)
            await WriteApiAuthErrorAsync(ctx, StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi xử lý yêu cầu API.");
    }
});

app.UseHttpsRedirection();

var contentTypes = new FileExtensionContentTypeProvider();
contentTypes.Mappings[".glb"] = "model/gltf-binary";
contentTypes.Mappings[".gltf"] = "model/gltf+json";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypes
});

app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllers();
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
