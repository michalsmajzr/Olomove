<script setup lang="ts">
definePageMeta({
  middleware: 'teacher'
})

type ClassroomRow = {
  id: string
  name: string
  classTeacherName: string | null
  note: string | null
  studentCount: number
}

const classrooms = ref<ClassroomRow[]>([])
const isLoading = ref(true)
const errorMessage = ref('')
const toast = useToast()
const studentRefreshKey = ref(0)
async function refreshClassrooms() {
  try { classrooms.value = await $fetch<ClassroomRow[]>('/api/teacher/classrooms', { credentials: 'include' }) }
  catch { toast.add({ title: 'Počty žáků se nepodařilo aktualizovat.', color: 'error' }) }
}
const selectedClassroomId = ref<string | null>(null)
const deletingClassroom = ref<ClassroomRow | null>(null)
const isDeleteModalOpen = ref(false)
const isDeleting = ref(false)
const deleteError = ref('')

function confirmDelete(classroom: ClassroomRow) {
  deletingClassroom.value = classroom
  deleteError.value = ''
  isDeleteModalOpen.value = true
}

async function deleteClassroom() {
  if (!deletingClassroom.value || isDeleting.value) return
  isDeleting.value = true
  deleteError.value = ''
  const id = deletingClassroom.value.id
  try {
    await $fetch('/api/teacher/classrooms/' + id, { method: 'DELETE', credentials: 'include' })
    classrooms.value = classrooms.value.filter(item => item.id !== id)
    if (selectedClassroomId.value === id) selectedClassroomId.value = null
    studentRefreshKey.value++
    isDeleteModalOpen.value = false
    toast.add({ title: 'Třída smazána', color: 'success' })
  } catch {
    deleteError.value = 'Třídu se nepodařilo smazat. Zkuste to znovu.'
  } finally {
    isDeleting.value = false
  }
}

onMounted(async () => {
  try {
    classrooms.value = await $fetch<ClassroomRow[]>('/api/teacher/classrooms', { credentials: 'include' })
  } catch {
    errorMessage.value = 'Seznam tříd se nepodařilo načíst.'
  } finally {
    isLoading.value = false
  }
})
</script>

<template>
  <div>
    <AppNavbar />

    <main class="bg-muted/30">
      <div class="mx-auto min-h-[calc(100vh-5rem)] max-w-7xl px-6 py-10">
        <div class="mb-8 flex flex-wrap items-center justify-between gap-4">
          <div>
            <h1 class="text-3xl font-semibold tracking-tight text-highlighted">
              Třídy a žáci
            </h1>
            <p class="mt-2 text-base text-muted">
              Přehled tříd a žáků ve vašich školních kurzech.
            </p>
          </div>
          <NuxtLink to="/teacher/add-classroom">
            <UButton label="Přidat třídu" color="primary" :ui="{ base: 'cursor-pointer' }" />
          </NuxtLink>
        </div>

        <UCard :ui="{ header: 'p-6 sm:p-6', body: 'p-6 sm:p-6' }">
          <template #header>
            <h2 class="text-lg font-semibold text-highlighted">Přehled tříd</h2>
            <p class="mt-1 text-sm text-muted">Kliknutím na třídu ji vyberete pro přiřazení žáka a filtr seznamu.</p>
          </template>
          <p v-if="isLoading" class="text-sm text-muted">Načítání tříd…</p>
          <UAlert v-else-if="errorMessage" color="error" :description="errorMessage" />
          <div v-else-if="classrooms.length" class="grid grid-cols-1 gap-5 md:grid-cols-2 lg:grid-cols-3">
            <div v-for="classroom in classrooms" :key="classroom.id"
                 class="relative rounded-lg border p-5"
                 :class="selectedClassroomId === classroom.id ? 'border-primary bg-primary/5' : 'border-default'">
              <button type="button" class="absolute inset-0 cursor-pointer rounded-lg focus-visible:outline-2 focus-visible:outline-primary"
                      :aria-label="'Vybrat třídu ' + classroom.name" :aria-pressed="selectedClassroomId === classroom.id"
                      @click="selectedClassroomId = selectedClassroomId === classroom.id ? null : classroom.id" />
              <div class="pointer-events-none relative flex flex-wrap items-start justify-between gap-3">
                <div class="min-w-0">
                  <h3 class="break-words text-lg font-semibold text-highlighted">{{ classroom.name }}</h3>
                  <p v-if="classroom.classTeacherName" class="mt-1 text-sm text-muted">Třídní: {{ classroom.classTeacherName }}</p>
                </div>
                <div class="pointer-events-auto flex gap-2">
                  <UButton :to="'/teacher/classes/' + classroom.id" label="Upravit" size="xs" color="neutral" variant="outline" />
                  <UButton label="Smazat" size="xs" color="error" variant="outline" class="cursor-pointer" @click="confirmDelete(classroom)" />
                </div>
              </div>
              <p class="pointer-events-none relative mt-3 text-sm text-primary">Počet žáků: {{ classroom.studentCount }}</p>
            </div>
          </div>
          <p v-else class="text-sm text-muted">Zatím nemáte žádné třídy.</p>
        </UCard>

        <TeacherStudentList v-model="selectedClassroomId" :classrooms="classrooms" :refresh-key="studentRefreshKey" @changed="refreshClassrooms" />

        <UModal v-model:open="isDeleteModalOpen" title="Smazat třídu" :dismissible="!isDeleting" :close="!isDeleting" :ui="{ footer: 'justify-end' }">
          <template #body>
            <p class="text-sm text-muted">Opravdu chcete smazat třídu „{{ deletingClassroom?.name }}“? Žáci zůstanou zachováni, pouze se zruší jejich přiřazení ke třídě. Tuto akci nelze vrátit zpět.</p>
            <UAlert v-if="deleteError" class="mt-4" color="error" :description="deleteError" />
          </template>
          <template #footer>
            <UButton label="Zrušit" color="neutral" variant="outline" :disabled="isDeleting" @click="isDeleteModalOpen = false" />
            <UButton label="Smazat třídu" color="error" :loading="isDeleting" :disabled="isDeleting" @click="deleteClassroom" />
          </template>
        </UModal>
      </div>
    </main>
  </div>
</template>
