# Přihlášení a registrace přes Google

Integrace používá Google Identity Services. Tlačítko je na `/login` i `/signup`.
Při prvním přihlášení vznikne účet bez hesla s rolí `User`, jménem a e-mailem z Googlu.
Další přihlášení používají stabilní Google identifikátor `sub` a zachovají profil, kredit i role.
Existující účet se stejnou adresou se propojí pouze tehdy, když Google spravuje daný e-mail
(Gmail nebo ověřený Google Workspace). U ostatních existujících adres je potřeba použít heslo.

## Nastavení

1. V [Google Cloud Console](https://console.cloud.google.com/auth/clients) nastavte
   OAuth consent screen a vytvořte OAuth Client ID typu **Web application**.
2. Do **Authorized JavaScript origins** přidejte `http://localhost:3000` a skutečný
   produkční origin včetně HTTPS. Pokud používáte `http://127.0.0.1:3000`, přidejte i jej.
   Integrace používá popup a JavaScript callback, takže nevyžaduje redirect URI.
3. V backendu nastavte `Authentication:Google:ClientId` v `Olomove/appsettings.Development.json`
   nebo proměnnou prostředí `Authentication__Google__ClientId` na získané Client ID.
   Client ID není tajný údaj. Client Secret se v této integraci nepoužívá.
4. Restartujte backend. Ve vývoji se migrace `RestoreGoogleExternalLogins` aplikuje při startu.
   Pro prostředí bez automatických migrací spusťte z kořene projektu:

   ```powershell
   dotnet ef database update --project Olomove
   ```

Při odděleném hostování frontendu nastavte `NUXT_PUBLIC_API_BASE`, povolte jeho přesný origin
v backendovém `Cors:AllowedOrigins` a používejte HTTPS. Google knihovna se načítá pouze na
přihlášení a registraci. Bez Client ID stránka nabídne standardní přihlášení heslem a informaci
o nedostupnosti Googlu.

## Ověření po nastavení

- Nový Google účet: vznikne jeden uživatel s rolí `User` a otevře se `/profile`.
- Opakované přihlášení stejným účtem: zůstane stejné ID uživatele a kredit.
- Existující Gmail/Workspace účet: zachová se jeho profil a přesměrování podle role.
- Odhlášení: ukončí se lokální relace, Google účet zůstane přihlášený u Googlu.
- Neplatný, expirovaný token nebo token jiného Client ID musí být odmítnut.
- Požadavek bez platného antiforgery tokenu musí být odmítnut.

Server ověřuje podpis proti cachovaným klíčům z Google OpenID Connect discovery,
vydavatele, publikum, expiraci a ověřený e-mail. Google propojení se ukládá přes ASP.NET Identity
do `AspNetUserLogins`. Vytvoření účtu, role a propojení probíhá v jedné databázové transakci.
Přihlášení respektuje uzamčení účtu a požadavky Identity na další ověření.

Dokumentace: [Google Identity Services](https://developers.google.com/identity/gsi/web/guides/overview)
a [ověření ID tokenu](https://developers.google.com/identity/gsi/web/guides/verify-google-id-token).
