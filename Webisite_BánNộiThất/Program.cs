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
    .AddRazorOptions(options =>
    {
        options.ViewLocationFormats.Clear();
        options.ViewLocationFormats.Add("/Views/Customer/{1}/{0}.cshtml");
        options.ViewLocationFormats.Add("/Views/Customer/Shared/{0}.cshtml");
        options.ViewLocationFormats.Add("/Views/{1}/{0}.cshtml");
        options.ViewLocationFormats.Add("/Views/Shared/{0}.cshtml");

        options.AreaViewLocationFormats.Clear();
        options.AreaViewLocationFormats.Add("/Views/{2}/{1}/{0}.cshtml");
        options.AreaViewLocationFormats.Add("/Views/{2}/Shared/{0}.cshtml");
        options.AreaViewLocationFormats.Add("/Views/Shared/{0}.cshtml");
    })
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
                       && !path.StartsWith("api/warehouse", StringComparison.OrdinalIgnoreCase)
                       && !path.StartsWith("api/delivery", StringComparison.OrdinalIgnoreCase),
            "admin-v1" => path.StartsWith("api/admin", StringComparison.OrdinalIgnoreCase),
            "warehouse-v1" => path.StartsWith("api/warehouse", StringComparison.OrdinalIgnoreCase),
            "delivery-v1" => path.StartsWith("api/delivery", StringComparison.OrdinalIgnoreCase),
            _ => true
        };
    });

    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Furniturio RESTful API (Toàn hệ thống)",
        Version = "v1",
        Description = "Toàn bộ RESTful API cho hệ thống Furniturio: Khách hàng, Quản trị (Admin), Kho (Warehouse) và Giao hàng (Delivery)."
    });
    options.SwaggerDoc("store-v1", new OpenApiInfo
    {
        Title = "Furniturio Customer & ML API",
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
    options.SwaggerDoc("delivery-v1", new OpenApiInfo
    {
        Title = "Furniturio Delivery API",
        Version = "v1",
        Description = "RESTful API dành cho Nhân viên giao hàng: Tổng quan ca giao, Đơn hàng, Lộ trình, Thu hộ COD, Thu nhập, Báo cáo sự cố."
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);

    static string FormatSchemaId(Type type)
    {
        if (type.IsGenericType)
        {
            var baseName = type.Name.Split('`')[0];
            var args = string.Join("_", type.GetGenericArguments().Select(FormatSchemaId));
            return $"{baseName}Of{args}";
        }

        var prefix = type.Namespace switch
        {
            "Website_BánNộiThất.Models.Api.Kho" => "Kho",
            "Website_BánNộiThất.Models.Api.Admin" => "Admin",
            _ => ""
        };
        return $"{prefix}{type.Name.Replace("+", "_")}";
    }
    options.CustomSchemaIds(FormatSchemaId);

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

        var sampleOrders = new List<Website_BánNộiThất.Data.GiaoHangDonHangRecord>
        {
            new()
            {
                OrderCode = "DH26121900005",
                ShipperId = shipperId,
                CustomerName = "Trần Văn Khách",
                CustomerPhone = "0900000002",
                DeliveryAddress = "45 Lê Duẩn, Hải Châu, Đà Nẵng",
                District = "Hải Châu",
                RouteOrder = 1,
                ScheduledWindow = "08:30 - 10:30",
                Status = "Delivering",
                CodAmount = 6800000m,
                ShippingFee = 0m,
                InstallationFee = 150000m,
                RequiresInstallation = true,
                AssignedDate = DateTime.Today,
                ChiTiets =
                [
                    new() { Sku = "SF-001", ProductName = "Sofa góc chữ L Milano", Quantity = 1, RequiresAssembly = true }
                ],
                LichSus =
                [
                    new() { Timestamp = DateTime.Now.AddHours(-3), Status = "Assigned", Note = "Điều phối phân công đơn cho nhân viên giao hàng." },
                    new() { Timestamp = DateTime.Now.AddHours(-2), Status = "PickedUp", Note = "Đã nhận hàng tại kho trung tâm." },
                    new() { Timestamp = DateTime.Now.AddHours(-1), Status = "Delivering", Note = "Đang trên đường giao đến khách hàng." }
                ]
            },
            new()
            {
                OrderCode = "DH26121900006",
                ShipperId = shipperId,
                CustomerName = "Nguyễn Minh Anh",
                CustomerPhone = "0912345678",
                DeliveryAddress = "128 Nguyễn Văn Linh, Thanh Khê, Đà Nẵng",
                District = "Thanh Khê",
                RouteOrder = 2,
                ScheduledWindow = "10:30 - 12:00",
                Status = "PickedUp",
                CodAmount = 1890000m,
                ShippingFee = 40000m,
                InstallationFee = 0m,
                RequiresInstallation = false,
                AssignedDate = DateTime.Today,
                ChiTiets =
                [
                    new() { Sku = "GH-001", ProductName = "Ghế thư giãn Nordic", Quantity = 1, RequiresAssembly = false }
                ],
                LichSus =
                [
                    new() { Timestamp = DateTime.Now.AddHours(-2), Status = "Assigned", Note = "Phân công đơn giao nhanh." },
                    new() { Timestamp = DateTime.Now.AddMinutes(-45), Status = "PickedUp", Note = "Đã kiểm hàng và xuất kho." }
                ]
            },
            new()
            {
                OrderCode = "DH26121900007",
                ShipperId = shipperId,
                CustomerName = "Lê Hoàng Nam",
                CustomerPhone = "0935112233",
                DeliveryAddress = "22 Võ Nguyên Giáp, Sơn Trà, Đà Nẵng",
                District = "Sơn Trà",
                RouteOrder = 3,
                ScheduledWindow = "14:00 - 16:00",
                Status = "Assigned",
                CodAmount = 8500000m,
                ShippingFee = 0m,
                InstallationFee = 200000m,
                RequiresInstallation = true,
                AssignedDate = DateTime.Today,
                ChiTiets =
                [
                    new() { Sku = "BA-001", ProductName = "Bàn ăn 6 ghế Oslo", Quantity = 1, RequiresAssembly = true }
                ],
                LichSus =
                [
                    new() { Timestamp = DateTime.Now.AddHours(-1), Status = "Assigned", Note = "Chờ nhân viên giao hàng lấy hàng tại kho." }
                ]
            },
            new()
            {
                OrderCode = "DH-REV-20",
                ShipperId = shipperId,
                CustomerName = "Tạ Minh Đạt",
                CustomerPhone = "0938002129",
                DeliveryAddress = "88 Ngô Quyền, Ngũ Hành Sơn, Đà Nẵng",
                District = "Ngũ Hành Sơn",
                RouteOrder = 4,
                ScheduledWindow = "08:00 - 10:00",
                Status = "Delivered",
                CodAmount = 5865000m,
                ShippingFee = 0m,
                InstallationFee = 120000m,
                RequiresInstallation = true,
                AssignedDate = DateTime.Today,
                ChiTiets =
                [
                    new() { Sku = "KE-001", ProductName = "Kệ tivi gỗ Ona", Quantity = 1, RequiresAssembly = true }
                ],
                LichSus =
                [
                    new() { Timestamp = DateTime.Now.AddHours(-5), Status = "Assigned", Note = "Phân công đơn trong ca sáng." },
                    new() { Timestamp = DateTime.Now.AddHours(-4), Status = "Delivered", Note = "Đã giao và lắp đặt hoàn tất cho khách." }
                ],
                KyNhan = new Website_BánNộiThất.Data.GiaoHangKyNhanRecord
                {
                    OrderCode = "DH-REV-20",
                    ReceiverName = "Tạ Minh Đạt",
                    AssemblyCompleted = true,
                    DeliveryNote = "Khách kiểm tra hàng nguyên vẹn.",
                    DeliveredAt = DateTime.Now.AddHours(-4)
                }
            }
        };

        deliveryDb.DonHangs.AddRange(sampleOrders);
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
        options.SwaggerEndpoint("/swagger/delivery-v1/swagger.json", "Giao hàng (delivery-v1)");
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
