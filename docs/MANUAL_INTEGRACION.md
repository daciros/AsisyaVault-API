# Manual de Integración — AsisyaVault (Backend .NET 8 + Frontend React + Postman)

Este manual describe cómo integrar clientes (React SPA, Postman u otros servicios) con **AsisyaVault API** respetando el flujo completo de seguridad en 4 capas, pre-autorización, usuarios/roles y auditoría automática.

---

## 1. Flujo de Autenticación y Pre-Autorización

1. **Paso 1 — Pre-Autorización (`POST /Auth/authorize`):**
   - Primera petición pública a la API.
   - Body: `{ "origin": "AsisyaVault.Web", "ipAddress": "127.0.0.1" }` (si `ipAddress` es `null`, la API detecta la IP real del cliente).
   - La API genera un JWT de pre-autorización (`purpose: "login_authorization"`), lo guarda en la tabla **`Authorizations`** de PostgreSQL y lo retorna.
2. **Paso 2 — Login (`POST /Auth/login`):**
   - Enviar header `Authorization: Bearer <token_de_authorize>`.
   - Body: `{ "username": "admin", "password": "Asisya2026!", "terminalId": "web-001", "criterio": "login" }`.
   - La API valida el token contra `Authorizations` (activo, vigente y no usado), valida las credenciales contra la tabla **`Users`**, marca la pre-autorización como usada, registra la sesión en **`UserSessions`** y retorna el **JWT de sesión**.
3. **Paso 3 — Peticiones de Negocio:**
   - Enviar `Authorization: Bearer <jwt_sesion>` en todos los endpoints protegidos (`/Category`, `/Products`, `/Orders`, `/OrderDetails`, `/Customers`, `/Suppliers`, `/Employees`, `/Shippers`, `/Roles`, `/Users`, `/AuditLogs`).

---

## 2. Cifrado por Bloques (AES-256-CBC + PKCS7)

- Para comunicación cifrada de extremo a extremo, el cliente envía el header `X-Encrypted: true` y el body envuelto en `{ "payload": "<Base64(IV_16_bytes + Ciphertext)>" }`:
  - En `/Auth/authorize` y `/Auth/login` se usa `SHA-256(ENCRYPTION_MASTER_KEY)`.
  - En el resto de endpoints se usa `SHA-256(jwt_sesion)`.
- El frontend (`asisyavault-web/src/core/interceptors/httpClient.ts`) realiza este cifrado y descifrado de forma transparente en cada request y response.

---

## 3. Usuarios, Roles y Auto-Registro de Empleados

- Al iniciar la API por primera vez, se crean automáticamente los roles **`Admin`**, **`Empleado`** y **`Cliente`**, y el usuario inicial **`admin` / `Asisya2026!`**.
- Al crear un usuario vía `POST /Users` con rol **`Empleado`** (por `RoleId` o `RoleName: "Empleado"`), el backend crea automáticamente el registro asociado en la tabla **`Employees`** y guarda `EmployeeId` en `Users`.

---

## 4. Auditoría Automática (`AuditLogs`)

- Cada operación `CREATE`, `UPDATE` o `DELETE` ejecutada sobre cualquier entidad de negocio queda registrada automáticamente en **`AuditLogs`** con `EntityName`, `EntityId`, `Action`, `PerformedBy` (usuario del JWT), `OldValues`, `NewValues` y `Timestamp`.
- Consultar historial: `GET /AuditLogs?entityName=Product&action=UPDATE&performedBy=admin&page=1&size=20`.

---

## 5. Integración con Postman

1. Abre la carpeta `AsisyaVault API/postman/` (o importa `AsisyaVault_API.postman_collection.json` y `AsisyaVault_Local.postman_environment.json`).
2. Selecciona el entorno **AsisyaVault Local**.
3. Ejecuta en orden:
   1. `POST /Auth/authorize (Pre-Autorización)` -> guarda `auth_token`.
   2. `POST /Auth/login` -> usa `{{auth_token}}` y guarda `jwt_token`.
   3. Cualquier endpoint CRUD o `POST /Product/bulk` (100.000 productos).
