<script setup lang="ts">
definePageMeta({
  middleware: 'teacher'
})

const toast = useToast()
const isSubmitting = ref(false)
const form = reactive({ name: '', classTeacherName: '', note: '' })
const errorMessage = ref('')

async function addClassroom() {
  if (isSubmitting.value) return

  errorMessage.value = ''
  if (!form.name.trim()) {
    errorMessage.value = 'Název třídy je povinný.'
    return
  }

  isSubmitting.value = true
  try {
    const created = await $fetch<{ id: string; name: string }>('/api/teacher/classrooms', {
      method: 'POST',
      credentials: 'include',
      body: {
        name: form.name.trim(),
        classTeacherName: form.classTeacherName.trim() || null,
        note: form.note.trim() || null
      }
    })

    toast.add({ title: 'Třída přidána', description: `Třída „${created.name}“ byla úspěšně vytvořena.`, color: 'success' })
    await navigateTo('/teacher/classes')
  } catch (error: unknown) {
    const response = error as { data?: { errors?: Record<string, string[]>; detail?: string; message?: string } }
    const validationMessage = Object.values(response.data?.errors ?? {}).flat().join(' ')
    errorMessage.value = validationMessage || response.data?.detail || response.data?.message || 'Třídu se nepodařilo přidat. Zkuste to znovu.'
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
          <h1 class="text-3xl font-semibold tracking-tight text-highlighted">Přidat třídu</h1>
        </div>

        <form @submit.prevent="addClassroom">
          <UCard :ui="{
            header: 'p-6 sm:p-6',
            body: 'space-y-6 p-6 sm:p-6',
            footer: 'p-6 sm:p-6'
          }">
            <template #header>
              <h2 class="text-lg font-semibold text-highlighted">Přidat třídu</h2>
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
                Přidat třídu
              </UButton>
            </template>
          </UCard>
        </form>
      </div>
    </main>
  </div>
</template>
