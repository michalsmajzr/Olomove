# Nasazení na Ubuntu: Docker, Nginx a HTTPS

Všechny aplikace i Nginx běží v Docker Compose. UFW ani SSH tento postup nemění. Doména `olomove.michalsmajzr.cz` musí mít DNS A záznam na IP serveru; AAAA používej jen při funkční IPv6. Porty 80/443 musí být dostupné a volné. Pokud už hostitelský Nginx obsluhuje další weby, nejdřív naplánuj společné směrování; dva procesy nemohou současně obsadit stejné porty.

## 1. Instalace Dockeru na čisté Ubuntu

```bash
sudo apt update
sudo apt install -y ca-certificates curl git
sudo install -m 0755 -d /etc/apt/keyrings
sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
sudo chmod a+r /etc/apt/keyrings/docker.asc
sudo tee /etc/apt/sources.list.d/docker.sources > /dev/null <<EOF
Types: deb
URIs: https://download.docker.com/linux/ubuntu
Suites: $(. /etc/os-release && echo "${UBUNTU_CODENAME:-$VERSION_CODENAME}")
Components: stable
Architectures: $(dpkg --print-architecture)
Signed-By: /etc/apt/keyrings/docker.asc
EOF
sudo apt update
sudo apt install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
sudo systemctl enable --now docker
sudo docker compose version
```

