using CloudinaryDotNet;
using Hangfire;
using Hangfire.MemoryStorage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using STOMS.Service.SignalR;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using STOMS.API.Mapping;
using STOMS.Repository.DBContext;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Implementations;
using STOMS.Service.Services.Interfaces;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Load appsettings.Development.local.json khi chạy Development (file chứa key local, đã gitignore)
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddJsonFile("appsettings.Development.local.json", optional: true, reloadOnChange: false);

// Cấu hình để chạy trên Docker/Render
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenAnyIP(8080); // Render yêu cầu chạy ở port 8080
});
// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "Chỉ cần dán JWT (không cần gõ Bearer phía trước). Ví dụ: eyJhbGc...",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer"
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Add Memory Cache
builder.Services.AddMemoryCache();

// Add HttpClient for Brevo API
builder.Services.AddHttpClient();
builder.Services.AddHttpClient<IEmailService, EmailService>();

// Add Cloudinary
var cloudinaryAccount = new Account(
    builder.Configuration["CloudinarySettings:CloudName"],
    builder.Configuration["CloudinarySettings:ApiKey"],
    builder.Configuration["CloudinarySettings:ApiSecret"]
);
var cloudinary = new Cloudinary(cloudinaryAccount);
builder.Services.AddSingleton(cloudinary);

// Add DbContext
builder.Services.AddDbContext<STOMSContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add SignalR
builder.Services.AddSignalR();

//IgnoreCycles
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});

// Add CORS (origins từ config/env để deploy Render: CORS__AllowedOrigins hoặc Cors:AllowedOrigins)
var allowedOrigins = builder.Configuration["Cors:AllowedOrigins"]?.Split(';', StringSplitOptions.RemoveEmptyEntries)
    ?? new[] { "http://localhost:5173", "http://localhost:3000", "http://127.0.0.1:5500", "http://localhost:5500", "https://www.stoms.site" };
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policyBuilder =>
        {
            policyBuilder.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()
                .SetIsOriginAllowedToAllowWildcardSubdomains();
        });
});

// JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        RoleClaimType = "roleId",
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
    };
    // SignalR gửi JWT qua query access_token (WebSocket không set header Authorization)
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                context.Token = accessToken;
            return Task.CompletedTask;
        }
    };
});

// AutoMapper
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile(new ServiceMappingProfile());
    cfg.AddProfile(new MapperProfile());
});

// Services
builder.Services.AddScoped<IImageStorageService, ImageStorageService>();
builder.Services.AddScoped<IFaceRecognitionService, FaceRecognitionService>();
builder.Services.AddSingleton<AwsRekognitionHelper>();
builder.Services.AddScoped<IAssignmentService, AssignmentService>();
builder.Services.AddScoped<IAttachmentService, AttachmentService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IAuthSessionService, AuthSessionService>();
builder.Services.AddScoped<IBorrowingService, BorrowingService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IContractService, ContractService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ICourseSubjectService, CourseSubjectService>();
builder.Services.AddScoped<IEquipmentBorrowingService, EquipmentBorrowingService>();
builder.Services.AddScoped<IEquipmentReservationService, EquipmentReservationService>();
builder.Services.AddScoped<IEquipmentService, EquipmentService>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IEventSessionService, EventSessionService>();
builder.Services.AddScoped<IEventSessionSkillService, EventSessionSkillService>();
builder.Services.AddScoped<IEventSessionTopicService, EventSessionTopicService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IMemberSkillService, MemberSkillService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IRequestService, RequestService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<ISkillService, SkillService>();
builder.Services.AddScoped<ISubjectService, SubjectService>();
builder.Services.AddScoped<ISubjectSessionService, SubjectSessionService>();
builder.Services.AddScoped<ISubjectSkillService, SubjectSkillService>();
builder.Services.AddScoped<ITaskReportService, TaskReportService>();
builder.Services.AddScoped<ITeamService, TeamService>();
builder.Services.AddScoped<ITeamSessionService, TeamSessionService>();
builder.Services.AddScoped<ITeamTopicService, TeamTopicService>();
builder.Services.AddScoped<ITopicService, TopicService>();
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IWalletService, WalletService>();
builder.Services.AddScoped<IContributionService, ContributionService>();
builder.Services.AddScoped<IUserDeviceService, UserDeviceService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<JwtHelper>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Background jobs (Hangfire)
builder.Services.AddHangfire(config =>
{
    config.UseSimpleAssemblyNameTypeSerializer()
          .UseRecommendedSerializerSettings()
          .UseMemoryStorage();
});
builder.Services.AddHangfireServer();
builder.Services.AddScoped<IBackgroundJobService, BackgroundJobService>();


var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("AllowFrontend");

app.UseExceptionHandler(appError =>
{
    appError.Run(async context =>
    {
        context.Response.ContentType = "application/json";
        var exception = context.Features.Get<IExceptionHandlerPathFeature>()?.Error;

        if (exception is NotFoundException)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new { message = exception.Message });
        }
        else if (exception is ConflictException)
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new { message = exception.Message });
        }
        else if (exception is UnauthorizedAuthenticationException)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = exception.Message });
        }
        else if (exception is EmailDeliveryFailedException)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new { message = exception.Message });
        }
        else if (exception is ArgumentException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { message = exception.Message });
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new { message = "Đã xảy ra lỗi" });
        }
    });
});

//app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHub<NotificationHub>("/hubs/notifications").RequireAuthorization();

// Hangfire Dashboard (no auth configured here; add later if needed)
app.UseHangfireDashboard("/hangfire");

// Register recurring jobs
RecurringJob.AddOrUpdate<IBackgroundJobService>(
    "process-session-statuses",
    svc => svc.ProcessSessionStatusesAsync(),
    "*/5 * * * *"); // every 5 minutes

//RecurringJob.AddOrUpdate<IBackgroundJobService>(
//    "process-borrowing-statuses",
//    svc => svc.ProcessBorrowingStatusesAsync(),
//    "0 */12 * * *"); // every 12 hours

// Borrowing - giờ hành chính
RecurringJob.AddOrUpdate<IBackgroundJobService>(
    "process-borrowing-statuses-business-hours",
    svc => svc.ProcessBorrowingStatusesAsync(),
    "*/15 8-21 * * *"); // mỗi 15p từ 8h → 21h45

// Borrowing - ngoài giờ
RecurringJob.AddOrUpdate<IBackgroundJobService>(
    "process-borrowing-statuses-off-hours",
    svc => svc.ProcessBorrowingStatusesAsync(),
    "0 0-7/2,22-23 * * *");// mỗi 2h từ 0-7h và 22,23h

RecurringJob.AddOrUpdate<IBackgroundJobService>(
    "borrowing-daily-reminder",
    svc => svc.SendDailyDueBorrowingReminderAsync(),
    "0 12 * * *"); // 12:00 trưa mỗi ngày

RecurringJob.AddOrUpdate<IBackgroundJobService>(
    "sessions-and-reservations-daily",
    svc => svc.NotifySessionsAndReservationsTodayAsync(),
    "0 0 * * *"   // 0 phút, 0 giờ → 12:00 đêm mỗi ngày
);
//RecurringJob.AddOrUpdate<IBackgroundJobService>(
//    "sessions-and-reservations-daily",
//    svc => svc.NotifySessionsAndReservationsTodayAsync(),
//    "*/30 8-21 * * *");

app.Run();
