# Stack Tecnológico

## Lenguajes y frameworks
- Backend: C# / .NET 11, ASP.NET Core, API REST, Clean Architecture
- Frontend: React + Vite + Tailwind CSS (mobile-first)
- Base de datos: SQL Server
- ORM: Entity Framework Core

## Bases de datos y servicios
- BD principal: SQL Server
- Cache: no requerida en el MVP
- Correo transaccional (recuperación de contraseña): por definir (ver decisiones pendientes)
- APIs externas: ninguna en el MVP. WhatsApp se usa mediante enlace `https://wa.me/<teléfono>?text=...`

## Estructura de la solución
```
Today.slnx
├── Today.Domain          Entidades, enums, reglas de negocio
├── Today.Application     Casos de uso, DTOs, validaciones, interfaces
├── Today.Infrastructure  EF Core, SQL Server, servicios externos
└── Today.API             Endpoints REST, auth, DI, configuración
```
Frontend: carpeta `Today.Web/` (React + TypeScript, Vite, Tailwind CSS v4, React Router). Pantallas placeholder por ruta en `src/pages/`; cliente HTTP en `src/lib/api.ts`; proxy de `/api` hacia la API en `vite.config.ts`.

## Comandos de infraestructura
- Restaurar y compilar: `dotnet build Today.slnx`
- Arrancar API: `dotnet run --project Today.API`
- Testear: `dotnet test Today.slnx` (proyectos de test por crear)
- Migraciones: `dotnet ef migrations add <Nombre> --project Today.Infrastructure --startup-project Today.API`
- Aplicar migraciones: `dotnet ef database update --project Today.Infrastructure --startup-project Today.API`
- Frontend: `npm install` / `npm run dev` / `npm run build` / `npm run lint` (desde `Today.Web/`)
- Desplegar: por definir

## Versiones exactas
| Herramienta | Versión |
|---|---|
| .NET SDK / TargetFramework | net11.0 |
| SQL Server | por definir |
| Node | por definir |
| React | 19.3 |
| Vite | 8.4 |
| Tailwind CSS | 4.3 |
| TypeScript | 7.1 |
| React Router | 7.18 |
| EF Core | acorde a net11.0 (por fijar al instalar) |

## Decisiones tomadas
| Tema | Decisión | Feature |
|---|---|---|
| Autenticación | JWT propio emitido por la API, con hash BCrypt (BCrypt.Net-Next) | feature_001 |
| Acceso con Google | Fuera del MVP; se añade después sin reescribir la auth | feature_001 |
| Proveedor de correo para recuperación | SMTP propio con MailKit; servidor configurable por entorno | feature_001 |
| Moneda de la tienda | Una moneda por tienda (L, MXN, USD). Cambiable sólo mientras la tienda no tenga pedidos; con el primer pedido queda fijada | feature_002 |
| Rubro de la tienda | Texto libre opcional (hasta 80 caracteres); sin lista fija en el MVP | feature_002 |
| Zona horaria de la tienda | "Hoy" se calcula en la zona horaria configurada en cada tienda. Se persiste como identificador IANA (`TimeZoneId`), mientras los instantes se siguen guardando en UTC. Las fechas de entrega (`DateOnly`) se comparan con la fecha local de esa zona. En tiendas nuevas se usa `TODAY_DEFAULT_TIME_ZONE_ID`, con `America/Mexico_City` como valor predeterminado si no está configurada | feature_004 |
| Lectura de Excel/CSV | `ExcelDataReader` para leer `.xlsx` y `.csv` fila a fila, sin usar `DataSet`; la validación de columnas, tipos y reglas de negocio queda en la aplicación. Se añade `System.Text.Encoding.CodePages` para soportar las codificaciones de CSV. Límite del MVP: 5 MB y 2.000 filas | feature_006 |

## Decisiones pendientes
Cada una se resuelve en la feature indicada y se registra aquí.
| Tema | Opciones | Feature |
|---|---|---|
| Servidor SMTP de producción | Gmail, Brevo, Outlook, dominio propio | feature_001 (antes de desplegar) |