Pokud máš starší Docker z distribučních balíčků, vyřeš jejich konflikty podle [oficiálního návodu](https://docs.docker.com/engine/install/ubuntu/). Nginx ani Certbot přes apt neinstaluj; běží v Compose.

## 2. Konfigurace projektu

Nahraj/klonuj projekt například do `/opt/olomove`, dál spouštěj příkazy z této složky:

```bash
cd /opt/olomove
cp .env.example .env
chmod 600 .env
nano .env
```

`cp` použij jen při prvním nastavení, existující `.env` zachovej. Vyplň všechny hodnoty podle příkladu. Pro `POSTGRES_PASSWORD`, `APP_DB_PASSWORD` a `PGADMIN_DEFAULT_PASSWORD` vygeneruj pokaždé jiné heslo pomocí `openssl rand -hex 32`. Administrátorské heslo musí splnit požadavky Identity; vygeneruj je takto:

```bash
printf 'Aa1!%s\n' "$(openssl rand -hex 32)"
```

Vyplň i `PGADMIN_DEFAULT_EMAIL`, `INITIAL_ADMIN_EMAIL` a jméno administrátora. `.env` necommituj. Změna hodnot v `.env` nezmění hesla už existujících účtů.

Síť `172.30.50.0/24` nesmí kolidovat s LAN/VPN/jinými Docker sítěmi. Při změně uprav společně subnet, gateway, pevné IP služeb a `ReverseProxy__KnownProxies`. API důvěřuje Nginxu `172.30.50.4` a Nuxtu `172.30.50.3`.

## 3. Spuštění a první certifikát

```bash
sudo docker compose config --quiet
sudo docker compose up -d --build
sudo docker compose ps
sudo docker compose --profile tools run --rm certbot certonly --webroot -w /var/www/letsencrypt -d olomove.michalsmajzr.cz
sudo docker compose restart nginx
sudo docker compose exec -T nginx nginx -t
curl -I https://olomove.michalsmajzr.cz
```

Certbot se zeptá na e-mail a souhlas s podmínkami. Do vydání certifikátu Nginx automaticky používá HTTP konfiguraci pro ACME a ostatním HTTP požadavkům vrací 503. Po úspěšném vydání certifikátu restart vybere HTTPS konfiguraci. Při dalším startu už se existující certifikát použije automaticky. Pokud vydání selže, ověř DNS, případný AAAA záznam a dostupnost portu 80.

Nginx zpřístupňuje jen 80/443, směruje `/api/` přímo do ASP.NET a ostatní do Nuxtu. API, Nuxt a PostgreSQL nemají port hostitele. pgAdmin poslouchá jen na `127.0.0.1:8080`. Nginx obsahuje TLS 1.2/1.3, HTTPS redirect, bezpečnostní hlavičky, omezení spojení, rate limit webu/API a přísnější limit přihlášení. Neznámé domény/SNI odmítá. Změny konfigurace v `deploy/nginx` aktivuj `sudo docker compose restart nginx`.

Limity jsou podle IP: při více uživatelích za jednou školní IP sleduj chyby 429 a uprav rate/burst. Nastavení předpokládá přímý provoz z internetu; před přidáním CDN musíš omezit důvěryhodné proxy a správně zpracovat klientské IP. Objemový DDoS vyžaduje ochranu poskytovatele/CDN.

API běží v Production/Release, Nuxt jako sestavený Nitro server. Migrace se provedou při startu API, pak vzniknou role a první administrátor. Nginx čeká na zdravý Nuxt a Nuxt na API. Kontejnerové logy jsou omezené na 3 × 10 MB na službu. Healthchecky ověřují běh procesu po startu, ne průběžnou dostupnost databáze; stav unhealthy sám o sobě službu nerestartuje.

## 4. Automatická obnova certifikátu

Nejdřív ověř obnovu:

```bash
sudo docker compose --profile tools run --rm certbot renew --dry-run
```

Přes `sudo crontab -e` přidej (uprav cestu, pokud projekt leží jinde):

```cron
17 3,15 * * * /bin/sh /opt/olomove/deploy/renew-certificates.sh
```

Skript obnoví certifikáty a po úspěšné kontrole konfigurace načte Nginx znovu. Sleduj chyby tohoto jobu a expiraci certifikátu. Certifikáty a ACME soubory mají vlastní volumes `letsencrypt` a `acme_webroot`; Certbot má profil tools, proto při běžném `up -d` neběží jako trvalá služba. Docker socket se do žádného kontejneru nemontuje.

## 5. Data, pgAdmin a existující databáze

Compose automaticky vytvoří volumes `postgres_data`, `pgadmin_data`, `aspnet_keys`, `letsencrypt` a `acme_webroot`. Stop/restart/down a opětovné up je zachovají. **Nepoužívej `docker compose down -v`, maže volumes.** Zachovej také Compose projekt/složku, jinak se může připojit jiný volume. Data z lokálního počítače se na nový server sama nepřenesou.

API používá `olomove_app` s `APP_DB_PASSWORD`, bez práv superuživatele. Správce PostgreSQL je `olomove` s `POSTGRES_PASSWORD`. U nového volume se aplikační role vytvoří automaticky. U starší databáze nejdřív ověř připojený volume a heslo správce, potom se zastaveným API:

```bash
sudo docker compose up -d postgres
sudo sh deploy/backup.sh
sudo docker compose stop nuxt aspnetapi
sudo docker compose exec -T postgres sh /docker-entrypoint-initdb.d/10-app-user.sh
sudo docker compose up -d
```

Skript převede vlastnictví databáze/schématu/tabulek a sekvencí public na aplikační roli. Je určený pro tuto databázi Olomove, nikoli sdílenou databázi s cizími tabulkami. Inicializační proměnné PostgreSQL se u existujícího volume samy znovu neaplikují.

pgAdmin otevři přes stávající SSH přístup, bez změny konfigurace SSH:

```bash
ssh -N -L 8080:127.0.0.1:8080 uzivatel@IP_SERVERU
```

Na počítači otevři `http://127.0.0.1:8080` a přihlas se údaji PGADMIN_DEFAULT_*. Registrace databáze v pgAdminu: host `postgres`, port `5432`, databáze `olomove`, uživatel `olomove`, heslo POSTGRES_PASSWORD. Port 8080 nezpřístupňuj veřejně.

## 6. Záloha, obnova a aktualizace

```bash
sudo sh deploy/backup.sh
```

Dump je v `backups/` se soukromými oprávněními. Kopíruj zálohy šifrovaně mimo server, nastav retenci a sleduj jejich úspěšnost i volné místo. Volume není záloha. Samostatně bezpečně zálohuj `.env`, certifikáty a `aspnet_keys`; přihlašovací klíče jsou v tomto volume bez aplikačního šifrování na disku.

Nácvik obnovy do samostatné databáze:

```bash
sudo docker compose exec -T postgres createdb -U olomove -O olomove_app olomove_restore_test
sudo sh -c 'docker compose exec -T postgres pg_restore -U olomove -d olomove_restore_test --no-owner --role=olomove_app --exit-on-error < backups/NAZEV.dump'
sudo docker compose exec -T postgres psql -U olomove -d olomove_restore_test -c '\dt'
```

Produkční obnova přepisuje data. Nejprve zálohuj aktuální stav a zastav zápisy, potom:

```bash
sudo docker compose stop nuxt aspnetapi nginx
sudo sh -c 'docker compose exec -T postgres pg_restore -U olomove -d olomove --clean --if-exists --no-owner --role=olomove_app --exit-on-error < backups/NAZEV.dump'
sudo docker compose up -d
```

Na novém serveru spusť nejdřív jen postgres, obnov dump a potom celý stack. Neprováděj souběžné zápisy přes pgAdmin.

Aktualizace:

```bash
sudo sh deploy/backup.sh
git pull --ff-only
sudo docker compose build --pull
sudo docker compose pull postgres pgadmin nginx certbot
sudo docker compose up -d --wait --wait-timeout 180
sudo docker compose logs --tail=100 nginx aspnetapi nuxt
```

Udržuj OS, Docker i závislosti a image aktualizované; PostgreSQL major verzi neměň bez plánované migrace. Pohyblivé tagy Nginxu/Certbotu lze po prověření připnout digestem pro reprodukovatelné nasazení. Přihlášení přes Google a Facebook, callback adresy a potřebné proměnné prostředí popisuje [social-login.md](social-login.md).

Oficiální zdroje: [Docker Ubuntu](https://docs.docker.com/engine/install/ubuntu/), [Nginx image](https://hub.docker.com/_/nginx), [Certbot Docker](https://eff-certbot.readthedocs.io/en/stable/install.html#running-with-docker), [Certbot webroot/renew](https://eff-certbot.readthedocs.io/en/stable/using.html).
