# Google a Facebook přes ASP.NET Core Identity

Přihlášení používá balíčky `Microsoft.AspNetCore.Authentication.Google`
a `Microsoft.AspNetCore.Authentication.Facebook`. Frontend již nenačítá Google GIS
ani Facebook JavaScript SDK. Tlačítko odešle formulář s CSRF tokenem na backend,
který přesměruje prohlížeč k poskytovateli. Balíčky zpracují návrat, výměnu
autorizačního kódu a načtení identity. Google používá PKCE. Tokeny poskytovatelů
se neukládají do přihlašovací cookie.

## Proměnné prostředí

Kořenový `.env`:

```dotenv
GOOGLE_CLIENT_ID=
GOOGLE_CLIENT_SECRET=
FACEBOOK_APP_ID=
FACEBOOK_APP_SECRET=
FACEBOOK_GRAPH_API_VERSION=v27.0
```

Hodnoty musí pocházet ze stejné Google/Meta aplikace, která byla použita dosud,
aby zůstaly zachované identifikátory již propojených uživatelů. Compose předává
údaje do `Authentication__Google__*` a `Authentication__Facebook__*`.
Poskytovatel se zapne pouze s vyplněným ID i tajným klíčem. Tajné klíče neopisuj
do zdrojového kódu ani neposílej do prohlížeče.

## Adresy v konzolích poskytovatelů

| Konzole | Pole | Hodnota |
| --- | --- | --- |
| Google OAuth klient, typ Web application | Authorized redirect URIs | `https://olomove.michalsmajzr.cz/api/auth/google/callback` |
| Meta, Facebook Login settings | Valid OAuth Redirect URIs | `https://olomove.michalsmajzr.cz/api/auth/facebook/callback` |
| Meta, Basic | App Domains | `olomove.michalsmajzr.cz` |
| Meta, Website | Site URL | `https://olomove.michalsmajzr.cz/` |

Google Client Secret najdeš v detailu stejného OAuth klienta jako Client ID.
U Meta ponech zapnutý Client OAuth Login a Web OAuth Login a přidané oprávnění
`email`. JavaScript SDK se již nepoužívá. Redirect URI `/login` není callback
nového přihlášení. URL zásad, podmínek a pokynů pro odstranění dat musí vést
na odpovídající veřejné stránky, nikoliv na přihlašovací formulář.

## Zachování účtů a jejich propojení

Názvy poskytovatelů `Google` a `Facebook` a jejich klíče v `AspNetUserLogins`
zůstávají stejné. Migrace databáze není potřeba. Účet, role, kurzy a kredity
zůstávají navázané na původní ID v `AspNetUsers`.

Při shodě e-mailu se uživatel přihlásí původním způsobem a potom potvrdí
propojení. V profilech je odkaz **Způsoby přihlášení** na `/link-account`.
Propojení vyžaduje aktuální přihlášení, CSRF token a potvrzení poskytovatele.
Identity váže návrat ke stejnému uživateli, který propojení zahájil.
Externí účet patřící jinému uživateli se nepřevádí.

## Nasazení po přechodu ze staré implementace

Nahraj nové a změněné soubory:

```text
Olomove/Olomove.csproj
Olomove/Program.cs
Olomove/Controllers/ExternalAuthController.cs
Olomove/Services/ExternalAuthenticationExtensions.cs
Olomove/Services/ExternalLoginFlow.cs
Olomove/Services/ExternalAccountLinker.cs
NuxtUI/nuxt.config.ts
NuxtUI/app/components/ExternalSignInButton.vue
NuxtUI/app/components/AccountConnectionsLink.vue
NuxtUI/app/components/GoogleSignInButton.vue
NuxtUI/app/components/FacebookSignInButton.vue
NuxtUI/app/utils/externalAuthError.ts
NuxtUI/app/pages/login.vue
NuxtUI/app/pages/link-account.vue
NuxtUI/app/middleware/admin.ts
NuxtUI/app/middleware/auth.ts
NuxtUI/app/middleware/instructor.ts
NuxtUI/app/middleware/teacher.ts
NuxtUI/app/middleware/user.ts
docker-compose.yml
```

Ze serveru odstraň tyto staré soubory; pouhé nahrání nových je nesmaže:

```text
Olomove/Controllers/GoogleAuthController.cs
Olomove/Controllers/FacebookAuthController.cs
Olomove/Services/GoogleTokenValidator.cs
Olomove/Services/FacebookTokenValidator.cs
Olomove/Contracts/Auth/GoogleLoginRequest.cs
Olomove/Contracts/Auth/FacebookLoginRequest.cs
NuxtUI/app/utils/googleIdentity.ts
NuxtUI/app/utils/facebookIdentity.ts
```

Pokud nasazuješ přes Git, uplatní se smazání přes `git pull` automaticky.
Ponech funkční serverové konfigurace Apache a Nginxu. V serverovém Compose
zachovej mapování `127.0.0.1:8081:80` a přidej předání
`Authentication__Google__ClientSecret: ${GOOGLE_CLIENT_SECRET:-}`, pokud ho
tam ještě nemáš. Nové OAuth callbacky jsou pod `/api/`, takže se směrují
stejně jako ostatní API požadavky. Veřejný Host a HTTPS musí být předávány správně.

```bash
sudo docker compose up -d --build aspnetapi nuxt
curl -sS https://olomove.michalsmajzr.cz/api/auth/external/configuration
```

Odpověď má mít `google: true`, `facebook: true` a CSRF token. ID ani tajné klíče
se do prohlížeče neposílají. Přihlášení ověř přes veřejnou HTTPS adresu;
po zadání přihlašovacích údajů se má uživatel vrátit do svého profilu.

Pokud návrat z OAuth skončí na holém `/login` bez `authError`, ověř nasazení
všech přístupových middleware v `NuxtUI/app/middleware`. Pro serverové kontroly
`/api/auth/me` používají `useRequestFetch()`, který předává cookie z původního
požadavku. Obyčejný `$fetch` při SSR cookie nepředává a přesměruje tak i platně
přihlášeného uživatele zpět na login. Oprava vyžaduje znovu sestavit kontejner Nuxtu.

Při změně ručně upravovaných rate limitů Nginxu lze přidat `external` do seznamu
auth cest. Původní `/api/` proxy stačí pro správné směrování.

Oficiální dokumentace:
- https://learn.microsoft.com/aspnet/core/security/authentication/social/google-logins
- https://learn.microsoft.com/aspnet/core/security/authentication/social/facebook-logins
