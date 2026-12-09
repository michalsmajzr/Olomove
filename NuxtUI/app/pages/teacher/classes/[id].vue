<script setup lang="ts">
definePageMeta({
  middleware: 'teacher'
})

const route = useRoute()
const classroomId = String(route.params.id)
const isLoading = ref(true)
const loadError = ref('')
type ClassroomCourse = { id: string; name: string; studentCount: number }
const courses = ref<ClassroomCourse[]>([])
const unenrollingCourse = ref<ClassroomCourse | null>(null)
const isUnenrollOpen = ref(false)
const isUnenrolling = ref(false)
const unenrollError = ref('')

function confirmUnenroll(course: ClassroomCourse) {
  unenrollingCourse.value = course
  unenrollError.value = ''
  isUnenrollOpen.value = true
}

async function unenrollCourse() {
  if (!unenrollingCourse.value || isUnenrolling.value) return
  isUnenrolling.value = true
  unenrollError.value = ''
  const courseId = unenrollingCourse.value.id
  try {
    const result = await $fetch<{ studentCount: number }>('/api/teacher/classrooms/' + classroomId + '/courses/' + courseId, {
      method: 'DELETE', credentials: 'include'
    })
    courses.value = courses.value.filter(course => course.id !== courseId)
    isUnenrollOpen.value = false
    toast.add({ title: 'Třída odhlášena z kurzu', description: `Odhlášeno žáků: ${result.studentCount}.`, color: 'success' })
  } catch (error: unknown) {
    const response = error as { data?: { detail?: string } }
    unenrollError.value = response.data?.detail || 'Třídu se nepodařilo odhlásit z kurzu.'
  } finally {
    isUnenrolling.value = false
  }
}

onMounted(async () => {
  try {
    const classroom = await $fetch<{ name: string; classTeacherName: string | null; note: string | null; courses: ClassroomCourse[] }>('/api/teacher/classrooms/' + classroomId, { credentials: 'include' })
    form.name = classroom.name
    form.classTeacherName = classroom.classTeacherName ?? ''
    form.note = classroom.note ?? ''
    courses.value = classroom.courses ?? []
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
        <UCard v-if="!isLoading && !loadError" class="mt-6" :ui="{ header: 'p-6 sm:p-6', body: 'space-y-4 p-6 sm:p-6' }">
          <template #header>
            <h2 class="text-lg font-semibold text-highlighted">Kurzy třídy</h2>
            <p class="mt-1 text-sm text-muted">Kurzy, do kterých jsou aktuálně přiřazeni žáci této třídy.</p>
          </template>
          <div v-for="course in courses" :key="course.id" class="flex flex-wrap items-center justify-between gap-3">
            <div>
              <p class="font-medium text-highlighted">{{ course.name }}</p>
              <p class="text-sm text-muted">Počet žáků třídy v kurzu: {{ course.studentCount }}</p>
            </div>
            <UButton :label="'Odhlásit z kurzu „' + course.name + '“'" color="error" variant="outline" class="cursor-pointer" @click="confirmUnenroll(course)" />
          </div>
          <p v-if="!courses.length" class="text-sm text-muted">Žáci této třídy nejsou přihlášeni do žádného kurzu.</p>
        </UCard>

        <UModal v-model:open="isUnenrollOpen" title="Odhlásit třídu z kurzu" :dismissible="!isUnenrolling" :close="!isUnenrolling" :ui="{ footer: 'justify-end' }">
          <template #body>
            <p class="text-sm text-muted">Opravdu chcete odhlásit žáky třídy „{{ form.name }}“ z kurzu „{{ unenrollingCourse?.name }}“? Odhlášení se týká pouze žáků této třídy v tomto kurzu. Žáci zůstanou ve třídě.</p>
            <UAlert v-if="unenrollError" class="mt-4" color="error" :description="unenrollError" />
          </template>
          <template #footer>
            <UButton label="Zrušit" color="neutral" variant="outline" :disabled="isUnenrolling" @click="isUnenrollOpen = false" />
            <UButton label="Odhlásit z kurzu" color="error" :loading="isUnenrolling" :disabled="isUnenrolling" @click="unenrollCourse" />
          </template>
        </UModal>
      </div>
    </main>
  </div>
</template>
