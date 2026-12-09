<script setup lang="ts">
const open = ref(false)
</script>

<template>
  <div>
    <p class="text-center text-sm text-slate-500">
      <button
        type="button"
        class="cursor-pointer rounded-sm text-primary underline underline-offset-2 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
        aria-haspopup="dialog"
        @click="open = true"
      >
        Zpracování osobních údajů
      </button>
    </p>

    <UModal
      v-model:open="open"
      title="Zpracování osobních údajů"
      description="Informace o registraci, přihlašování a používání účtu Olomove."
      :ui="{ content: 'max-w-2xl', footer: 'justify-end' }"
    >
      <template #body>
        <div class="space-y-6 text-sm leading-relaxed text-muted">
          <section class="space-y-2">
            <h2 class="font-semibold text-highlighted">
              Kdo vaše údaje zpracovává
            </h2>
            <p>
              Správcem osobních údajů je provozovatel služby Olomove. S dotazy ke zpracování
              údajů nebo s žádostí o uplatnění vašich práv se na něj můžete obrátit prostřednictvím
              kontaktů uvedených na stránce
              <NuxtLink
                to="/contacts"
                class="text-primary underline"
                @click="open = false"
              >Kontakty</NuxtLink>.
            </p>
          </section>

          <section class="space-y-2">
            <h2 class="font-semibold text-highlighted">
              Jaké údaje při registraci získáváme
            </h2>
            <p>
              Při registraci zpracováváme vaše jméno, příjmení a e-mailovou adresu.
              U účtu s heslem ukládáme jeho zabezpečený otisk, nikoli heslo v čitelné podobě.
              Evidujeme také datum vytvoření účtu, uživatelskou roli a údaje potřebné
              k ověření přihlášení a zabezpečení účtu.
            </p>
            <p>
              Bez údajů potřebných k registraci a ověření přihlášení vám nemůžeme
              vytvořit účet ani umožnit přístup k jeho funkcím.
            </p>
          </section>

          <section class="space-y-2">
            <h2 class="font-semibold text-highlighted">
              Přihlášení přes Google
            </h2>
            <p>
              Pokud zvolíte Google, získáme z vašeho Google účtu e-mailovou adresu,
              jméno, příjmení a identifikátor účtu pro ověření vaší totožnosti.
              Při prvním přihlášení vám vytvoříme účet, případně přihlášení propojíme
              s existujícím účtem po ověření. Vaše heslo ke Googlu nezískáváme.
            </p>
            <p>
              Použití služby Google podléhá také jejím
              <a
                href="https://policies.google.com/privacy?hl=cs"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary underline"
              >zásadám ochrany soukromí</a>, kde najdete informace o zpracování
              údajů společností Google, včetně případného předávání mimo EU/EHP.
              Místo Googlu můžete použít registraci a přihlášení e-mailem a heslem.
            </p>
          </section>

          <section class="space-y-2">
            <h2 class="font-semibold text-highlighted">
              Proč údaje potřebujeme
            </h2>
            <p>
              Údaje používáme pro vytvoření a vedení účtu, přihlášení a poskytování
              funkcí, které v Olomove využíváte. Právním základem je plnění smlouvy
              o poskytování služby podle čl. 6 odst. 1 písm. b) GDPR.
              Pro ochranu účtů a prevenci zneužití se opíráme o oprávněný zájem
              na bezpečném provozu služby podle čl. 6 odst. 1 písm. f) GDPR.
            </p>
            <p>
              K přihlášení a ochraně požadavků používáme nezbytné technické cookies.
              Otevřením tohoto přehledu ani registrací neudělujete souhlas
              s marketingovým využitím údajů.
            </p>
          </section>

          <section class="space-y-2">
            <h2 class="font-semibold text-highlighted">
              Kdo může mít k údajům přístup
            </h2>
            <p>
              K údajům přistupují oprávněné osoby zajišťující provoz služby v rozsahu
              potřebném pro jejich práci. Příjemci mohou být také smluvní poskytovatelé
              technického provozu, například hostingu a databáze, a orgány veřejné
              moci, pokud to vyžaduje zákon. Při přihlášení přes Google se ověřování
              účastní také společnost Google.
            </p>
          </section>

          <section class="space-y-2">
            <h2 class="font-semibold text-highlighted">
              Jak dlouho údaje potřebujeme
            </h2>
            <p>
              Údaje účtu jsou potřebné po dobu jeho vedení. Při žádosti o zrušení účtu
              posoudíme výmaz souvisejících údajů. Některé údaje může být nezbytné
              uchovat i poté, pokud to vyžaduje zákon nebo ochrana právních nároků,
              vždy pouze po dobu nezbytnou pro daný účel.
            </p>
          </section>

          <section class="space-y-2">
            <h2 class="font-semibold text-highlighted">
              Jaká máte práva
            </h2>
            <p>
              Za podmínek GDPR můžete požádat o přístup ke svým údajům, jejich opravu,
              výmaz, omezení zpracování nebo přenositelnost. Proti zpracování
              založenému na oprávněném zájmu můžete vznést námitku.
              Žádost nám pošlete prostřednictvím kontaktů uvedených výše.
            </p>
            <p>
              Pokud se domníváte, že s vašimi údaji nakládáme v rozporu s právními
              předpisy, můžete podat stížnost u
              <a
                href="https://uoou.gov.cz"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary underline"
              >Úřadu pro ochranu osobních údajů</a>.
            </p>
          </section>
        </div>
      </template>
      <template #footer>
        <UButton
          label="Zavřít"
          color="neutral"
          variant="outline"
          class="cursor-pointer"
          @click="open = false"
        />
      </template>
    </UModal>
  </div>
</template>
