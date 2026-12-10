
<script setup lang="ts">
definePageMeta({
  middleware: 'instructor'
})

type LecturerProfile = {
  id: string
  firstName: string
  lastName: string
  fullName: string
  email: string | null
  phoneNumber: string | null
  aboutMe: string | null
  lessons: string | null
  publicEmail: string | null
  photo: string | null
  createdAt: string
}

const toast = useToast()

const {
  data: profile,
  pending,
  error,
  refresh
} = useFetch<LecturerProfile>('/api/lecturer/profile', {
  credentials: 'include',
  server: false
})

const form = reactive({
  firstName: '',
  lastName: '',
  phoneNumber: '',
  aboutMe: '',
  lessons: '',
  publicEmail: '',
  photo: ''
})

const isProcessingPhoto = ref(false)
const photoError = ref('')
const isEditing = ref(false)
const isSaving = ref(false)
const saveError = ref('')

watch(
  profile,
  (value) => {
    if (!value || isEditing.value) return

    form.firstName = value.firstName ?? ''
    form.lastName = value.lastName ?? ''
    form.phoneNumber = value.phoneNumber ?? ''
    form.aboutMe = value.aboutMe ?? ''
    form.lessons = value.lessons ?? ''
    form.publicEmail = value.publicEmail ?? ''
    form.photo = value.photo ?? ''
  },
  { immediate: true }
)

const initials = computed(() => {
  if (!profile.value) return ''

  return (
    (profile.value.firstName?.charAt(0) ?? '') +
    (profile.value.lastName?.charAt(0) ?? '')
  ).toUpperCase()
})

const displayName = computed(() => {
  if (!profile.value) return 'Lektor'

  return (
    `${profile.value.firstName} ${profile.value.lastName}`
  ).trim()
})

function formatDate(value: string | null | undefined): string {
  if (!value) return '—'

  const date = new Date(value)

  if (Number.isNaN(date.getTime())) return '—'

  return date.toLocaleDateString('cs-CZ', {
    day: 'numeric',
    month: 'long',
    year: 'numeric'
  })
}

function startEditing() {
  if (!profile.value) return

  form.firstName = profile.value.firstName ?? ''
  form.lastName = profile.value.lastName ?? ''
  form.phoneNumber = profile.value.phoneNumber ?? ''
  form.aboutMe = profile.value.aboutMe ?? ''
  form.lessons = profile.value.lessons ?? ''
  form.publicEmail = profile.value.publicEmail ?? ''
  form.photo = profile.value.photo ?? ''

  saveError.value = ''
  photoError.value = ''
  isEditing.value = true
}

function cancelEditing() {
  if (!profile.value) return

  form.firstName = profile.value.firstName ?? ''
  form.lastName = profile.value.lastName ?? ''
  form.phoneNumber = profile.value.phoneNumber ?? ''
  form.aboutMe = profile.value.aboutMe ?? ''
  form.lessons = profile.value.lessons ?? ''
  form.publicEmail = profile.value.publicEmail ?? ''
  form.photo = profile.value.photo ?? ''

  saveError.value = ''
  photoError.value = ''
  isEditing.value = false
}

async function uploadPhoto(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  if (!file) return
  photoError.value = ''
  if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > 10 * 1024 * 1024) {
    photoError.value = 'Vyberte JPG, PNG nebo WebP do 10 MB.'
    input.value = ''
    return
  }
  isProcessingPhoto.value = true
  const url = URL.createObjectURL(file)
  try {
    const image = new Image()
    image.src = url
    await image.decode()
    const canvas = document.createElement('canvas')
    canvas.width = 900
    canvas.height = 1350
    const context = canvas.getContext('2d')
    if (!context) throw new Error('Canvas unavailable')
    // Center crop to the same portrait ratio used by the public cards.
    const scale = Math.max(canvas.width / image.width, canvas.height / image.height)
    const width = canvas.width / scale
    const height = canvas.height / scale
    context.drawImage(image, (image.width - width) / 2, (image.height - height) / 2, width, height, 0, 0, 900, 1350)
    const photo = canvas.toDataURL('image/webp', 0.85)
    if (!photo.startsWith('data:image/webp;base64,') || photo.length > 2000000) throw new Error('Image too large')
    form.photo = photo
  } catch {
    photoError.value = 'Fotografii se nepodařilo zpracovat. Vyberte jiný obrázek.'
  } finally {
    URL.revokeObjectURL(url)
    isProcessingPhoto.value = false
    input.value = ''
  }
}

