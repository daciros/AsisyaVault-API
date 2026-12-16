# Manual de Despliegue — Docker, IIS Express Local y Entorno de Desarrollo

Este manual cubre los tres modos de despliegue y ejecución para **AsisyaVault API (.NET 8 + PostgreSQL)** y **AsisyaVault Web (React CRA + Tailwind)**.

---

## 1. Despliegue con Docker y Docker Compose

### Requisitos
- Docker Desktop / Docker Engine + Docker Compose v2.

### Pasos
1. En la raíz del repositorio, crea el archivo `.env` a partir de `.env.example`:
   ```bash
   cp .env.example .env
   ```
2. Ajusta `POSTGRES_PASSWORD`, `JWT_SECRET_KEY` y `ENCRYPTION_MASTER_KEY` en `.env`.
3. Construye y levanta los 3 servicios (`db`, `api`, `web`):
   ```bash
   docker compose up --build -d
   ```
4. Al iniciar `api`, las migraciones de EF Core (`db.Database.Migrate()`) y el seed de roles/admin se ejecutan automáticamente.
5. Verifica los servicios:
   - **Frontend:** `http://localhost:3000`
   - **API Swagger:** `http://localhost:8080/swagger`
   - **PostgreSQL:** `localhost:5432`
6. Para detener:
   ```bash
   docker compose down
   ```

---

## 2. Despliegue Local con IIS Express (Visual Studio 2022)

### Requisitos
- Visual Studio 2022 (carga de trabajo *ASP.NET y desarrollo web*), SDK .NET 8 y PostgreSQL 16 corriendo en `localhost:5432`.

### Pasos
1. Abre `AsisyaVault API/AsisyaVault API.sln` en **Visual Studio 2022**.
2. Verifica la cadena de conexión en `AsisyaVault API/AsisyaVault API/appsettings.json`:
   ```json
   "DefaultConnection": "Host=localhost;Port=5432;Database=asisya_vault_db;Username=asisya_admin;Password=AsisyaSecurePass123!"
   ```
3. En la barra superior de Visual Studio 2022, selecciona el perfil de ejecución **`IIS Express`** (definido en `Properties/launchSettings.json`: `http://localhost:54452` / `https://localhost:44314`).
4. Presiona **F5** (o *Iniciar*):
   - Visual Studio compilará el proyecto, levantará IIS Express, aplicará automáticamente las migraciones pendientes y abrirá Swagger en `https://localhost:44314/swagger`.
5. Si conectas el frontend contra IIS Express, actualiza `asisyavault-web/.env`:
   ```env
   REACT_APP_API_URL=https://localhost:44314
   ```

---

## 3. Entorno de Desarrollo Local (`dotnet run` + `npm start`)

### Requisitos
- .NET 8 SDK, Node.js 20+, PostgreSQL 16 (local o contenedor Docker).

### Pasos
1. **Base de datos PostgreSQL:**
   ```bash
   docker run --name asisya-postgres \
     -e POSTGRES_USER=asisya_admin \
     -e POSTGRES_PASSWORD=AsisyaSecurePass123! \
     -e POSTGRES_DB=asisya_vault_db \
     -p 5432:5432 -d postgres:16-alpine
   ```
2. **Backend (.NET 8 API):**
   ```bash
   cd "AsisyaVault API/AsisyaVault API"
   dotnet run
   ```
   - Disponible en `https://localhost:7168/swagger` y `http://localhost:5013/swagger`.
   - Las tablas, columnas nuevas y seed inicial se aplican automáticamente al arrancar.
3. **Frontend (Create React App + Tailwind):**
   ```bash
   cd asisyavault-web
   cp .env.example .env
   npm install
   npm start
   ```
   - Disponible en `http://localhost:3000`.

---

## 4. Pipeline CI/CD en GitHub Actions

El archivo [.github/workflows/ci-cd.yml](../.github/workflows/ci-cd.yml) ejecuta automáticamente en cada `push` / `pull_request`:
- **Backend:** `dotnet restore`, `dotnet build --configuration Release`, `dotnet test` y `docker build`.
- **Frontend:** `npm ci`, `CI=true npm run build` y `docker build`.
