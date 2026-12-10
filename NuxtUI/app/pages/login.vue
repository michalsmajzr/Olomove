<script setup lang="ts">
import { authRedirect } from '~/utils/authRedirect'
import { externalAuthError } from '~/utils/externalAuthError'

const config = useRuntimeConfig()
const route = useRoute()
const providerError = computed(() => externalAuthError(route.query.authError))
const linkProvider = computed(() => ['google', 'facebook', 'accounts'].includes(String(route.query.link)) ? String(route.query.link) : '')
const toast = useToast()
const loading = ref(false)
const showPassword = ref(false)
const form = reactive({ email: '', password: '', rememberMe: false })

type LoginResponse = { roles: string[] }

async function login() {
  loading.value = true
  try {
    const user = await $fetch<LoginResponse>(`${config.public.apiBase}/api/auth/login`, {
      method: 'POST', credentials: 'include', body: form
    })

    await navigateTo(authRedirect(user.roles, linkProvider.value))
  } catch (error: unknown) {
    const response = error as { data?: { message?: string } }

    toast.add({
      title: 'Přihlášení se nepodařilo',
      description: response.data?.message ?? 'E-mail nebo heslo není správné.',
      color: 'error'
    })
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <AuthLayout>
    <div class="space-y-7 px-2 py-4 sm:px-4">
      <header class="text-center">
        <UIcon name="i-lucide-circle-user-round" class="size-10" />
        <h1 class="mt-3 text-2xl font-bold">Přihlášení</h1>
        <p class="mt-2 text-lg text-slate-500">Zadejte své přihlašovací údaje pro přístup ke svému účtu.</p>
      </header>
      <UAlert
        v-if="providerError"
        title="Přihlášení vyžaduje další krok"
        :description="providerError"
        color="warning"
        variant="subtle"
      />
      <UAlert
        v-if="linkProvider"
        title="Propojení způsobů přihlášení"
        description="Nejdřív se přihlaste původním způsobem ke svému účtu Olomove. Potom potvrďte propojení dalšího účtu. Vaše kurzy a kredity zůstanou zachované."
        color="info"
        variant="subtle"
      />
      <UForm :state="form" class="space-y-5" @submit="login">
        <UFormField label="Email" name="email" required>
          <UInput v-model="form.email" type="email" autocomplete="email" placeholder="Zadejte svůj e-mail" class="w-full" />
        </UFormField>
        <UFormField label="Heslo" name="password" required>
          <UInput
            v-model="form.password"
            :type="showPassword ? 'text' : 'password'"
            autocomplete="current-password"
            placeholder="Zadejte své heslo"
            class="w-full"
          >
            <template #trailing>
              <UButton
                :icon="showPassword ? 'i-lucide-eye-off' : 'i-lucide-eye'"
                :aria-label="showPassword ? 'Skrýt heslo' : 'Zobrazit heslo'"
                color="neutral"
                variant="link"
                size="sm"
                class="cursor-pointer"
                @click="showPassword = !showPassword"
              />
            </template>
          </UInput>
        </UFormField>
        <!--<div class="flex items-center justify-between">
          <UCheckbox v-model="form.rememberMe" label="Pamatovat si mě" class="cursor-pointer" />
          <NuxtLink to="/forgot-password" class="cursor-pointer text-primary underline">Zapomenuté heslo?</NuxtLink>
        </div>-->
        <UButton block type="submit" size="lg" :loading="loading" label="Přihlásit se" class="cursor-pointer" />
      </UForm>
      <GoogleSignInButton v-if="linkProvider !== 'google'" />
      <FacebookSignInButton v-if="linkProvider !== 'facebook'" />
      <p class="text-center text-slate-500">Nemáte účet? <NuxtLink to="/signup" class="cursor-pointer text-primary underline">Zaregistrujte se</NuxtLink></p>
      <PrivacyNotice />
    </div>
  </AuthLayout>
</template>
