# AsisyaVault API (Backend — .NET 8 + PostgreSQL)

API REST desarrollada en **ASP.NET Core 8 (Visual Studio 2022)** con **PostgreSQL**, **Entity Framework Core**, seguridad en **4 capas (AES-256 + Pre-Autorización + JWT)**, auditoría automática (`AuditLogs`) y carga masiva de **100.000+ productos**.

---

## 1. Arquitectura de Capas y Flujo de Petición

```mermaid
flowchart LR
    Req["HTTP Request (JSON o AES-256)"] --> M1["Capa 1: BlockEncryptionMiddleware"]
    M1 --> M2["Capa 2 y 3: Pre-Auth / JWT Bearer + TerminalId"]
    M2 --> Ctrl["Controllers + FluentValidation"]
    Ctrl --> Svc["Services (DTOs explícitos)"]
    Svc --> Repo["Repositories + NpgsqlBinaryImporter"]
    Repo --> Db["AsisyaVaultDbContext (Auto-Auditoría -> AuditLogs)"]
    Db --> PG[("PostgreSQL 16")]
```

### Estructura de Carpetas (`AsisyaVault API/`)
- `Entities/`: `BaseEntity`, `Category`, `Product`, `Supplier`, `Customer`, `Employee`, `Shipper`, `Order`, `OrderDetail`, `User`, `Role`, `UserSession`, `AuthorizationRequest`, `AuditLog`.
- `Persistence/`: `AsisyaVaultDbContext` (con auditoría automática en `SaveChangesAsync`) y `Repositories/` (consultas multiparámetro `.AsNoTracking()` + `COPY FROM STDIN`).
- `DTOs/` y `Validators/`: Contratos explícitos y validaciones con FluentValidation.
- `Services/`: Lógica de negocio (`AuthService`, `ProductService`, `OrderService`, etc.).
- `Security/` y `Middlewares/`: `AesBlockCryptoService` y `BlockEncryptionMiddleware`.
- `Controllers/`: Endpoints REST para todas las entidades, roles, usuarios (auto-registro en `Employees` para rol `Empleado`) y `AuditLogs`.
- `tests/AsisyaVault.UnitTests/`: Pruebas unitarias con `xUnit` + `Moq`.
- `postman/`: Colección y entorno en formato `.yaml` y `.json`.

---

## 2. Ejecución Local y Pruebas

```bash
# Ejecutar API (aplica migraciones y seed inicial automáticamente)
cd "AsisyaVault API"
dotnet run

# Ejecutar pruebas unitarias
cd ..
dotnet test "AsisyaVault API.sln"
```

- **Swagger:** `https://localhost:7168/swagger` (o `https://localhost:44314/swagger` en IIS Express).
- **Flujo inicial:** `POST /Auth/authorize` (origen + IP) -> `POST /Auth/login` (`admin` / `Asisya2026!`) -> endpoints protegidos.
- **Manuales completos:** [Manual de Integración](../docs/MANUAL_INTEGRACION.md) · [Manual de Despliegue](../docs/MANUAL_DESPLIEGUE.md)
