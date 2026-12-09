<script setup lang="ts">
const props = defineProps<{ studentId?: string }>()
const route = useRoute()
const toast = useToast()
const loading = ref(true)
const loadError = ref('')
const saving = ref(false)
const errorMessage = ref('')
const maxBirthDate = ref('')
function todayDate() {
  return new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Prague', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date())
}
const classrooms = ref<{ id: string; name: string; classTeacherName: string | null }[]>([])
const courses = ref<{ id: string; name: string }[]>([])
const form = reactive({ firstName: '', lastName: '', dateOfBirth: '', phoneNumber: '', guardianName: '', guardianPhone: '', guardianEmail: '', danceRole: 'NONE', classroomId: 'NONE', courseId: 'NONE', note: '', rotation: true })
const classroomOptions = computed(() => [{ label: 'Bez třídy', value: 'NONE' }, ...classrooms.value.map(c => ({ label: c.name + (c.classTeacherName ? ' (' + c.classTeacherName + ')' : ''), value: c.id }))])
const courseOptions = computed(() => [{ label: 'Bez kurzu', value: 'NONE' }, ...courses.value.map(c => ({ label: c.name, value: c.id }))])
const roleOptions = [{ label: '-- Nevybráno --', value: 'NONE' }, { label: 'Leader', value: 'Leader' }, { label: 'Follower', value: 'Follower' }]
onMounted(async () => {
  maxBirthDate.value = todayDate()
  try {
    const [classes, schoolCourses] = await Promise.all([
      $fetch<typeof classrooms.value>('/api/teacher/classrooms', { credentials: 'include' }),
      $fetch<typeof courses.value>('/api/teacher/students/school-courses', { credentials: 'include' })
    ])
    classrooms.value = classes
    courses.value = schoolCourses
    if (props.studentId) {
      const student = await $fetch<Record<string, unknown>>('/api/teacher/students/' + props.studentId, { credentials: 'include' })
      for (const key of Object.keys(form) as (keyof typeof form)[]) {
        if (key === 'rotation') form.rotation = student.rotation === true
        else form[key] = typeof student[key] === 'string' ? student[key] as string : (key === 'classroomId' || key === 'danceRole' || key === 'courseId' ? 'NONE' : '')
      }
    } else if (typeof route.query.classroomId === 'string' && classes.some(c => c.id === route.query.classroomId)) {
      form.classroomId = route.query.classroomId
    }
  } catch {
    loadError.value = 'Formulář se nepodařilo načíst nebo k žákovi nemáte přístup.'
  } finally { loading.value = false }
})
async function save() {
  if (saving.value) return
  errorMessage.value = ''
  maxBirthDate.value = todayDate()
  if (form.dateOfBirth && form.dateOfBirth > maxBirthDate.value) {
    errorMessage.value = 'Datum narození nemůže být v budoucnosti.'
    return
  }
  if (!form.firstName.trim() || !form.lastName.trim()) {
    errorMessage.value = 'Vyplňte jméno a příjmení.'
    return
  }
  saving.value = true
  try {
    await $fetch('/api/teacher/students' + (props.studentId ? '/' + props.studentId : ''), {
      method: props.studentId ? 'PUT' : 'POST', credentials: 'include',
      body: { ...form, courseId: form.courseId === 'NONE' ? null : form.courseId, firstName: form.firstName.trim(), lastName: form.lastName.trim(), dateOfBirth: form.dateOfBirth || null,
        guardianEmail: form.guardianEmail.trim() || null, classroomId: form.classroomId === 'NONE' ? null : form.classroomId, danceRole: form.danceRole === 'NONE' ? null : form.danceRole }
    })
    toast.add({ title: props.studentId ? 'Změny uloženy' : 'Žák přidán', color: 'success' })
    await navigateTo('/teacher/classes')
  } catch (error: unknown) {
    const response = error as { data?: { errors?: Record<string, string[]>; detail?: string } }
    errorMessage.value = Object.values(response.data?.errors ?? {}).flat().join(' ') || response.data?.detail || 'Žáka se nepodařilo uložit.'
  } finally { saving.value = false }
}
</script>
<template>
  <p v-if="loading" class="text-muted">Načítání formuláře…</p>
  <UAlert v-else-if="loadError" color="error" :description="loadError" />
  <form v-else @submit.prevent="save">
    <UCard :ui="{ header: 'p-6 sm:p-6', body: 'space-y-6 p-6 sm:p-6', footer: 'p-6 sm:p-6' }">
      <template #header><h2 class="text-lg font-semibold">{{ studentId ? 'Upravit žáka' : 'Přidat studenta' }}</h2></template>
      <UAlert v-if="errorMessage" color="error" :description="errorMessage" />
      <UAlert v-if="!courses.length" color="warning" description="Nejsou dostupné žádné školní kurzy. Žáka můžete uložit bez kurzu a přiřadit ho později." />
      <div class="grid grid-cols-1 gap-6 md:grid-cols-3">
              <UFormField label="Křestní jméno" required><UInput v-model="form.firstName" type="text" placeholder="např. Jan" class="w-full" maxlength="100" required :disabled="saving" /></UFormField>
              <UFormField label="Příjmení" required><UInput v-model="form.lastName" type="text" placeholder="např. Novák" class="w-full" maxlength="100" required :disabled="saving" /></UFormField>
              <UFormField label="Datum narození"><UInput v-model="form.dateOfBirth" type="date" :max="maxBirthDate" placeholder="" class="w-full" :disabled="saving" /></UFormField>
              <UFormField label="Telefon žáka"><UInput v-model="form.phoneNumber" type="tel" placeholder="+420 777 123 456" class="w-full" maxlength="50" :disabled="saving" /></UFormField>
              <UFormField label="Jméno zákonného zástupce"><UInput v-model="form.guardianName" type="text" placeholder="např. Petr Novák" class="w-full" maxlength="200" :disabled="saving" /></UFormField>
              <UFormField label="Telefon zákonného zástupce"><UInput v-model="form.guardianPhone" type="tel" placeholder="+420 601 234 567" class="w-full" maxlength="50" :disabled="saving" /></UFormField>
              <UFormField label="E-mail zákonného zástupce"><UInput v-model="form.guardianEmail" type="email" placeholder="rodic@example.cz" class="w-full" maxlength="254" :disabled="saving" /></UFormField>
        <UFormField label="Taneční role"><USelect v-model="form.danceRole" :items="roleOptions" class="w-full" :disabled="saving" /></UFormField>
        <UFormField label="Třída"><USelect v-model="form.classroomId" :items="classroomOptions" class="w-full" :disabled="saving" /></UFormField>
        <UFormField label="Kurz"><USelect v-model="form.courseId" :items="courseOptions" placeholder="Vyberte školní kurz" class="w-full" :disabled="saving" /></UFormField>
        <UFormField label="Poznámka"><UInput v-model="form.note" maxlength="1000" placeholder="např. přezůvky, alergie…" class="w-full" :disabled="saving" /></UFormField>
        <div class="flex items-end pb-2"><UCheckbox v-model="form.rotation" label="Střídání partnerů v kurzu (Rotation)" :disabled="saving" /></div>
      </div>
      <template #footer><UButton type="submit" :loading="saving" :disabled="saving">{{ studentId ? 'Uložit změny' : 'Přidat studenta' }}</UButton></template>
    </UCard>
  </form>
</template>
