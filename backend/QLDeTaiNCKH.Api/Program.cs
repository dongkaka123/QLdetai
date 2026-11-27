using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using QLDeTaiNCKH.Api.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Giữ nguyên tên thuộc tính PascalCase/camelCase rõ ràng? Mặc định camelCase chuẩn REST rất dễ đọc cho React,
        // hoặc giữ nguyên tên trường CSDL PascalCase? Đặt PropertyNamingPolicy = null giúp cả C# và React dùng ĐÚNG 100% tên cột CSDL (MaHocVien, DiemTBC, IdDeTai...)!
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Đăng ký các dịch vụ dùng chung đơn giản, tường minh (không qua tầng trừu tượng rườm rà)
builder.Services.AddSingleton<DbHelper>();
builder.Services.AddScoped<ControlServices>();
builder.Services.AddScoped<RuleEngineService>();

// Cấu hình xác thực JWT Bearer
string secretKey = builder.Configuration["Jwt:SecretKey"] ?? "MTA_QL_DETAI_NCKH_2026_SECRET_KEY_32BYTES_MIN!";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "QLDeTaiNCKH.Api",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "QLDeTaiNCKH.Client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// Đảm bảo thư mục lưu kho tệp ngoài CSDL tồn tại (mục 4.4.2)
string storageRoot = app.Configuration["StorageRoot"] ?? @"D:\QL_DETAI_NCKH\src\storage";
Directory.CreateDirectory(Path.Combine(storageRoot, "reports"));
Directory.CreateDirectory(Path.Combine(storageRoot, "scans"));

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
