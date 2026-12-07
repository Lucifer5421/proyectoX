using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SubastaYa.Api.Configuracion;
using SubastaYa.Api.Hubs;
using SubastaYa.Api.Middleware;
using SubastaYa.Api.Servicios;
using SubastaYa.Api.Workers;
using SubastaYa.Infrastructure.Persistencia;
using SubastaYa.Infrastructure.Seed;

var builder = WebApplication.CreateBuilder(args);

// Persistencia
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Autenticación por JWT. El servidor no guarda sesiones: confía en el token porque
// puede recalcular su firma con la clave secreta, que vive en user-secrets.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Clave"]!)),
            ClockSkew = TimeSpan.Zero
        };

        // Sin esto, ASP.NET renombra los claims estándar y "sub" deja de leerse.
        opciones.MapInboundClaims = false;
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<IServicioDePasswords, ServicioDePasswords>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IServicioDeUsuarios, ServicioDeUsuarios>();
builder.Services.AddScoped<IServicioDeAutenticacion, ServicioDeAutenticacion>();
builder.Services.AddScoped<IServicioDeItems, ServicioDeItems>();
builder.Services.AddScoped<IServicioDeInventario, ServicioDeInventario>();
builder.Services.AddScoped<IServicioDeCorreo, ServicioDeCorreo>();
builder.Services.AddScoped<IServicioDeSubastas, ServicioDeSubastas>();
builder.Services.AddScoped<IServicioDeBilleteras, ServicioDeBilleteras>();
builder.Services.AddScoped<IServicioDePujas, ServicioDePujas>();

builder.Services.Configure<OpcionesAntiSniping>(
    builder.Configuration.GetSection(OpcionesAntiSniping.Seccion));
builder.Services.Configure<OpcionesWorker>(
    builder.Configuration.GetSection(OpcionesWorker.Seccion));

builder.Services.AddHostedService<AdjudicacionWorker>();
builder.Services.AddSignalR();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(opciones =>
{
    opciones.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegar solamente el token, sin escribir 'Bearer' adelante."
    });

    opciones.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", documento), new List<string>() }
    });
});

builder.Services.AddCors(opt => opt.AddPolicy("Frontend", p =>
    p.WithOrigins("http://127.0.0.1:5500", "http://localhost:5500")
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials()));

var app = builder.Build();

app.UseMiddleware<ManejadorDeExcepcionesMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<SubastaHub>("/hubs/subastas");
app.Services.AplicarDatosSemilla();
app.Run();
