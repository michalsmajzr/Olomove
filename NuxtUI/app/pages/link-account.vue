<script setup lang="ts">
import { authRedirect } from '~/utils/authRedirect'
import { externalAuthError } from '~/utils/externalAuthError'

type Connections = {
  email: string | null
  firstName: string
  lastName: string
  roles: string[]
  google: boolean
  facebook: boolean
  hasPassword: boolean
}

const route = useRoute()
const providerError = computed(() => externalAuthError(route.query.authError))
const config = useRuntimeConfig()
const provider = computed(() => route.query.provider === 'google' || route.query.provider === 'facebook' ? route.query.provider : '')
const connections = ref<Connections>()
const pending = ref(true)
const failed = ref(false)

async function load() {
  pending.value = true
  failed.value = false
  try {
    connections.value = await $fetch<Connections>(`${config.public.apiBase}/api/auth/connections`, { credentials: 'include' })
  } catch (error: unknown) {
    const response = error as { statusCode?: number }
    if (response.statusCode === 401) {
      await navigateTo(`/login?link=${provider.value || 'accounts'}`)
      return
    }
    failed.value = true
  } finally {
    pending.value = false
  }
}

onMounted(load)
</script>

<template>
  <AuthLayout>
    <div class="space-y-6 px-2 py-4 sm:px-4">
      <header class="text-center">
        <h1 class="text-2xl font-bold">
          Způsoby přihlášení
        </h1>
        <p class="mt-2 text-slate-500">
          Propojte Google a Facebook s jedním účtem Olomove.
        </p>
      </header>
      <p
        v-if="pending"
        class="text-center text-slate-500"
      >
        Načítání účtu…
      </p>
      <div
        v-else-if="failed"
        class="space-y-3 text-center"
      >
        <UAlert
          title="Účet se nepodařilo načíst."
          color="error"
        />
        <UButton
          label="Zkusit znovu"
          @click="load"
        />
      </div>
      <template v-else-if="connections">
        <UAlert
          v-if="providerError"
          :title="providerError"
          color="error"
        />
        <UAlert
          title="Propojujete tento účet Olomove"
          :description="`${connections.firstName} ${connections.lastName} · ${connections.email ?? ''}`"
          color="info"
          variant="subtle"
        />
        <p class="text-sm text-slate-500">
          Potvrďte účet, kterým se chcete příště také přihlašovat. Kurzy, kredity a údaje zůstanou u tohoto profilu.
        </p>
        <div
          v-if="provider !== 'facebook'"
          class="space-y-3 rounded-lg border border-default p-4"
        >
          <h2 class="font-semibold">
            Google
          </h2>
          <UBadge
            v-if="connections.google"
            label="Propojeno"
            color="success"
            variant="subtle"
          />
          <GoogleSignInButton
            v-else
            link
          />
        </div>
        <div
          v-if="provider !== 'google'"
          class="space-y-3 rounded-lg border border-default p-4"
        >
          <h2 class="font-semibold">
            Facebook
          </h2>
          <UBadge
            v-if="connections.facebook"
            label="Propojeno"
            color="success"
            variant="subtle"
          />
          <FacebookSignInButton
            v-else
            link
          />
        </div>
        <p
          v-if="connections.hasPassword"
          class="text-sm text-slate-500"
        >
          Přihlášení e-mailem a heslem zůstává dostupné.
        </p>
        <UButton
          :to="authRedirect(connections.roles)"
          label="Zpět do mého účtu"
          color="neutral"
          variant="outline"
          block
        />
        <UButton
          :to="`/login?link=${provider || 'accounts'}`"
          label="Přihlásit se k jinému účtu Olomove"
          color="neutral"
          variant="link"
          block
        />
      </template>
    </div>
  </AuthLayout>
</template>
