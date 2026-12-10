# Olomove

## Produkční provoz v Dockeru

`docker compose up -d` spustí PostgreSQL, pgAdmin, ASP.NET Core v režimu Production, sestavený Nuxt server a Nginx. Před prvním startem zkopíruj `.env.example` do `.env` a vyplň všechna hesla a e-maily; bezpečné produkční výchozí heslo neexistuje.

```bash
cp .env.example .env
# Vyplň .env podle deploy/README.md.
docker compose up -d
```

Postup instalace Dockeru na Ubuntu, domény **olomove.michalsmajzr.cz**, Nginxu a HTTPS v kontejnerech, zálohování a obnovy najdeš v [deploy/README.md](deploy/README.md). UFW ani SSH se nemění.

Databáze používá pojmenovaný volume `postgres_data`, pgAdmin `pgadmin_data` a ASP.NET ukládá přihlašovací klíče do `aspnet_keys`. Data zůstanou po zastavení nebo znovuvytvoření kontejnerů. **`docker compose down -v` volumes smaže — na produkci ho nepoužívej.** Při změně Compose projektu nebo přesunu na jiný server ověř připojené volumes a obnov data ze zálohy.

Produkční Compose vystavuje veřejně pouze porty 80/443 kontejnerového Nginxu. API, Nuxt a PostgreSQL nemají port hostitele; pgAdmin je pouze na localhostu a používá se přes SSH tunel. Certbot je součástí Compose pod profilem `tools`; první certifikát vydej podle návodu a nastav pravidelnou obnovu.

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
