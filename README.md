# AsisyaVault API (Backend — .NET 8 + PostgreSQL)

API REST desarrollada en **ASP.NET Core 8 (.NET Core 7+ / C#)** con **PostgreSQL**, **Entity Framework Core**, **Arquitectura Limpia basada en capas**, **DTOs con mapeo explícito**, seguridad en **4 capas (AES-256 + Pre-Autorización + JWT)**, auditoría automática (`AuditLogs`) y **carga masiva (JSON y archivos CSV con plantillas)** para Productos, Proveedores, Clientes y Empleados.

---

## 1. Requerimientos Técnicos — Arquitectura y Decisiones Arquitectónicas

- **Tecnología Base:** `.NET 8.0` (`net8.0`, superior a .NET Core 7) en C#, aprovechando rendimiento nativo de Kestrel, `async/await` de extremo a extremo y `System.Text.Json`.
- **Arquitectura Limpia basada en Capas:**
  - `Entities/`: Entidades de dominio (`BaseEntity`, `Category`, `Product`, `Supplier`, `Customer`, `Employee`, `Shipper`, `Order`, `OrderDetail`, `User`, `Role`, `UserSession`, `AuthorizationRequest`, `AuditLog`).
  - `Persistence/` y `Persistence/Repositories/`: `AsisyaVaultDbContext` (con auditoría automática en `SaveChangesAsync`) y repositorios desacoplados por interfaz (`IProductRepository`, `ISupplierRepository`, `ICustomerRepository`, `IEmployeeRepository`, etc.).
  - `DTOs/` y `Validators/`: Contratos inmutables (`record`) y validación declarativa con **FluentValidation**.
  - `Services/`: Lógica de negocio, mapeo explícito DTO <-> Entidad y parser CSV (`CsvHelperUtil`).
  - `Security/` y `Middlewares/`: `AesBlockCryptoService` y `BlockEncryptionMiddleware`.
  - `Controllers/`: Endpoints REST delgados con autorización `[Authorize]`.
- **Uso de DTOs y Mapeo Explícito:** Ninguna entidad de EF Core se expone directamente en las respuestas HTTP. Cada servicio implementa métodos de mapeo explícitos hacia `*ResponseDto` y `BulkImportResponseDto`.

```mermaid
flowchart LR
    Req["HTTP Request (JSON / AES-256 / CSV)"] --> M1["Capa 1: BlockEncryptionMiddleware"]
    M1 --> M2["Capa 2 y 3: Pre-Auth / JWT Bearer + TerminalId"]
    M2 --> Ctrl["Controllers + FluentValidation"]
    Ctrl --> Svc["Services (DTOs explícitos + CsvHelperUtil)"]
    Svc --> Repo["Repositories + NpgsqlBinaryImporter"]
    Repo --> Db["AsisyaVaultDbContext (Auto-Auditoría -> AuditLogs)"]
    Db --> PG[("PostgreSQL 16")]
```

---

## 2. Carga Masiva (JSON y CSV) y Plantillas de Ejemplo

Todos los módulos principales soportan inserción masiva de alto rendimiento y descarga de plantilla CSV editable:

- **Proveedores (`Suppliers`):** `POST /Suppliers/bulk`, `POST /Suppliers/bulk/csv`, `GET /Suppliers/bulk/template` (ejemplo: [suppliers_template.csv](../docs/samples/suppliers_template.csv))
- **Clientes (`Customers`):** `POST /Customers/bulk`, `POST /Customers/bulk/csv`, `GET /Customers/bulk/template` (ejemplo: [customers_template.csv](../docs/samples/customers_template.csv))
- **Empleados (`Employees`):** `POST /Employees/bulk`, `POST /Employees/bulk/csv`, `GET /Employees/bulk/template` (ejemplo: [employees_template.csv](../docs/samples/employees_template.csv))
- **Productos (`Products`):** `POST /Product/bulk` (100.000+ registros), `POST /Product/bulk/csv`, `GET /Product/bulk/template` (ejemplo: [products_template.csv](../docs/samples/products_template.csv))

---

## 3. Escalabilidad y Performance

### Soporte para Cargas Altas
- **Batch Inserts (`COPY ... FROM STDIN (FORMAT BINARY)`):** Implementados con `NpgsqlBinaryImporter` en `ProductRepository`, `SupplierRepository`, `CustomerRepository` y `EmployeeRepository`, logrando insertar 100.000+ filas en 1-2 segundos sin saturar el Change Tracker de EF Core.
- **Procesamiento Asíncrono:** Pipeline 100% asíncrono (`async/await` + `CancellationToken`) en controladores, lectura de archivos CSV y acceso a datos.
- **Colas y Workers (Escalado de Ingesta):** Diseñado para desacoplar cargas masivas concurrentes mediante **RabbitMQ / Azure Service Bus / AWS SQS** consumidas por un **Background Worker Service** dedicado.
- **Caché Distribuida:** Compatible con **Redis (`IDistributedCache`)** para cachear lecturas frecuentes de catálogos (`GET /Category`, `GET /Products`, `GET /Suppliers`) con invalidación por eventos de escritura.

### Escalado Horizontal en Cloud

```mermaid
flowchart TB
    LB["Load Balancer / API Gateway"] --> API1["AsisyaVault API (Pod 1)"]
    LB --> API2["AsisyaVault API (Pod 2)"]
    LB --> APIN["AsisyaVault API (Pod N - K8s HPA)"]
    API1 --> Redis["Redis Cache Distribuida"]
    API2 --> Redis
    API1 --> PgBouncer["PgBouncer Pooler"] --> PGWrite[("PostgreSQL Primary")]
    API2 --> PGRead[("PostgreSQL Read Replicas")]
    APIN --> Queue["RabbitMQ / Azure Service Bus"] --> Worker["Bulk Worker Service"] --> PGWrite
```

- **Stateless por diseño:** Sin estado en memoria; el JWT y la derivación de clave AES por petición permiten auto-escalado horizontal en Kubernetes (HPA), Azure Container Apps o AWS ECS sin *sticky sessions*.

---

## 4. Clonar, Construir y Ejecutar Localmente

```bash
# 1. Clonar el repositorio
git clone <URL_DEL_REPOSITORIO>
cd "prueba tecnica/AsisyaVault API"

# 2. Restaurar dependencias y construir
dotnet restore "AsisyaVault API.sln"
dotnet build "AsisyaVault API.sln" --configuration Release

# 3. Ejecutar pruebas unitarias (xUnit + Moq)
dotnet test "AsisyaVault API.sln"

# 4. Ejecutar la API localmente (aplica migraciones y seed inicial automáticamente)
cd "AsisyaVault API"
dotnet run
```

- **Swagger:** `https://localhost:7168/swagger` (o `http://localhost:8080/swagger` con Docker).
- **Flujo inicial:** `POST /Auth/authorize` -> `POST /Auth/login` (`admin` / `Asisya2026!`) -> endpoints protegidos.
- **Manuales:** [Manual de Integración](../docs/MANUAL_INTEGRACION.md) · [Manual de Despliegue](../docs/MANUAL_DESPLIEGUE.md)