async function saveProfile() {
  if (!isEditing.value || isSaving.value || isProcessingPhoto.value) return

  saveError.value = ''

  const firstName = form.firstName.trim()
  const lastName = form.lastName.trim()
  const phoneNumber = form.phoneNumber.trim()

  if (!firstName) {
    saveError.value = 'Vyplňte jméno.'
    return
  }

  if (!lastName) {
    saveError.value = 'Vyplňte příjmení.'
    return
  }

  if (firstName.length > 100 || lastName.length > 100) {
    saveError.value = 'Jméno a příjmení mohou mít maximálně 100 znaků.'
    return
  }

  if (phoneNumber.length > 30) {
    saveError.value = 'Telefon může mít maximálně 30 znaků.'
    return
  }

  isSaving.value = true

  try {
    const updated = await $fetch<LecturerProfile>(
      '/api/lecturer/profile',
      {
        method: 'PUT',
        credentials: 'include',
        body: {
          firstName,
          lastName,
          phoneNumber: phoneNumber || null,
          aboutMe: form.aboutMe.trim() || null,
          lessons: form.lessons.trim() || null,
          publicEmail: form.publicEmail.trim() || null,
          photo: form.photo || null
        }
      }
    )

    // Backend vrací aktualizované údaje.
    // Aktualizujeme lokální profil bez dalšího GET.
    profile.value = updated

    form.firstName = updated.firstName
    form.lastName = updated.lastName
    form.phoneNumber = updated.phoneNumber ?? ''
    form.aboutMe = updated.aboutMe ?? ''
    form.lessons = updated.lessons ?? ''
    form.publicEmail = updated.publicEmail ?? ''
    form.photo = updated.photo ?? ''

    isEditing.value = false
    void refreshNuxtData('public-lecturers')

    toast.add({
      title: 'Profil aktualizován',
      description: 'Vaše změny byly úspěšně uloženy.',
      color: 'success',
      icon: 'i-lucide-circle-check'
    })
  } catch (err: any) {
    const responseData = err?.data
    const validationErrors = responseData?.errors
    const validationMessage = validationErrors && typeof validationErrors === 'object'
      ? Object.values(validationErrors).flat().join(' ')
      : ''

    saveError.value =
      (typeof responseData === 'string'
        ? responseData
        : validationMessage || responseData?.message ||
          responseData?.title) ||
      'Profil se nepodařilo uložit. Zkuste to znovu.'

    toast.add({
      title: 'Chyba při ukládání',
      description: saveError.value,
      color: 'error',
      icon: 'i-lucide-circle-alert'
    })
  } finally {
    isSaving.value = false
  }
}
</script>

