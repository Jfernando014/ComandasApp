<div align="center">

# 🍽️ ComandasApp — Real-Time Restaurant Order Management System

**Plataforma Full-Stack en tiempo real para digitalizar restaurantes de Menú del Día: toma de pedidos en mesa, cocina KDS, caja, analítica semanal e integración de menú diario por WhatsApp**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Blazor](https://img.shields.io/badge/Blazor-WebAssembly-512BD4?style=flat-square&logo=blazor&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![GraphQL](https://img.shields.io/badge/GraphQL-HotChocolate_14-E10098?style=flat-square&logo=graphql&logoColor=white)](https://chillicream.com/docs/hotchocolate)
[![SignalR](https://img.shields.io/badge/Realtime-SignalR-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/signalr)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-EF_Core_10-4169E1?style=flat-square&logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?style=flat-square&logo=docker&logoColor=white)](https://www.docker.com/)

</div>

---

## 📖 Descripción General

**ComandasApp** elimina los cuellos de botella, pérdidas de comandas en papel y demoras entre salón, cocina y caja en restaurantes de **Menú del Día** con rotación diaria de platos. Sincroniza en tiempo real estados de mesa, comandas agrupadas por plato, alertas sonoras en cocina, platos agotados y cobros.

### ✨ Módulos Implementados
- **Menú del Día + WhatsApp (`/menu-admin` y `/api/daily-menu/*`):** Actualización diaria pegando el mensaje de WhatsApp (o vía webhook/bot con `X-Api-Key`), control 1-tap de platos agotados en vivo y exportación formateada lista para pegar en WhatsApp.
- **Mapa Vivo de Mesas (`/`):** Grid dinámico con estados semánticos (`Libre`, `Pidiendo`, `Espera`, `Listo`, `Demora`), filtros, toma de comanda multi-plato/multi-comensal (`PlateNumber`), ampliación de comandas y alertas en tiempo real cuando cocina termina un pedido.
- **Pizarra de Cocina KDS (`/kitchen`):** Vista multi-columna responsiva, agrupación por plato, resumen total de platos pendientes por preparar, alertas de demora (`>= 15m`), alertas sonoras offline (Web Audio API), cancelación con confirmación y cierre por entrega.
- **Caja, Historial y Estadísticas (`/history`, `/stats`, `/help`):** Cobro en `Efectivo` (con cálculo automático de vueltas), `Tarjeta` y `Transferencia`; historial con selector de calendario semanal; estadísticas semanales (Ventas Totales, `% vs sem. pasada`, Hora Pico, Plato Estrella, gráfico Balance/Tráfico y recaudo por método de pago).
- **Turnos por PIN y Roles (`/login` y `/more`):** Acceso rápido con teclado numérico PIN (PBKDF2-SHA256 + JWT HMAC-SHA256) para `Administrador`, `Mesero`, `Cocina` y `Caja`, más gestión de personal y grupos por rol en SignalR.
- **PWA & Producción:** Manifiesto PWA instalable en tablets/celulares, `Dockerfile` multi-stage, `docker-compose.yml` con healthchecks y pipeline CI en GitHub Actions.

---

## 🏗️ Arquitectura & Stack Tecnológico

Diseñado bajo **Clean Architecture y Domain-Driven Design (DDD)**:

```text
ComandasApp.slnx
├── ComandasApp.Domain/          # Agregados (Order, DailyMenu, Table, Payment, StaffUser), invariantes y PinHasher
├── ComandasApp.Application/     # CQRS (MediatR 12), WhatsAppMenuParser/Formatter, analítica semanal
├── ComandasApp.Contracts/       # DTOs compartidos y lógica KDS reutilizable entre Backend y Cliente WASM
├── ComandasApp.Infrastructure/  # EF Core 10, PostgreSQL (Npgsql), migraciones y ComandasDbSeeder
├── ComandasApp/                 # Host ASP.NET Core 10, GraphQL (HotChocolate 14), REST APIs, Auth JWT y SignalR Hub
├── ComandasApp.Client/          # SPA Blazor WebAssembly + SignalR + Web Audio + PWA
└── ComandasApp.Test/            # Pruebas unitarias y de ciclo de vida E2E con xUnit
```

| Capa | Tecnologías |
| :--- | :--- |
| **Backend & API** | C#, .NET 10, ASP.NET Core, HotChocolate 14 (GraphQL), Minimal APIs, MediatR 12, SignalR |
| **Frontend** | Blazor WebAssembly (.NET 10), Tailwind CSS, SignalR Client, Web Audio API, PWA |
| **Base de Datos** | PostgreSQL 16, Entity Framework Core 10 (`Npgsql`) |
| **DevOps & QA** | Docker multi-stage, Docker Compose, GitHub Actions CI, xUnit |

---

## 🚀 Ejecución Local

### Opción 1 — Stack completo con Docker Compose (Producción local)
```bash
docker compose up -d --build
```
Disponible en `http://localhost:8080` (health check en `GET /health`).

### Opción 2 — Desarrollo local (BD en Docker + Hot Reload .NET)
```bash
docker compose up -d db
dotnet run --project ComandasApp/ComandasApp.csproj
```
En el primer arranque se aplican automáticamente las migraciones y se siembran 10 mesas (`M1–M10`), el menú del día inicial y los perfiles de turno por defecto:

| Perfil | Rol | PIN inicial |
| :--- | :--- | :---: |
| Administrador | Jefe de Sala (`Admin`) | `1234` |
| Mesero 1 | Mesero (`Waiter`) | `1111` |
| Cocina | Cocina (`Kitchen`) | `2222` |
| Caja | Caja (`Cashier`) | `3333` |

### 📲 API REST de Menú del Día / WhatsApp
- `GET /api/daily-menu/today` — Obtiene el menú del día actual.
- `GET /api/daily-menu/today/whatsapp-text` — Devuelve el menú formateado para compartir por WhatsApp (excluye agotados).
- `POST /api/daily-menu/import-whatsapp` — Importa y publica el menú diario desde texto de WhatsApp (acepta header `X-Api-Key` opcional configurado en `DailyMenuApi:ApiKey`).

### 🧪 Pruebas Automatizadas
```bash
dotnet test ComandasApp.slnx
```

---

## 👤 Autor

**Juan Fernando Portilla Collazos**  
Ingeniería de Sistemas — Universidad del Cauca  
[Portafolio Web](https://bootstrapportfolio-sable.vercel.app/) · [GitHub](https://github.com/Jfernando014) · [LinkedIn](https://www.linkedin.com/in/juan-fernando-portilla-collazos-86839a3a8)
