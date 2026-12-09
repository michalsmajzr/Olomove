<script setup lang="ts">
type CurrentUser = { roles: string[] }
const currentUser = useState<CurrentUser | null>('auth-user', () => null)
const isAdmin = computed(() => currentUser.value?.roles.includes('Admin') ?? false)
const toast = useToast()

type ContactPage = {
  id: number
  name: string
  email: string
  phone: string
  city: string
  address: string
  postCode: string
  mapUrl: string
  updatedAt: string
}

const { data: contactData, refresh } = await useAsyncData<ContactPage>('contact-page', () =>
  $fetch<ContactPage>('/api/contact'),
  { server: false }
)

const form = reactive({
  name: '',
  email: '',
  phone: '',
  city: '',
  address: '',
  postCode: '',
  mapUrl: ''
})

watch(contactData, (newData) => {
  if (newData) {
    form.name = newData.name ?? ''
    form.email = newData.email ?? ''
    form.phone = newData.phone ?? ''
    form.city = newData.city ?? ''
    form.address = newData.address ?? ''
    form.postCode = newData.postCode ?? ''
    form.mapUrl = newData.mapUrl ?? ''
  }
}, { immediate: true })

const isSaving = ref(false)

async function saveContent() {
  isSaving.value = true
  try {
    await $fetch('/api/admin/contact', {
      method: 'PUT',
      body: form
    })
    await refresh()
    toast.add({
        title: 'Úspěch',
        description: 'Obsah byl úspěšně aktualizován.',
    color: 'success'
 })
  } catch (error) {
    const response = error as { data?: { errors?: Record<string, string[]>, detail?: string, message?: string } } | null
    const errors = response?.data?.errors
    const validationMessage = errors
        ? Object.values(errors).flat().join(' ')
        : null

    toast.add({
        title: 'Chyba',
        description: validationMessage
            ?? response?.data?.detail
            ?? response?.data?.message
            ?? 'Obsah se nepodařilo aktualizovat.',
    color: 'error'
  })
  } finally {
    isSaving.value = false
  }
}
</script>

<template>
  <div class="contact-section">
    <h1>Kontakty</h1>
    <div class="contact-grid">
      <div class="contact-details">
        <section class="contact-card">
          <UIcon name="i-lucide-contact" class="contact-icon" />
          <div v-if="isAdmin" class="space-y-3">
            <label class="block">Jméno a příjmení<UInput v-model="form.name" class="mt-1 w-full" /></label>
            <label class="block">E-mail<UInput v-model="form.email" class="mt-1 w-full" /></label>
            <label class="block">Telefon<UInput v-model="form.phone" class="mt-1 w-full" /></label>
          </div>
          <template v-else>
            <h2>{{ contactData?.name }}</h2>
            <a :href="`mailto:${contactData?.email}`">{{ contactData?.email }}</a>
            <a :href="`tel:${contactData?.phone}`">{{ contactData?.phone }}</a>
          </template>
        </section>
        <section class="contact-card">
          <UIcon name="i-lucide-contact" class="contact-icon" />
          <h2>Adresa</h2>
          <div v-if="isAdmin" class="space-y-3">
            <label class="block">Město<UInput v-model="form.city" class="mt-1 w-full" /></label>
            <label class="block">Ulice a č.p.<UInput v-model="form.address" class="mt-1 w-full" /></label>
            <label class="block">PSČ<UInput v-model="form.postCode" class="mt-1 w-full" /></label>
          </div>
          <div v-else>
            <p>Město: {{ contactData?.city }}</p>
            <p>Adresa: {{ contactData?.address }}</p>
            <p>Poštovní směrovací číslo: {{ contactData?.postCode }}</p>
          </div>
        </section>
        <UButton v-if="isAdmin" label="Uložit změny kontaktů" icon="i-lucide-check" :loading="isSaving" class="justify-center" @click="saveContent" />
      </div>
      <div class="contact-map">
        <label v-if="isAdmin" class="block p-4">URL mapy<UInput v-model="form.mapUrl" class="mt-1 w-full" /></label>
        <iframe v-if="(isAdmin ? form.mapUrl : contactData?.mapUrl)" title="Mapa tanečního studia" :src="isAdmin ? form.mapUrl : contactData?.mapUrl" allowfullscreen loading="lazy" />
      </div>
    </div>
  </div>
</template>

<style scoped>
.contact-section { max-width: 74rem; margin: 0 auto; padding: 6rem 1.5rem 4rem; }
.contact-section h1 { margin-bottom: 3.25rem; font-size: 2.25rem; line-height: 1.2; font-weight: 700; color: #f97316; }
.contact-grid { display: grid; grid-template-columns: .82fr 1fr; gap: 2.5rem; align-items: stretch; }
.contact-details { display: flex; flex-direction: column; gap: 2.25rem; }
.contact-card { padding: 1.75rem; border: 1px solid #e2e8f0; border-radius: .5rem; color: #475569; font-size: .875rem; line-height: 1.4; }
.contact-icon { display: block; width: 1.5rem; height: 1.5rem; margin-bottom: .75rem; color: #f97316; }
.contact-card h2 { margin-bottom: .5rem; font-size: 1.125rem; font-weight: 700; color: #1e293b; }
.contact-card a { display: block; overflow-wrap: anywhere; }
.contact-card a:hover { color: #ea580c; }
.contact-map { display: flex; flex-direction: column; overflow: hidden; min-height: 26.5rem; border: 1px solid #e2e8f0; border-radius: .5rem; background: #f8fafc; }
.contact-map iframe { width: 100%; min-height: 26.5rem; flex: 1; border: 0; }
@media (max-width: 639px) { .contact-section h1 { font-size: 1.875rem; } }
@media (max-width: 767px) { .contact-section { padding-top: 3rem; } .contact-grid { grid-template-columns: 1fr; gap: 2rem; } .contact-details { gap: 1.5rem; } }
</style>
