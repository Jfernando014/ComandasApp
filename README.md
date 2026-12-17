<div align="center">

# 🍽️ ComandasApp

### Plataforma Full-Stack en Tiempo Real para Restaurantes de Menú del Día

*Toma de pedidos multi-plato en mesa · Pizarra de Cocina KDS con alertas sonoras · Caja y Cierre Diario · Integración con WhatsApp · Analítica Semanal*

[![CI Build & Test](https://github.com/Jfernando014/ComandasApp/actions/workflows/ci.yml/badge.svg)](https://github.com/Jfernando014/ComandasApp/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Blazor](https://img.shields.io/badge/Blazor-WebAssembly_PWA-512BD4?style=flat-square&logo=blazor&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![GraphQL](https://img.shields.io/badge/GraphQL-HotChocolate_14-E10098?style=flat-square&logo=graphql&logoColor=white)](https://chillicream.com/docs/hotchocolate)
[![SignalR](https://img.shields.io/badge/Realtime-SignalR-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/signalr)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16_+_EF_Core_10-4169E1?style=flat-square&logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Docker](https://img.shields.io/badge/Docker-Multi--Stage-2496ED?style=flat-square&logo=docker&logoColor=white)](https://www.docker.com/)
[![Tests](https://img.shields.io/badge/xUnit-53_Passing-2ea44f?style=flat-square)](ComandasApp.Test/)

</div>

---

## 📖 Descripción General

**ComandasApp** resuelve los cuellos de botella operativos reales en restaurantes de **Menú del Día** (almuerzos ejecutivos con rotación diaria de platos): elimina comandas perdidas en papel, demoras invisibles entre salón y cocina, y el desgaste diario de reescribir el menú a mano.

Todo el ciclo —desde publicar el menú del día pegando el mensaje de WhatsApp hasta cobrar la mesa y exportar el cierre de caja— se sincroniza en tiempo real mediante **SignalR** entre celulares de meseros, pantallas de cocina y caja.

---

## 🔄 Flujo Operativo en Tiempo Real

```mermaid
flowchart LR
    WA["📲 Menú por WhatsApp / Admin"] -->|"POST /api/daily-menu/import-whatsapp"| MENU["📋 Menú del Día Vivo"]
    MENU -->|"SignalR: DailyMenuUpdated"| WAIT["📱 Mesero (/ Mesas)"]
    WAIT -->|"GraphQL: createOrder / addItems"| KDS["👨‍🍳 Cocina KDS (/kitchen)"]
    KDS -->|"SignalR: OrderStatusChanged"| WAIT
    KDS -->|"Comenzar → Listo"| CASH["💳 Caja & Cobro"]
    WAIT -->|"Mover mesa / Cobrar"| CASH
    CASH -->|"Efectivo / Tarjeta / Transferencia"| HIST["📅 Historial & Cierre CSV/WA"]
    HIST --> STATS["📊 Estadísticas Semanales"]
```

---

## ✨ Funcionalidades Principales

| Módulo | Capacidades |
| :--- | :--- |
| **Menú del Día + WhatsApp** (`/menu-admin`) | Importador inteligente de texto de WhatsApp (detecta Entrada, Principio, Proteína, Bebida, precios COP `$15.000` y recargos `+$3.000`), selector rápido de platos frecuentes en 1 toque, toggle en vivo `Disponible / Agotado` sincronizado al instante y exportación formateada lista para pegar en WhatsApp. |
| **Mapa Vivo de Mesas** (`/`) | Grid dinámico con estados semánticos (`Libre`, `Pidiendo`, `Espera`, `Listo`, `Demora`), filtros, toma de comanda **multi-plato / multi-comensal** (`PlateNumber`), ampliación de comandas, **cambio de mesa en vivo** y alerta instantánea cuando cocina marca un pedido listo. |
| **Pizarra de Cocina KDS** (`/kitchen`) | Vista multi-columna responsiva (1 a 4 columnas), tarjetas agrupadas por plato (`Plato #1, #2...`), panel **Total pendiente por preparar** agregado por plato, detección automática de demora (`>= 15m`), alertas sonoras offline (Web Audio API), cancelación con confirmación y cierre por entrega. |
| **Caja, Historial y Cierre** (`/history`) | Cobro en **Efectivo** (billetes rápidos y cálculo automático de vueltas), **Tarjeta** y **Transferencia**; historial con calendario semanal, detalle expandible, cobro diferido y exportación de **Cierre de Caja a WhatsApp y CSV**. |
| **Estadísticas Semanales** (`/stats`) | Ventas Totales con comparativa `% vs semana pasada`, Hora Pico en zona horaria Colombia (`America/Bogota`), Plato Estrella, gráfico interactivo **Ventas / Tráfico** (Lun–Dom) y recaudo por método de pago. |
| **Turnos por PIN, Roles y Mesas** (`/login`, `/more`, `/tables-admin`) | Acceso rápido por PIN táctil o teclado físico (PBKDF2-SHA256 + JWT HMAC-SHA256) con roles `Admin`, `Waiter`, `Kitchen` y `Cashier`, gestión de personal, gestión de mesas y grupos por rol en SignalR. |

---

## 🏗️ Arquitectura (Clean Architecture + DDD)

```mermaid
flowchart TB
    Client["ComandasApp.Client\nBlazor WebAssembly + PWA + SignalR + Web Audio"]
    Host["ComandasApp (Host ASP.NET Core 10)\nGraphQL HotChocolate 14 · Minimal APIs · JWT Auth · OrderHub"]
    App["ComandasApp.Application\nCQRS (MediatR 12) · WhatsApp Parser/Formatter · Analytics"]
    Domain["ComandasApp.Domain\nAggregates: Order, DailyMenu, Table, Payment, StaffUser · PinHasher"]
    Infra["ComandasApp.Infrastructure\nEF Core 10 · Npgsql · Migrations · ComandasDbSeeder"]
    Contracts["ComandasApp.Contracts\nShared DTOs · KitchenBoardHelper · DailyCloseFormatter"]
    DB[("PostgreSQL 16")]

    Client -->|"GraphQL / REST / WebSockets"| Host
    Client -.-> Contracts
    Host --> App
    Host --> Infra
    Host -.-> Contracts
    App --> Domain
    App -.-> Contracts
    Infra --> App
    Infra --> Domain
    Infra --> DB
```

```text
ComandasApp.slnx
├── ComandasApp.Domain/          # Entidades, agregados, máquina de estados, invariantes y PinHasher
├── ComandasApp.Application/     # Comandos/Queries CQRS (MediatR 12), WhatsApp parser/formatter y analítica
├── ComandasApp.Contracts/       # DTOs compartidos, KitchenBoardHelper y DailyCloseFormatter
├── ComandasApp.Infrastructure/  # DbContext EF Core 10, configuraciones Fluent API, repositorios, migraciones y seed
├── ComandasApp/                 # Host ASP.NET Core 10, GraphQL, Minimal APIs, Auth JWT y SignalR Hub
├── ComandasApp.Client/          # SPA Blazor WebAssembly, PWA, Tailwind CSS, servicios GraphQL/SignalR y componentes
├── ComandasApp.Test/            # 53 pruebas xUnit (dominio, handlers, parser WhatsApp, seguridad PIN y flujo E2E)
├── Dockerfile                   # Build multi-stage (.NET 10 SDK -> ASP.NET 10 runtime no-root)
├── docker-compose.yml           # Orquestación app + PostgreSQL 16 con healthchecks
└── .github/workflows/ci.yml     # Pipeline CI automático (restore, build Release y test)
```

---

## 🧭 Mapa de Pantallas

| Ruta | Pantalla | Descripción |
| :--- | :--- | :--- |
| `/login` | Acceso por PIN | Teclado táctil + teclado físico (`0–9`, `Enter`) y selector de integrante |
| `/` | Mesas | Mapa en vivo, filtros, toma multi-plato, cambio de mesa y cobro |
| `/kitchen` | Pizarra KDS | Cola priorizada de cocina, resumen de preparación y alertas sonoras |
| `/menu-admin` | Menú del Día | Precio base, agotados en vivo, platos frecuentes e importador WhatsApp |
| `/tables-admin` | Gestión de Mesas | Alta, edición de código/capacidad y activación de mesas |
| `/history` | Historial y Cierre | Calendario semanal, cobro diferido, cierre WhatsApp y descarga CSV |
| `/stats` | Estadísticas | Rendimiento semanal, hora pico, plato estrella y gráfico diario |
| `/help` | Ayuda y Soporte | Preguntas frecuentes, restablecer terminal y reporte técnico |
| `/more` | Más y Perfil | Perfil activo, gestión Admin de personal/PINs y cierre de sesión |

---

## 🔌 Referencia de APIs y Tiempo Real

### GraphQL (`/graphql`)
- **Queries:** `activeOrders`, `orderById`, `tables`, `todayMenu`, `todayMenuWhatsAppText`, `menuCategories`, `products`, `orderHistory`, `weeklySalesStats`
- **Mutations:** `createOrder`, `addItemsToOrder`, `updateOrderStatus`, `cancelOrder`, `transferOrderTable`, `payAndCloseOrder`, `publishDailyMenu`, `importDailyMenuFromWhatsApp`, `toggleDailyMenuItemAvailability`, `addDishToDailyMenu`, `removeDishFromDailyMenu`, `updateDailyMenuDetails`, `createTable`, `updateTable`, `toggleTableActive`, `createProduct`, `updateProduct`, `toggleProductAvailability`

### REST API — Menú del Día y WhatsApp (`/api/daily-menu/*`)
- `GET /api/daily-menu/today` — Menú del día actual agrupado por categorías
- `GET /api/daily-menu/today/whatsapp-text` — Texto listo para WhatsApp (excluye agotados)
- `POST /api/daily-menu/import-whatsapp` — Importa y publica el menú diario desde un mensaje de WhatsApp (acepta `X-Api-Key` opcional para webhooks / n8n / Evolution API)
- `POST /api/daily-menu/publish` · `PUT /api/daily-menu/details` · `POST /api/daily-menu/dishes` · `PATCH /api/daily-menu/items/{productId}/toggle` · `DELETE /api/daily-menu/items/{productId}`

```bash
curl -X POST http://localhost:8080/api/daily-menu/import-whatsapp \
  -H "Content-Type: application/json" \
  -d '{
    "text": "Menú del Día $15.000\nEntrada: Sancocho, Fruta\nPrincipio: Frijol, Fideos\nProteína: Carne de Res, Pollo sudado, Chuleta (+$3.000)\nBebida: Jugo de lulo, Limonada"
  }'
```

### Auth PIN & Health (`/api/auth/*`, `/health`)
- `GET /api/auth/staff` · `POST /api/auth/login-pin` · `GET /api/auth/me`
- `GET /api/auth/staff/all` *(Admin)* · `POST /api/auth/staff` *(Admin)* · `PATCH /api/auth/staff/{id}/toggle` *(Admin)*
- `GET /health` — Verificación de salud del host y conectividad PostgreSQL

### SignalR Hub (`/orderhub`)
- **Eventos:** `OrderCreated`, `OrderUpdated`, `OrderStatusChanged`, `DailyMenuUpdated`
- **Grupos automáticos por rol:** `Role:Admin`, `Role:Waiter`, `Role:Kitchen`, `Role:Cashier`

---

## 🚀 Ejecución Local y Despliegue

### Opción 1 — Stack completo con Docker Compose (Producción)
```bash
docker compose up -d --build
```
La aplicación queda disponible en `http://localhost:8080` (`GET /health`).

### Opción 2 — Desarrollo local (PostgreSQL en Docker + Hot Reload .NET)
```bash
docker compose up -d db
dotnet run --project ComandasApp/ComandasApp.csproj
```

En el primer arranque se aplican automáticamente las migraciones EF Core y `ComandasDbSeeder` crea 10 mesas (`M1–M10`), el menú inicial de hoy y los perfiles de turno por defecto:

| Perfil | Rol | PIN inicial |
| :--- | :--- | :---: |
| Administrador | Jefe de Sala (`Admin`) | `1234` |
| Mesero 1 | Mesero (`Waiter`) | `1111` |
| Cocina | Cocina (`Kitchen`) | `2222` |
| Caja | Caja (`Cashier`) | `3333` |

### ⚙️ Variables de Entorno Principales

| Variable | Descripción | Valor por defecto |
| :--- | :--- | :--- |
| `ConnectionStrings__DefaultConnection` | Cadena de conexión PostgreSQL | `Host=localhost;Port=5432;Database=ComandasAppDb;...` |
| `Security__SigningKey` | Clave secreta HMAC-SHA256 para firmar tokens JWT | Clave dev (reemplazar en producción) |
| `DailyMenuApi__ApiKey` | Header `X-Api-Key` opcional para proteger webhooks de WhatsApp | Vacío (abierto en local) |
| `Database__AutoMigrate` | Ejecuta `Database.MigrateAsync()` al iniciar | `true` |
| `Cors__AllowedOrigins__0` | Orígenes CORS permitidos en producción | Abierto en desarrollo |

---

## 🧪 Pruebas Automatizadas

```bash
dotnet test ComandasApp.slnx --configuration Release
```

Cobertura actual: **53 pruebas xUnit** cubriendo invariantes de dominio (`Order`, `Table`, `DailyMenu`, `Payment`, `StaffUser`, `PinHasher`), parser/formateador de WhatsApp, cálculo de precios autoritativo, KDS, cambio de mesa, cierre de caja CSV/WhatsApp, analítica semanal y ciclo de vida completo E2E.

---

## 👤 Autor

**Juan Fernando Portilla Collazos**  
Ingeniería de Sistemas — Universidad del Cauca  
[Portafolio Web](https://bootstrapportfolio-sable.vercel.app/) · [GitHub](https://github.com/Jfernando014) · [LinkedIn](https://www.linkedin.com/in/juan-fernando-portilla-collazos-86839a3a8)
