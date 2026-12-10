using System.Text;
using API.Helper;
using API.Middleware;
using BLL;
using BLL.Interfaces;
using DAL;
using DAL.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Dapper;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Model;
using Model.Settings;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ---------- Logging có cấu trúc (Serilog) ----------
builder.Host.UseSerilog((ctx, lc) => lc
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30));

// ---------- Kết nối SQL Server (Dapper) ----------
var connectionString = builder.Configuration.GetConnectionString("PhongKham")
                       ?? throw new InvalidOperationException("Thiếu chuỗi kết nối PhongKham.");
builder.Services.AddSingleton<IDbConnectionFactory>(new DbConnectionFactory(connectionString));

// ---------- DI: DAL ----------
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<IBenhNhanRepository, BenhNhanRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();

// ---------- DI: BLL ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IAuditLogBusiness, AuditLogBusiness>();
builder.Services.AddScoped<IAuthBusiness, AuthBusiness>();
builder.Services.AddScoped<IUserBusiness, UserBusiness>();
builder.Services.AddScoped<IBenhNhanBusiness, BenhNhanBusiness>();

// ---------- JWT ----------
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
          ?? throw new InvalidOperationException("Thiếu cấu hình Jwt.");
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException("Jwt:Key phải dài tối thiểu 32 ký tự.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;   // giữ nguyên tên claim: sub, role, name...
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt.Issuer,
            ValidateAudience = true, ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        o.Events = new JwtBearerEvents
        {
            // 401: thiếu / sai / hết hạn token
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                return ResponseWriter.WriteAsync(ctx.HttpContext, 401, "Chưa đăng nhập hoặc token không hợp lệ / đã hết hạn.");
            },
            // 403: đã đăng nhập nhưng không đủ quyền
            OnForbidden = ctx => ResponseWriter.WriteAsync(ctx.HttpContext, 403, "Bạn không có quyền thực hiện thao tác này.")
        };
    });
builder.Services.AddAuthorization();

// ---------- MVC / validation / Swagger / CORS ----------
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o =>
    {
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var errors = ctx.ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
            return new BadRequestObjectResult(ResponseModel.Fail("Dữ liệu không hợp lệ.", errors, ctx.HttpContext.TraceIdentifier));
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Phòng khám API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Dán access token (không cần gõ 'Bearer ')."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
    var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
});

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

// ================= Pipeline =================
var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Health check (có kiểm tra kết nối CSDL)
app.MapGet("/health", async (IDbConnectionFactory factory) =>
{
    var dbOk = true;
    try
    {
        using var conn = factory.Create();
        await conn.ExecuteScalarAsync<int>("SELECT 1");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Không kết nối được CSDL.");
        dbOk = false;
    }
    return Results.Json(new { status = dbOk ? "Healthy" : "Unhealthy", database = dbOk, time = DateTime.UtcNow },
        statusCode: dbOk ? 200 : 503);
}).AllowAnonymous();

// Seed admin / demo users
using (var scope = app.Services.CreateScope())
{
    try { await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration, app.Logger); }
    catch (Exception ex) { app.Logger.LogError(ex, "Seed dữ liệu thất bại."); }
}

app.Run();

public partial class Program { }   // phục vụ integration test sau này
