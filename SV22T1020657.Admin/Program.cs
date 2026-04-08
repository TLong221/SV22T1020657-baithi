using Microsoft.AspNetCore.Authentication.Cookies;
using SV22T1020657.Admin.AppCodes;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.DataLayers.SQLServer;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Lấy Connection String ngay từ đầu để sử dụng cho DI
string connectionString = builder.Configuration.GetConnectionString("SV22T1020657DB")
    ?? throw new InvalidOperationException("ConnectionString 'SV22T1020657DB' not found.");

// Add services to the container.
builder.Services.AddHttpContextAccessor();

// SỬA TẠI ĐÂY: Đăng ký IOrderRepository và khởi tạo kèm connectionString
builder.Services.AddScoped<IOrderRepository>(provider => new OrderRepository(connectionString));

builder.Services.AddControllersWithViews()
                .AddMvcOptions(option =>
                {
                    option.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
                });

// Configure Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(option =>
                {
                    option.Cookie.Name = "SV22T1020657.Admin";
                    option.LoginPath = "/Account/Login";
                    option.AccessDeniedPath = "/Account/AccessDenied";
                    option.ExpireTimeSpan = TimeSpan.FromDays(7);
                    option.SlidingExpiration = true;
                    option.Cookie.HttpOnly = true;
                    option.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                });

// Configure Session
builder.Services.AddSession(option =>
{
    option.IdleTimeout = TimeSpan.FromHours(2);
    option.Cookie.HttpOnly = true;
    option.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

//Configure Routing
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

//Configure default format
var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

//Configure Application Context
ApplicationContext.Configure
(
    httpContextAccessor: app.Services.GetRequiredService<IHttpContextAccessor>(),
    webHostEnvironment: app.Services.GetRequiredService<IWebHostEnvironment>(),
    configuration: app.Configuration
);

//Initialize Business Layer Configuration
SV22T1020657.BusinessLayers.Configuration.Initialize(connectionString);

app.Run();