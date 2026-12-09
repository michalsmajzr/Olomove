<script setup lang="ts">
definePageMeta({
  middleware: 'teacher'
})

const route = useRoute()
const classroomId = String(route.params.id)
const isLoading = ref(true)
const loadError = ref('')

onMounted(async () => {
  try {
    const classroom = await $fetch<{ name: string; classTeacherName: string | null; note: string | null }>('/api/teacher/classrooms/' + classroomId, { credentials: 'include' })
    form.name = classroom.name
    form.classTeacherName = classroom.classTeacherName ?? ''
    form.note = classroom.note ?? ''
  } catch {
    loadError.value = 'Třídu se nepodařilo načíst nebo k ní nemáte přístup.'
  } finally {
    isLoading.value = false
  }
})

const toast = useToast()
const isSubmitting = ref(false)
const form = reactive({ name: '', classTeacherName: '', note: '' })
const errorMessage = ref('')

async function saveClassroom() {
  if (isSubmitting.value) return

  errorMessage.value = ''
  if (!form.name.trim()) {
    errorMessage.value = 'Název třídy je povinný.'
    return
  }

  isSubmitting.value = true
  try {
    await $fetch<{ id: string; name: string }>('/api/teacher/classrooms/' + classroomId, {
      method: 'PUT',
      credentials: 'include',
      body: {
        name: form.name.trim(),
        classTeacherName: form.classTeacherName.trim() || null,
        note: form.note.trim() || null
      }
    })

    toast.add({ title: 'Změny uloženy', color: 'success' })
    await navigateTo('/teacher/classes')
  } catch (error: unknown) {
    const response = error as { data?: { errors?: Record<string, string[]>; detail?: string; message?: string } }
    const validationMessage = Object.values(response.data?.errors ?? {}).flat().join(' ')
    errorMessage.value = validationMessage || response.data?.detail || response.data?.message || 'Změny se nepodařilo uložit. Zkuste to znovu.'
  } finally {
    isSubmitting.value = false
  }
}
</script>

<template>
  <div>
    <AppNavbar />

    <main class="bg-muted/30">
      <div class="mx-auto min-h-[calc(100vh-5rem)] max-w-7xl px-6 py-10">
        <UButton to="/teacher/classes"
                 icon="i-lucide-arrow-left"
                 color="neutral"
                 variant="ghost"
                 class="mb-6">
          Zpět na seznam tříd
        </UButton>

        <div class="mb-8">
          <h1 class="text-3xl font-semibold tracking-tight text-highlighted">Upravit třídu</h1>
        </div>

        <p v-if="isLoading" class="text-sm text-muted">Načítání třídy…</p>
        <UAlert v-else-if="loadError" color="error" :description="loadError" />
        <form v-else @submit.prevent="saveClassroom">
          <UCard :ui="{
            header: 'p-6 sm:p-6',
            body: 'space-y-6 p-6 sm:p-6',
            footer: 'p-6 sm:p-6'
          }">
            <template #header>
              <h2 class="text-lg font-semibold text-highlighted">Upravit třídu</h2>
            </template>

            <UAlert v-if="errorMessage" color="error" :description="errorMessage" />

            <div class="grid grid-cols-1 gap-6 md:grid-cols-3">
              <UFormField label="Název třídy" name="name" required>
                <UInput v-model="form.name" placeholder="např. 8.C" class="w-full" maxlength="100" required :disabled="isSubmitting" />
              </UFormField>
              <UFormField label="Třídní učitel" name="classTeacherName">
                <UInput v-model="form.classTeacherName" placeholder="např. Petr" class="w-full" maxlength="200" :disabled="isSubmitting" />
              </UFormField>
              <UFormField label="Poznámka ke třídě" name="note">
                <UInput v-model="form.note" placeholder="např. 24 dětí" class="w-full" maxlength="1000" :disabled="isSubmitting" />
              </UFormField>
            </div>

            <template #footer>
              <UButton type="submit" color="primary" :loading="isSubmitting" :disabled="isSubmitting" :ui="{ base: 'cursor-pointer' }">
                Uložit změny
              </UButton>
            </template>
          </UCard>
        </form>
      </div>
    </main>
  </div>
</template>
