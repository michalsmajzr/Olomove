<script setup lang="ts">
type CurrentUser = { roles: string[] }
const currentUser = useState<CurrentUser | null>('auth-user', () => null)
const isAdmin = computed(() => currentUser.value?.roles.includes('Admin') ?? false)
const toast = useToast()

const { data: aboutData, refresh } = useAboutPage()

const title = ref(aboutData.value?.title ?? 'Nadpis')
const content = ref(aboutData.value?.content ?? 'Obsah')
const introImage = ref<string | null>(aboutData.value?.introImage ?? null)
const isProcessingImage = ref(false)
const imageError = ref('')

watch(aboutData, (newData) => {
  if (newData) {
    title.value = newData.title
    content.value = newData.content
    introImage.value = newData.introImage ?? null
  }
}, { immediate: true })

const isSaving = ref(false)

async function uploadIntroImage(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  if (!file) return
  imageError.value = ''
  if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > 10 * 1024 * 1024) {
    imageError.value = 'Vyberte JPG, PNG nebo WebP do 10 MB.'
    input.value = ''
    return
  }
  isProcessingImage.value = true
  const url = URL.createObjectURL(file)
  try {
    const image = new Image()
    image.src = url
    await image.decode()
    const canvas = document.createElement('canvas')
    canvas.width = 1920
    canvas.height = 1080
    const context = canvas.getContext('2d')
    if (!context) throw new Error('Canvas unavailable')
    const scale = Math.max(canvas.width / image.width, canvas.height / image.height)
    const width = canvas.width / scale
    const height = canvas.height / scale
    context.drawImage(image, (image.width - width) / 2, (image.height - height) / 2, width, height, 0, 0, canvas.width, canvas.height)
    const processed = canvas.toDataURL('image/webp', 0.85)
    if (!processed.startsWith('data:image/webp;base64,') || processed.length > 2000000) throw new Error('Image too large')
    introImage.value = processed
  } catch {
    imageError.value = 'Obrázek se nepodařilo zpracovat. Vyberte jiný obrázek.'
  } finally {
    URL.revokeObjectURL(url)
    isProcessingImage.value = false
    input.value = ''
  }
}

async function saveContent() {
  if (isSaving.value || isProcessingImage.value) return
  isSaving.value = true
  try {
    // put do databaze
    await $fetch('/api/admin/about', {
      method: 'PUT',
      credentials: 'include',
      body: {
        title: title.value,
        content: content.value,
        introImage: introImage.value
      }
    })

    await refresh()

    toast.add({
      title: 'Úspěch',
      description: 'Obsah byl úspěšně aktualizován.',
      color: 'success'
    })
  } catch (error: any) {
    const errors = error?.data?.errors
    const validationMessage = errors
      ? Object.values(errors).flat().join(' ')
      : null

    toast.add({
      title: 'Chyba',
      description: validationMessage
        ?? error?.data?.detail
        ?? error?.data?.message
        ?? 'Obsah se nepodařilo aktualizovat.',
      color: 'error'
    })
  } finally {
    isSaving.value = false
  }
}
</script>


<template>
  <div>


    <div class="about-section px-4">
      <div class="mx-auto max-w-216 text-center">
        <!-- nadpis -->
        <h2 class="about-heading text-4xl font-bold text-orange-500">
          O nás
        </h2>

        <!-- karta -->
        <div class="rounded-xl border border-slate-200 bg-white px-6 py-8 sm:px-8 sm:py-8 text-center">

          <!-- editace pro admina -->
          <form v-if="isAdmin" @submit.prevent="saveContent">
            <fieldset :disabled="isSaving || isProcessingImage" class="min-w-0 space-y-4">
            <div>
              <label class="block text-xs font-semibold text-slate-400 mb-1 text-left">Nadpis</label>
              <UInput v-model="title"
                      size="lg"
                      class="w-full text-center font-bold text-slate-800" />
            </div>

            <div>
              <label class="block text-xs font-semibold text-slate-400 mb-1 text-left">Text</label>
              <UTextarea v-model="content"
                         :rows="12"
                         class="w-full text-center text-slate-600 leading-relaxed" />
            </div>

            <div class="text-left">
              <label for="about-intro-image" class="mb-2 block text-sm font-semibold text-slate-700">Úvodní obrázek hlavní stránky</label>
              <img v-if="introImage" :src="introImage" alt="Náhled úvodního obrázku" class="mb-4 aspect-video w-full rounded-lg object-cover">
              <input id="about-intro-image" type="file" accept="image/jpeg,image/png,image/webp" class="block w-full text-sm file:mr-4 file:rounded-lg file:border-0 file:bg-orange-50 file:px-4 file:py-2 file:text-orange-700" aria-describedby="about-intro-image-help" @change="uploadIntroImage">
              <p id="about-intro-image-help" class="mt-2 text-xs text-slate-500">JPG, PNG nebo WebP do 10 MB. Obrázek se ořízne na střed a uloží jako WebP, 1920 × 1080 px (16:9). Po kliknutí na Uložit změny se zobrazí na úvodu hlavní stránky.</p>
              <p v-if="isProcessingImage" class="mt-2 text-sm text-slate-500" role="status">Zpracování obrázku…</p>
              <p v-if="imageError" class="mt-2 text-sm text-red-600" role="alert">{{ imageError }}</p>
              <UButton v-if="introImage" type="button" class="mt-3" color="neutral" variant="outline" @click="introImage = null; imageError = ''">Odstranit úvodní obrázek</UButton>
            </div>

            <div class="pt-2 flex justify-center">
              <UButton label="Uložit změny"
                       color="primary"
                       size="md"
                       icon="i-lucide-check"
                       :loading="isSaving"
                       type="submit"
                       class="px-6 cursor-pointer"
                       />
            </div>
            </fieldset>
          </form>

          <!-- zobrazeni pro ostatni -->
          <div v-else class="space-y-6">
            <h2 class="text-xl font-bold text-slate-800">
              {{ title }}
            </h2>

            <div class="whitespace-pre-line text-sm sm:text-base leading-relaxed text-slate-600">
              {{ content }}
            </div>
          </div>

        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.about-section { padding-top: 6rem; padding-bottom: 5rem; }
.about-heading { margin-bottom: 5.25rem; }
@media (max-width: 639px) { .about-section { padding-top: 3rem; } .about-heading { margin-bottom: 2rem; } }
</style>