<template>
  <div>
    <AppNavbar />

    <main class="min-h-screen bg-muted/30">
      <div class="mx-auto max-w-6xl px-6 py-10">

        <!-- Navigace zpět -->
        <UButton
          to="/lecturer"
          icon="i-lucide-arrow-left"
          color="neutral"
          variant="ghost"
          class="mb-6"
        >
          Zpět na přehled
        </UButton>

        <!-- Hlavička stránky -->
        <div class="mb-8">
          <h1 class="text-3xl font-semibold text-highlighted">
            Můj profil
          </h1>
          <AccountConnectionsLink />

          <p class="mt-2 text-muted">
            Osobní a kontaktní údaje vašeho účtu
          </p>
        </div>

        <!-- Načítání -->
        <div
          v-if="pending"
          class="py-20 text-center"
        >
          <UIcon
            name="i-lucide-loader-circle"
            class="size-9 animate-spin text-orange-500"
          />

          <p class="mt-3 text-muted">
            Načítání profilu…
          </p>
        </div>

        <!-- Chyba načítání -->
        <UAlert
          v-else-if="error"
          color="error"
          title="Profil se nepodařilo načíst"
          description="Zkontrolujte připojení nebo se zkuste znovu přihlásit."
          class="mb-6"
        >
          <template #actions>
            <UButton
              color="error"
              variant="outline"
              @click="refresh()"
            >
              Zkusit znovu
            </UButton>
          </template>
        </UAlert>

        <!-- Obsah profilu -->
        <template v-else-if="profile">

          <!-- Profilová karta -->
          <UCard class="mb-6">
            <div
              class="flex flex-wrap items-center justify-between gap-5"
            >
              <div class="flex items-center gap-5">

                <!-- Avatar -->
                <div
                  class="flex size-20 shrink-0 items-center justify-center rounded-full bg-orange-100 text-2xl font-semibold text-orange-600"
                >
                  <img v-if="profile.photo" :src="profile.photo" :alt="displayName" class="size-20 rounded-full object-cover">
                  <span v-else>{{ initials }}</span>
                </div>

                <!-- Jméno -->
                <div>
                  <h2 class="text-2xl font-semibold text-highlighted">
                    {{ displayName }}
                  </h2>

                  <p class="mt-1 text-sm text-muted">
                    Lektor · Olomove
                  </p>

                  <div class="mt-3">
                    <UBadge
                      color="primary"
                      variant="subtle"
                    >
                      <UIcon
                        name="i-lucide-graduation-cap"
                        class="mr-1 size-4"
                      />

                      Lektorský účet
                    </UBadge>
                  </div>
                </div>
              </div>

              <!-- Úprava profilu -->
              <UButton
                v-if="!isEditing"
                icon="i-lucide-pencil"
                color="primary"
                variant="outline"
                @click="startEditing"
                :ui="{ base: 'cursor-pointer' }"
              >
                Upravit profil
              </UButton>

            </div>
          </UCard>

          <div class="grid gap-6 lg:grid-cols-3">

            <!-- Levý sloupec -->
            <div class="space-y-6 lg:col-span-2">

              <!-- Osobní údaje -->
              <UCard>
                <template #header>
                  <div class="flex items-center gap-3">
                    <UIcon
                      name="i-lucide-user-round"
                      class="size-5 text-orange-600"
                    />

                    <h2 class="text-lg font-semibold text-highlighted">
                      Osobní údaje
                    </h2>
                  </div>
                </template>

                <div class="grid gap-5 sm:grid-cols-2">

                  <!-- Jméno -->
                  <div>
                    <label
                      for="lecturer-first-name"
                      class="mb-2 block text-sm font-medium text-muted"
                    >
                      Jméno
                    </label>

                    <UInput
                      v-if="isEditing"
                      id="lecturer-first-name"
                      v-model="form.firstName"
                      placeholder="Jméno"
                      :maxlength="100"
                      class="w-full"
                    />

                    <p
                      v-else
                      class="font-medium text-highlighted"
                    >
                      {{ profile.firstName }}
                    </p>
                  </div>

                  <!-- Příjmení -->
                  <div>
                    <label
                      for="lecturer-last-name"
                      class="mb-2 block text-sm font-medium text-muted"
                    >
                      Příjmení
                    </label>

                    <UInput
                      v-if="isEditing"
                      id="lecturer-last-name"
                      v-model="form.lastName"
                      placeholder="Příjmení"
                      :maxlength="100"
                      class="w-full"
                    />

                    <p
                      v-else
                      class="font-medium text-highlighted"
                    >
                      {{ profile.lastName }}
                    </p>
                  </div>

                </div>
              </UCard>

              <!-- Kontaktní údaje -->
              <UCard>
                <template #header>
                  <div class="flex items-center gap-3">
                    <UIcon
                      name="i-lucide-contact"
                      class="size-5 text-orange-600"
                    />

                    <h2 class="text-lg font-semibold text-highlighted">
                      Kontaktní údaje
                    </h2>
                  </div>
                </template>

                <div class="space-y-6">

                  <!-- E-mail -->
                  <div>
                    <p class="mb-2 text-sm font-medium text-muted">
                      E-mail
                    </p>

                    <div class="flex items-center gap-3">
                      <UIcon
                        name="i-lucide-mail"
                        class="size-5 text-orange-600"
                      />

                      <span class="font-medium text-highlighted">
                        {{ profile.email || 'Neuvedeno' }}
                      </span>
                    </div>

                    <p
                      v-if="isEditing"
                      class="mt-2 text-xs text-muted"
                    >
                      E-mail nelze změnit na této stránce.
                    </p>
                  </div>

                  <USeparator />

                  <!-- Telefon -->
                  <div>
                    <label
                      for="lecturer-phone"
                      class="mb-2 block text-sm font-medium text-muted"
                    >
                      Telefon
                    </label>

                    <UInput
                      v-if="isEditing"
                      id="lecturer-phone"
                      v-model="form.phoneNumber"
                      placeholder="+420 777 123 456"
                      type="tel"
                      :maxlength="30"
                      icon="i-lucide-phone"
                      class="w-full"
                    />

                    <div
                      v-else
                      class="flex items-center gap-3"
                    >
                      <UIcon
                        name="i-lucide-phone"
                        class="size-5 text-orange-600"
                      />

                      <span class="font-medium text-highlighted">
                        {{ profile.phoneNumber || 'Neuvedeno' }}
                      </span>
                    </div>
                  </div>

                </div>
              </UCard>

              <UCard>
                <template #header>
                  <div class="flex flex-wrap items-center justify-between gap-3">
                    <h2 class="text-lg font-semibold">Veřejný profil lektora</h2>
                  </div>
                </template>
                <form id="lecturer-profile-form" class="space-y-6" :aria-busy="isSaving || isProcessingPhoto" @submit.prevent="saveProfile">
                  <fieldset :disabled="isSaving" class="min-w-0 space-y-6">
                  <p class="text-sm text-muted">Tyto údaje a telefon se zobrazují návštěvníkům v sekci Lektoři.</p>
                  <div>
                    <label for="lecturer-photo" class="mb-2 block text-sm font-medium">Fotografie</label>
                    <img v-if="isEditing ? form.photo : profile.photo" :src="(isEditing ? form.photo : profile.photo) || ''" alt="Náhled fotografie lektora" class="mb-4 aspect-[2/3] w-48 rounded-lg object-cover">
                    <template v-if="isEditing">
                      <input id="lecturer-photo" type="file" accept="image/jpeg,image/png,image/webp" class="block w-full text-sm file:mr-4 file:rounded-lg file:border-0 file:bg-orange-50 file:px-4 file:py-2 file:text-orange-700" :disabled="isProcessingPhoto || isSaving" @change="uploadPhoto">
                      <p class="mt-2 text-xs text-muted">Vyberte JPG, PNG nebo WebP do 10 MB. Fotka se automaticky ořízne na střed a uloží jako WebP, 900 × 1350 px (2:3). Před uložením zkontrolujte náhled.</p>
                      <p v-if="isProcessingPhoto" class="mt-2 text-sm text-muted" role="status">Zpracování fotografie…</p>
                      <p v-if="photoError" class="mt-2 text-sm text-red-600" role="alert">{{ photoError }}</p>
                      <UButton v-if="form.photo" type="button" class="mt-3" color="neutral" variant="outline" :disabled="isProcessingPhoto || isSaving" @click="form.photo = ''; photoError = ''">Odstranit fotografii</UButton>
                    </template>
                    <p v-else-if="!profile.photo" class="text-sm text-muted">Zatím nevyplněno.</p>
                  </div>
                  <div>
                    <label for="lecturer-about" class="mb-2 block text-sm font-medium">Něco o mně</label>
                    <UTextarea v-if="isEditing" id="lecturer-about" v-model="form.aboutMe" :rows="5" :maxlength="4000" class="w-full" />
                    <p v-else class="whitespace-pre-line text-muted">{{ profile.aboutMe || 'Zatím nevyplněno.' }}</p>
                  </div>
                  <div>
                    <label for="lecturer-lessons" class="mb-2 block text-sm font-medium">Lekce</label>
                    <UTextarea v-if="isEditing" id="lecturer-lessons" v-model="form.lessons" :rows="3" :maxlength="2000" class="w-full" placeholder="Jaké tance a lekce vedete?" />
                    <p v-else class="whitespace-pre-line text-muted">{{ profile.lessons || 'Zatím nevyplněno.' }}</p>
                  </div>
                  <div>
                    <label for="lecturer-public-email" class="mb-2 block text-sm font-medium">Kontaktní e-mail pro veřejnost</label>
                    <UInput v-if="isEditing" id="lecturer-public-email" v-model="form.publicEmail" type="email" :maxlength="254" class="w-full" placeholder="vas@email.cz" />
                    <p v-else class="text-muted">{{ profile.publicEmail || 'Zatím nevyplněno.' }}</p>
                  </div>
                  <div>
                    <label for="lecturer-public-phone" class="mb-2 block text-sm font-medium">Kontaktní telefon pro veřejnost</label>
                    <UInput v-if="isEditing" id="lecturer-public-phone" v-model="form.phoneNumber" type="tel" :maxlength="30" class="w-full" placeholder="+420 777 123 456" />
                    <p v-else class="text-muted">{{ profile.phoneNumber || 'Zatím nevyplněno.' }}</p>
                  </div>
                  </fieldset>
                  <UButton :to="`/lecturers/${profile.id}`" variant="outline" icon="i-lucide-external-link">Zobrazit veřejný profil</UButton>
                </form>
              </UCard>

              <!-- Chyba při ukládání -->
              <UAlert
                v-if="saveError && isEditing"
                color="error"
                icon="i-lucide-circle-alert"
                title="Profil se nepodařilo uložit"
                :description="saveError"
              />

              <!-- Akce -->
              <div
                v-if="isEditing"
                class="flex flex-wrap justify-end gap-3"
              >
                <UButton
                  color="neutral"
                  variant="outline"
                  :disabled="isSaving || isProcessingPhoto"
                  @click="cancelEditing"
                >
                  Zrušit
                </UButton>

                <UButton
                  icon="i-lucide-save"
                  type="submit"
                  form="lecturer-profile-form"
                  color="primary"
                  :loading="isSaving"
                  :disabled="isSaving || isProcessingPhoto"
                >
                  Uložit změny
                </UButton>
              </div>

            </div>

            <!-- Pravý sloupec -->
            <div class="space-y-6">

              <!-- Informace o účtu -->
              <UCard>
                <template #header>
                  <div class="flex items-center gap-3">
                    <UIcon
                      name="i-lucide-shield-check"
                      class="size-5 text-orange-600"
                    />

                    <h2 class="text-lg font-semibold text-highlighted">
                      Informace o účtu
                    </h2>
                  </div>
                </template>

                <div class="space-y-5">

                  <div>
                    <p class="text-sm text-muted">
                      Typ účtu
                    </p>

                    <div class="mt-2">
                      <UBadge color="primary" variant="subtle">
                        Lektor
                      </UBadge>
                    </div>
                  </div>

                  <div>
                    <p class="text-sm text-muted">
                      Členem od
                    </p>

                    <p class="mt-1 font-medium text-highlighted">
                      {{ formatDate(profile.createdAt) }}
                    </p>
                  </div>

                  <div>
                    <p class="text-sm text-muted">
                      Stav účtu
                    </p>

                    <div class="mt-2">
                      <UBadge color="success" variant="subtle">
                        Aktivní
                      </UBadge>
                    </div>
                  </div>

                </div>
              </UCard>

            </div>
          </div>
        </template>

      </div>
    </main>
  </div>
</template>
