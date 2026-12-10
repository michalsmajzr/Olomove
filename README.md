# Olomove

## Lokální vývoj bez produkčního Compose

Pro vývoj spusť vlastní lokální PostgreSQL na `localhost:5432` a nastav connection string přes .NET user-secrets nebo proměnnou `ConnectionStrings__DefaultConnection`. Produkční databázi pro vývoj nepoužívej. Výchozí Compose je nyní určený pro produkci a databázi do hostitele nepublikuje.

Ve složce `Olomove`:

```bash
dotnet restore
dotnet watch run
```

Ve složce `NuxtUI` (Node.js 24 a pnpm dle `package.json`):

```bash
corepack enable
pnpm install --frozen-lockfile
pnpm dev
```

Frontend běží na [http://localhost:3000](http://localhost:3000). Ve vývoji Nuxt proxy standardně cílí na `http://localhost:5147`, při samostatném produkčním běhu na `http://localhost:5000`. V Dockeru cíl přepisuje `NUXT_API_PROXY_TARGET`.

EF migrace z adresáře `Olomove`:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add NazevMigrace
dotnet ef database update
```
