
using Auth.Microservice.Modelos;
using Auth.Microservice.Repositorios.Contrato;
using Auth.Microservice.Repositorios.Implementacion;
using Auth.Microservice.Repositorios.Interfaces;
using Auth.Microservice.Utilidades;
using GestionIntApi.Repositorios.Implementacion;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Models;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;










var builder = WebApplication.CreateBuilder(args);
// ?? JWT ENV
builder.WebHost.UseUrls("http://0.0.0.0:7000");


var jwtSecret =
    Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
    ?? builder.Configuration["JwtSettings:SecretKey"];

if (string.IsNullOrWhiteSpace(jwtSecret))
{
    throw new Exception("JWT_SECRET_KEY no configurada");
}

var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.WebHost.UseUrls("http://0.0.0.0:7000");


//var jwtSettings = builder.Configuration.GetSection("JwtSettings");
//var key = Encoding.ASCII.GetBytes(jwtSettings["SecretKey"]);
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false,
        ClockSkew = TimeSpan.Zero
    };

    // ?? CLAVE PARA SIGNALR
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];

            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) &&
                path.StartsWithSegments("/adminhub"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();


builder.Services.AddSignalR();




//builder.Configuration["JwtSettings:SecretKey"] = Environment.GetEnvironmentVariable("JWT_SECRET_KEY");



builder.Services.AddDbContext<MicroservicioAuthDBcontext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("sqlConection")
        , sqlOptions => sqlOptions.EnableRetryOnFailure());




});


//builder.Services.AddTransient(typeof(IGenrericRepository<>), typeof(GenericRepository<>));
AppContext.SetSwitch("Microsoft.Data.SqlClient.DisableCertificateValidation", true);
builder.Services.AddTransient(typeof(IGenericRepository<>), typeof(GenericRepository<>));
/*  AppContext.SetSwitch("Microsoft.Data.SqlClient.DisableCertificateValidation", true);*/

builder.Services.AddCors(options => {
    options.AddPolicy("NuevaPolitica", app =>
    {
        app.AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod()
        .SetIsOriginAllowed(origin => true)
        .SetIsOriginAllowedToAllowWildcardSubdomains();
    });

}
  );


// Usar CORS

// Add services to the container.

builder.Services.AddAutoMapper(typeof(AutoMapperPerfil));
builder.Services.AddScoped<IRolRepository, RolRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

builder.Services.AddScoped<IMenuRepository, MenuRepository>();



builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.WriteIndented = true;
    //options.JsonSerializerOptions.Converters.Add(new DateTimeConverter());*/
    //  options.JsonSerializerOptions.PropertyNamingPolicy = null; // Desactivar la pol?tica de nombres de propiedad para respetar los nombres tal como est?n en el DTO
    // Agregar un convertidor personalizado si es necesario

    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.WriteIndented = true;
    //options.JsonSerializerOptions.Converters.Add(new JsonDateTimeConverter("dd/MM/yyyy"));

});



builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Microservicio de Clientes y Pedidos",
        Version = "v1",
        Description = "API REST para gestión de clientes, pedidos y estadísticas"
    });

    // Configuración de autenticación JWT en Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingrese el token JWT en el formato: Bearer {token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();
app.UseCors("NuevaPolitica");
// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
    app.UseSwagger();
    app.UseSwaggerUI();
//}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller}/{action=Index}/{id?}");
//app.UseHttpsRedirection();


using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<MicroservicioAuthDBcontext>();

    try
    {
        context.Database.EnsureCreated();

        // PASO DEFINITIVO: Si no hay menús, los insertamos manualmente por código
        if (!context.Menus.Any())
        {
            var menus = new List<Menu> {
                new Menu { Id = 1, Nombre = "DashBoard", Icono = "dashboard", Url = "/pages/DashBoard" },
                new Menu { Id = 2, Nombre = "Cliente", Icono = "payments", Url = "/pages/Cliente" },
                new Menu { Id = 3, Nombre = "Pedido", Icono = "person", Url = "/pages/Pedido" }
            };
            context.Menus.AddRange(menus);

            // Insertar el Rol si no existe
            if (!context.Rol.Any(r => r.Id == 1))
                context.Rol.Add(new Rol { Id = 1, Descripcion = "Administrador" });

            context.SaveChanges();

            // Relacionar el Rol 1 con los Menús
            if (!context.MenuRols.Any())
            {
                context.MenuRols.AddRange(
                    new MenuRol { RolId = 1, MenuId = 1 },
                    new MenuRol { RolId = 1, MenuId = 2 },
                    new MenuRol { RolId = 1, MenuId = 3 }
                );
                context.SaveChanges();
            }
            Console.WriteLine("? Datos de Dashboard inyectados con éxito en Docker.");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error sincronizando: " + ex.Message);
    }
}


app.Run();

// Usa esto en lugar de 'Program'
public interface IAuthMarker { }