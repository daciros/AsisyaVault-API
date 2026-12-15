using System.Text;
using AsisyaVault_API.Middlewares;
using AsisyaVault_API.Persistence;
using AsisyaVault_API.Persistence.Repositories;
using AsisyaVault_API.Security;
using AsisyaVault_API.Services;
using AsisyaVault_API.Validators;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. Base de datos PostgreSQL
builder.Services.AddDbContext<AsisyaVaultDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Autenticación JWT (Capa 3)
var jwtKey = builder.Configuration["JwtSettings:SecretKey"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// 3. CORS para React SPA (Create React App en :3000)
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactSpaPolicy", policy =>
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// 4. Servicios, Repositorios, Seguridad y Validadores
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<AesBlockCryptoService>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IShipperRepository, ShipperRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IShipperService, ShipperService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateProductValidator>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "AsisyaVault API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingresa el token JWT. Ejemplo: Bearer {token}"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Aplicar migraciones pendientes automáticamente al iniciar (crea BD, tablas y columnas faltantes)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AsisyaVaultDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbMigration");
    try
    {
        logger.LogInformation("Verificando y aplicando migraciones pendientes de PostgreSQL...");
        db.Database.Migrate();

        // Seed inicial de Roles y Usuario administrador si la tabla Users está vacía
        if (!db.Roles.Any())
        {
            var adminRole = new AsisyaVault_API.Entities.Role { RoleName = "Admin", Description = "Administrador del sistema" };
            var employeeRole = new AsisyaVault_API.Entities.Role { RoleName = "Empleado", Description = "Empleado (se registra automáticamente en Employees)" };
            var clientRole = new AsisyaVault_API.Entities.Role { RoleName = "Cliente", Description = "Usuario cliente" };
            db.Roles.AddRange(adminRole, employeeRole, clientRole);

            var crypto = scope.ServiceProvider.GetRequiredService<AesBlockCryptoService>();
            db.Users.Add(new AsisyaVault_API.Entities.User
            {
                Username = "admin",
                Email = "admin@asisyavault.local",
                PasswordHash = crypto.ComputeSha256Hex("Asisya2026!"),
                FirstName = "Administrador",
                LastName = "AsisyaVault",
                RoleId = adminRole.RoleId,
                IsActive = true
            });
            db.SaveChanges();
        }

        logger.LogInformation("Base de datos sincronizada correctamente.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error al aplicar migraciones automáticas en PostgreSQL.");
        throw;
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("ReactSpaPolicy");

// --- ORDEN DE LAS 4 CAPAS ---
app.UseMiddleware<BlockEncryptionMiddleware>(); // Capa 1: Cifrado por bloques
app.UseAuthentication();                        // Capa 3: Validación JWT
app.UseAuthorization();                         // Capa 3: Permisos de endpoints

app.MapControllers();

app.Run();
