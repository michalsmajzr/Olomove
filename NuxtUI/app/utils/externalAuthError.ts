export function externalAuthError(code: unknown): string | undefined {
  if (typeof code !== 'string') return undefined
  const messages: Record<string, string> = {
    account_exists: 'Účet s tímto e-mailem již existuje. Přihlaste se původním způsobem a potom potvrďte propojení.',
    external_failed: 'Poskytovatel přihlášení se nepodařil ověřit. Zkuste přihlášení znovu.',
    correlation_failed: 'Ověřovací cookie přihlášení chybí nebo vypršela. Spusťte nové přihlášení ze stránky Olomove.',
    provider_credentials_invalid: 'Poskytovatel odmítl přihlašovací údaje aplikace. Správce musí ověřit Client ID a tajný klíč.',
    authorization_code_invalid: 'Návratový kód přihlášení vypršel nebo už byl použitý. Spusťte přihlášení znovu.',
    external_session_missing: 'Po návratu chybí dočasná přihlašovací cookie. Zkontrolujte povolení cookies a spusťte přihlášení znovu.',
    external_identity_missing: 'Nepodařilo se načíst ověřený účet poskytovatele nebo se během propojení změnil přihlášený uživatel.',
    sign_in_locked: 'Účet je dočasně zablokovaný kvůli neúspěšným pokusům. Zkuste přihlášení později.',
    two_factor_required: 'Účet vyžaduje dvoufázové ověření. Použijte původní způsob přihlášení a dokončete ověření.',
    cancelled: 'Přihlášení u poskytovatele bylo zrušené.',
    not_configured: 'Tento způsob přihlášení zatím není nastavený.',
    session_expired: 'Přihlášení vypršelo. Přihlaste se znovu a opakujte propojení.',
    email_required: 'Poskytovatel neposkytl e-mail. Povolte jeho sdílení, nebo použijte jiný způsob přihlášení.',
    account_creation_failed: 'Účet se nepodařilo vytvořit. Zkuste to znovu nebo použijte původní přihlášení.',
    sign_in_not_allowed: 'Přihlášení nyní není povolené. Zkontrolujte stav účtu a případné další ověření.',
    sign_in_required: 'Nejdřív se přihlaste ke svému účtu.',
    provider_in_use: 'Tento externí účet je už propojený s jiným účtem Olomove.',
    provider_already_linked: 'S tímto účtem Olomove už je propojený jiný účet stejného poskytovatele.',
    link_failed: 'Účet se nepodařilo propojit. Obnovte stránku a zkuste to znovu.'
  }
  return Object.hasOwn(messages, code) ? messages[code] : undefined
}
