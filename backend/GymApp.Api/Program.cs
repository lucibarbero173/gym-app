using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using GymApp.Api.Data;
using GymApp.Api.Hubs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ---------- Opciones ----------
builder.Services.Configure<JwtOptions>(config.GetSection(JwtOptions.Seccion));
builder.Services.Configure<EmailOptions>(config.GetSection(EmailOptions.Seccion));
builder.Services.Configure<FrontendOptions>(config.GetSection(FrontendOptions.Seccion));
builder.Services.Configure<GimnasioOptions>(config.GetSection(GimnasioOptions.Seccion));
builder.Services.Configure<AlmacenamientoOptions>(config.GetSection(AlmacenamientoOptions.Seccion));
builder.Services.Configure<AlertasOptions>(config.GetSection(AlertasOptions.Seccion));
builder.Services.Configure<NegocioOptions>(config.GetSection(NegocioOptions.Seccion));
builder.Services.Configure<GamificacionOptions>(config.GetSection(GamificacionOptions.Seccion));

var jwt = config.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException(
        "Falta 'Jwt:Key' (mínimo 32 caracteres). Configurala con: dotnet user-secrets set \"Jwt:Key\" \"<clave larga y aleatoria>\"");

var urlFront = config[$"{FrontendOptions.Seccion}:Url"] ?? new FrontendOptions().Url;

// ---------- Base de datos ----------
var connectionString = config.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Falta 'ConnectionStrings:Default' en user-secrets.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

// ---------- Identity ----------
builder.Services
    .AddIdentityCore<ApplicationUser>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        o.SignIn.RequireConfirmedEmail = false; // se puede entrar sin confirmar; los avisos solo van a emails confirmados
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<IdentityErrorDescriberEs>();

// ---------- Autenticación JWT ----------
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, DispositivoAuthHandler>(DispositivoAuthHandler.Esquema, null)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        // SignalR (WebSockets) no puede mandar headers: el token viaja en la query string, solo para el hub.
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments(OcupacionHub.Ruta))
                    ctx.Token = token;
                return Task.CompletedTask;
            }
        };
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

// ---------- Límite de intentos en endpoints públicos de auth ----------
// Intentos por minuto y por IP ("Seguridad:IntentosAuthPorMinuto", 20 por defecto).
var intentosAuth = config.GetValue("Seguridad:IntentosAuthPorMinuto", 20);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = intentosAuth, Window = TimeSpan.FromMinutes(1) }));
});

// ---------- CORS ----------
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(urlFront.TrimEnd('/'))
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

// ---------- Services ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IReloj, Reloj>();
builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();
builder.Services.AddScoped<IHistorialService, HistorialService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IEmailCuentaService, EmailCuentaService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISocioService, SocioService>();
builder.Services.AddScoped<IPlanService, PlanService>();
builder.Services.AddScoped<IActividadService, ActividadService>();
builder.Services.AddScoped<IMembresiaService, MembresiaService>();
builder.Services.AddScoped<IPagoService, PagoService>();
builder.Services.AddScoped<IResumenService, ResumenService>();
builder.Services.AddScoped<IMiCuentaService, MiCuentaService>();
builder.Services.AddScoped<IAsistenciaService, AsistenciaService>();
builder.Services.AddScoped<IAccesoService, AccesoService>();
builder.Services.AddScoped<IAccesoNotificador, AccesoNotificador>();
builder.Services.AddScoped<IDispositivoService, DispositivoService>();
builder.Services.AddScoped<IProfesorService, ProfesorService>();
builder.Services.AddScoped<IEjercicioService, EjercicioService>();
builder.Services.AddScoped<IRutinaService, RutinaService>();
builder.Services.AddScoped<IEntrenamientoService, EntrenamientoService>();
builder.Services.AddScoped<IAlumnoService, AlumnoService>();
builder.Services.AddScoped<IObjetivoService, ObjetivoService>();
builder.Services.AddScoped<IEvolucionService, EvolucionService>();
builder.Services.AddScoped<IDashboardSocioService, DashboardSocioService>();
builder.Services.AddScoped<INotificacionService, NotificacionService>();
builder.Services.AddScoped<IAlertasService, AlertasService>();
builder.Services.AddScoped<IGastoService, GastoService>();
builder.Services.AddScoped<IEquipamientoService, EquipamientoService>();
builder.Services.AddScoped<IRiesgoService, RiesgoService>();
builder.Services.AddScoped<IIntelligenceService, IntelligenceService>();
builder.Services.AddScoped<IGamificacionService, GamificacionService>();
builder.Services.AddScoped<IGamificacionAdminService, GamificacionAdminService>();
builder.Services.AddSingleton<IAlmacenamientoArchivos, AlmacenamientoLocal>();
builder.Services.AddSingleton<IProcesadorImagenes, ProcesadorImagenes>();
builder.Services.AddSingleton<IQrTokenService, QrTokenService>();
builder.Services.AddMemoryCache();
builder.Services.AddSignalR()
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHostedService<CierreAsistenciasBackgroundService>();
builder.Services.AddHostedService<AlertasBackgroundService>();

if (string.IsNullOrWhiteSpace(config[$"{EmailOptions.Seccion}:Usuario"]))
    builder.Services.AddScoped<IEmailService, LogEmailService>();
else
    builder.Services.AddScoped<IEmailService, SmtpEmailService>();

// ---------- API ----------
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<OcupacionHub>(OcupacionHub.Ruta);

// Solo en Development:
//   --reset-db  borra la base y la vuelve a crear con los datos de prueba (la usan las pruebas automáticas, en su propia base).
//   --demo      borra la base y la carga con datos de demostración.
var demo = app.Environment.IsDevelopment() && args.Contains("--demo");
if (app.Environment.IsDevelopment() && (demo || args.Contains("--reset-db")))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    app.Logger.LogWarning("Recreando la base de datos {Base}…", db.Database.GetDbConnection().Database);
    await db.Database.EnsureDeletedAsync();
    await db.Database.MigrateAsync();
}
await DbSeeder.SeedAsync(app.Services, demo);

app.Run();
