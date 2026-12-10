# Přihlášení přes Facebook

Implementace odpovídá struktuře Google přihlášení: `FacebookAuthController`,
`FacebookTokenValidator`, `FacebookLoginRequest`, `facebookIdentity.ts`
a `FacebookSignInButton.vue`. Google a Facebook sdílí utilitu `authConfiguration.ts`,
která načítá konfigurace postupně, aby si nepřepsaly anonymní CSRF cookie.
Konfigurace je v `GET /api/auth/facebook/configuration`,
přihlášení v `POST /api/auth/facebook`. Frontend používá JavaScript SDK a popup;
nejde o ASP.NET redirect flow s `/signin-facebook`.

## Meta

1. Na https://developers.facebook.com/apps/ vytvoř aplikaci pro přihlášení uživatelů
   a přidej Facebook Login pro web.
2. Nastav App Domains na `olomove.michalsmajzr.cz` a Website / Site URL na
   `https://olomove.michalsmajzr.cz/`.
3. V nastavení Facebook Login povol Web OAuth Login, Client OAuth Login
   a Login with JavaScript SDK. Do Allowed Domains for JavaScript SDK vlož
   `https://olomove.michalsmajzr.cz/` (pokud formulář vyžaduje samotnou doménu,
   použij `olomove.michalsmajzr.cz`). Povol HTTPS.
4. Pro SDK přihlášení se token vrací JavaScript callbacku. Pokud Meta vyžaduje
   Valid OAuth Redirect URI, použij `https://olomove.michalsmajzr.cz/login`.
   Tuto adresu nepoužívej jako API endpoint pro token.
5. Aplikace požaduje pouze `public_profile` a `email`. Vyplň skutečné odkazy
   na zásady ochrany soukromí a pokyny pro smazání dat, které Meta požaduje.
6. V App Settings / Basic zkopíruj App ID a App Secret. V režimu Development
   testuj účtem s rolí v Meta aplikaci. Pro veřejné použití dokonči požadavky,
   které dashboard pro tvoji aplikaci uvádí, a publikuj ji.

## Konfigurace serveru

Do kořenového `.env` doplň skutečné hodnoty z Meta, nikoliv vlastní náhodné heslo:

```dotenv
FACEBOOK_APP_ID=
FACEBOOK_APP_SECRET=
FACEBOOK_GRAPH_API_VERSION=v27.0
```

Compose je předává API jako `Authentication__Facebook__AppId`,
`Authentication__Facebook__AppSecret` a `Authentication__Facebook__GraphApiVersion`.
App Secret se neposílá do prohlížeče. Verzi Graph API nastav podle verze podporované
tvou Meta aplikací; stejnou verzi používá SDK i backend.

Nahraj nové zdrojové soubory backendu a frontendu a aktualizovaný Compose.
Zachovej serverovou konfiguraci Apache a Nginxu upravenou pro HTTPS za Apachem.
Nepřepisuj ji starou lokální konfigurací vracející 503.

```bash
sudo docker compose up -d --build aspnetapi nuxt
curl -sS -o /dev/null -w '%{http_code}\n' https://olomove.michalsmajzr.cz/api/auth/facebook/configuration
```

Endpoint má vracet 200, v JSON má být vyplněné `appId` a `csrfToken`.
App Secret se v odpovědi nesmí objevit. Tlačítko se objeví po nastavení obou hodnot.
Přihlášení vyžaduje funkční HTTPS a správné předávání `X-Forwarded-Proto`
z HTTPS VirtualHostu Apache přes Nginx do API.

Nový uživatel musí Facebooku povolit sdílení e-mailu. Již propojený účet se ověřuje
podle Facebook ID. Existující účty se automaticky nepropojují podle stejného e-mailu;
uživatel nejdřív použije původní přihlášení a potom potvrdí propojení na stránce
`/link-account`. Nová migrace databáze není potřeba, vazby
poskytovatelů používají existující Identity tabulku.

## Propojení existujícího účtu

- Při shodě e-mailu se uživatel přesměruje na `/login?link=facebook`.
  Přihlásí se původním heslem nebo Googlem a pak potvrdí Facebook.
- Stejný postup funguje pro ruční připojení Google účtu. V profilech uživatele,
  učitele, lektora a administrátora je odkaz **Způsoby přihlášení**.
- Stránka ukazuje, ke kterému účtu Olomove se poskytovatel připojuje.
  Po potvrzení jsou obě metody přihlášení navázané na stejné uživatelské ID;
  kurzy a kredity se nekopírují ani nepřesouvají.
- API `POST /api/auth/facebook/link` a `POST /api/auth/google/link` vyžadují
  přihlášenou session, CSRF token a ověřený token daného poskytovatele.
  Externí účet, který už patří jinému účtu Olomove, se nepřevede.
- `GET /api/auth/connections` vrací přihlášenému uživateli stav propojení.

Při nasazení propojení nahraj tyto soubory (cesty od kořene projektu):

```text
Olomove/Program.cs
Olomove/Controllers/AuthController.cs
Olomove/Controllers/GoogleAuthController.cs
Olomove/Controllers/FacebookAuthController.cs
Olomove/Services/ExternalAccountLinker.cs
NuxtUI/app/components/AccountConnectionsLink.vue
NuxtUI/app/components/GoogleSignInButton.vue
NuxtUI/app/components/FacebookSignInButton.vue
NuxtUI/app/pages/link-account.vue
NuxtUI/app/pages/login.vue
NuxtUI/app/pages/profile.vue
NuxtUI/app/pages/admin/profile.vue
NuxtUI/app/pages/lecturer/profile.vue
NuxtUI/app/utils/authRedirect.ts
```

Tento seznam předpokládá, že samotné Facebook přihlášení z předchozího kroku
už je nasazené. `.env`, konfigurace Apache ani Nginxu se kvůli propojení nemění.
Potom spusť `sudo docker compose up -d --build aspnetapi nuxt`.

## Kontroly

```bash
dotnet run --project tests/FacebookTokenValidator.Checks
node tests/auth-configuration.mjs
node tests/auth-redirect.mjs
```

Kontroly používají falešné Graph API odpovědi, bez tokenů nebo přístupu k Meta.
Skutečné přihlášení je potřeba dokončit s nakonfigurovanou Meta aplikací.

Oficiální dokumentace:
- https://developers.facebook.com/documentation/facebook-login/web
- https://developers.facebook.com/docs/graph-api/reference/debug_token/
- https://developers.facebook.com/docs/graph-api/guides/secure-requests
