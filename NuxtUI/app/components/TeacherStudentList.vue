<script setup lang="ts">
const props = defineProps<{ classrooms: { id: string, name: string }[], refreshKey: number }>()
const selectedClassroomId = defineModel<string | null>({ default: null })
const emit = defineEmits<{ changed: [] }>()
type StudentRow = { missingInformation: string[], id: string, name: string, classroomId: string | null, classroomName: string | null, courseName: string | null, danceRole: string | null, guardianName: string | null, guardianEmail: string | null, guardianPhone: string | null, phoneNumber: string | null, note: string | null }
const { data: students, pending, error, refresh } = useFetch<StudentRow[]>('/api/teacher/students', { credentials: 'include', server: false })
watch(() => props.refreshKey, () => refresh())
const options = computed(() => [{ label: 'Všechny třídy', value: 'ALL' }, { label: 'Bez třídy', value: 'NONE' }, ...props.classrooms.map(c => ({ label: c.name, value: c.id }))])
const filter = computed({
  get: () => selectedClassroomId.value ?? 'ALL',
  set: (value: string) => { selectedClassroomId.value = value === 'ALL' ? null : value }
})
const search = ref<string | null>('')
function normalizeSearch(value: string) {
  return value.normalize('NFD').replace(/\p{M}/gu, '').toLocaleLowerCase('cs-CZ').trim()
}
const searchTerms = computed(() => normalizeSearch(search.value ?? '').split(/\s+/).filter(Boolean))
const rows = computed(() => (students.value ?? []).filter((s) => {
  const inClassroom = !selectedClassroomId.value || (selectedClassroomId.value === 'NONE' ? !s.classroomId : s.classroomId === selectedClassroomId.value)
  return inClassroom && searchTerms.value.every(term => normalizeSearch(s.name).includes(term))
}))
const suggestions = computed(() => searchTerms.value.length
  ? rows.value.map(student => ({
      label: student.name,
      description: [student.classroomName || 'Bez třídy', student.courseName || 'Bez kurzu'].join(' · ')
    }))
  : [])
const columns = [{ accessorKey: 'name', header: 'Jméno a příjmení' }, { accessorKey: 'classroomName', header: 'Třída' }, { accessorKey: 'courseName', header: 'Kurz' }, { accessorKey: 'danceRole', header: 'Role' }, { id: 'contact', header: 'Kontakt' }, { accessorKey: 'note', header: 'Poznámka' }, { id: 'actions', header: 'Akce' }]
const deleting = ref<StudentRow | null>(null)
const open = ref(false)
const busy = ref(false)
const deleteError = ref('')
const toast = useToast()
const exporting = ref(false)
const selectedClassroom = computed(() => props.classrooms.find(c => c.id === selectedClassroomId.value) ?? null)
const exportLabel = computed(() => selectedClassroom.value
  ? `Stáhnout žáky třídy ${selectedClassroom.value.name} (Excel)`
  : selectedClassroomId.value === 'NONE' ? 'Stáhnout žáky bez třídy (Excel)' : 'Stáhnout všechny žáky (Excel)')
async function imported() {
  await refresh()
  emit('changed')
}
async function downloadStudents() {
  if (exporting.value) return
  exporting.value = true
  const classroomId = selectedClassroomId.value
  const scope = selectedClassroom.value?.name.replace(/[^\p{L}\p{N}-]/gu, '-') || (classroomId === 'NONE' ? 'bez-tridy' : 'vsechny-tridy')
  try {
    const blob = await $fetch<Blob>('/api/teacher/students/export', {
      credentials: 'include',
      responseType: 'blob',
      query: classroomId === 'NONE' ? { unassignedOnly: true } : classroomId ? { classroomId } : undefined
    })
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = 'zaci-' + scope + '-' + new Date().toISOString().slice(0, 10) + '.xlsx'
    document.body.appendChild(link)
    link.click()
    link.remove()
    setTimeout(() => URL.revokeObjectURL(url), 1000)
  } catch {
    toast.add({ title: 'Export se nezdařil', description: 'Žáky se nepodařilo stáhnout. Zkuste to znovu.', color: 'error' })
  } finally {
    exporting.value = false
  }
}
function confirmDelete(student: StudentRow) {
  deleting.value = student
  deleteError.value = ''
  open.value = true
}
async function remove() {
  if (!deleting.value || busy.value) return
  busy.value = true
  deleteError.value = ''
  try {
    await $fetch('/api/teacher/students/' + deleting.value.id, { method: 'DELETE', credentials: 'include' })
    students.value = (students.value ?? []).filter(s => s.id !== deleting.value?.id)
    open.value = false
    toast.add({ title: 'Žák smazán', color: 'success' })
    emit('changed')
  } catch {
    deleteError.value = 'Žáka se nepodařilo smazat.'
  } finally {
    busy.value = false
  }
}
function contact(student: StudentRow) {
  return [student.guardianName, student.guardianPhone || student.phoneNumber, student.guardianEmail].filter(Boolean).join(' · ') || '—'
}
</script>

<template>
  <UCard
    class="mt-8"
    :ui="{ header: 'p-6 sm:p-6', body: 'p-0 sm:p-0' }"
  >
    <template #header>
      <div class="flex flex-wrap items-center justify-between gap-4">
        <h2 class="text-lg font-semibold text-highlighted">
          Seznam žáků ({{ rows.length }})
        </h2>
        <div class="ml-auto flex flex-wrap items-center gap-3">
          <USelect
            v-model="filter"
            :items="options"
            class="w-56"
            aria-label="Filtrovat žáky podle třídy"
          />
          <UInputMenu
            v-model="search"
            mode="autocomplete"
            value-key="label"
            :items="suggestions"
            icon="i-lucide-search"
            placeholder="Hledat"
            aria-label="Hledat žáka podle jména nebo příjmení"
            class="max-w-full transition-[width] duration-200 focus-within:w-60 motion-reduce:transition-none"
            :class="search ? 'w-60' : 'w-32'"
            :clear="{ 'aria-label': 'Vymazat hledání' }"
            :ui="{ trailingIcon: 'hidden' }"
            :open-on-focus="false"
            :open-on-click="false"
            :reset-search-term-on-blur="false"
            :disabled="pending || !!error"
            ignore-filter
            virtualize
          >
            <template #empty>
              Žádný odpovídající žák.
            </template>
          </UInputMenu>
          <UButton
            :to="{ path: '/teacher/add-student', query: selectedClassroomId && selectedClassroomId !== 'NONE' ? { classroomId: selectedClassroomId } : {} }"
            label="Přidat studenta"
          />
        </div>
      </div>
      <div class="mt-4 flex flex-wrap gap-3">
        <UButton
          :label="exportLabel"
          icon="i-lucide-download"
          color="neutral"
          variant="outline"
          :loading="exporting"
          :disabled="exporting"
          @click="downloadStudents"
        />
        <TeacherStudentImport
          :classroom="selectedClassroom"
          @imported="imported"
        />
      </div>
      <p
        v-if="!selectedClassroom"
        class="mt-3 text-sm text-muted"
      >
        Pro import z Excelu nejprve klikněte na třídu nebo ji vyberte v seznamu.
      </p>
    </template>
    <p
      v-if="pending"
      class="p-6 text-muted"
    >
      Načítání žáků…
    </p>
    <UAlert
      v-else-if="error"
      class="m-6"
      color="error"
      description="Seznam žáků se nepodařilo načíst."
    />
    <UTable
      v-else
      :data="rows"
      :columns="columns"
      :empty="searchTerms.length ? 'Hledání neodpovídá žádný žák.' : 'Žádní žáci k zobrazení.'"
      class="w-full"
    >
      <template #name-cell="{ row }">
        <span class="inline-flex items-center gap-2">
          {{ row.original.name || 'Nevyplněné jméno' }}
          <UTooltip
            v-if="row.original.missingInformation.length"
            :text="'Chybí: ' + row.original.missingInformation.join(', ')"
          >
            <span
              tabindex="0"
              class="inline-flex text-error"
              :aria-label="'Chybí: ' + row.original.missingInformation.join(', ')"
            ><UIcon
              name="i-lucide-circle-alert"
              class="size-5"
            /></span>
          </UTooltip>
        </span>
      </template>
      <template #courseName-cell="{ row }">
        {{ row.original.courseName || 'Bez kurzu' }}
      </template>
      <template #classroomName-cell="{ row }">
        {{ row.original.classroomName || '—' }}
      </template>
      <template #danceRole-cell="{ row }">
        {{ row.original.danceRole || '—' }}
      </template>
      <template #note-cell="{ row }">
        {{ row.original.note || '—' }}
      </template>
      <template #contact-cell="{ row }">
        {{ contact(row.original) }}
      </template>
      <template #actions-cell="{ row }">
        <div class="flex gap-2">
          <UButton
            :to="'/teacher/students/' + row.original.id"
            label="Upravit žáka"
            size="xs"
            color="neutral"
            variant="outline"
          /><UButton
            label="Smazat žáka"
            size="xs"
            color="error"
            variant="outline"
            @click="confirmDelete(row.original)"
          />
        </div>
      </template>
    </UTable>
  </UCard>
  <UModal
    v-model:open="open"
    title="Smazat žáka"
    :dismissible="!busy"
    :close="!busy"
    :ui="{ footer: 'justify-end' }"
  >
    <template #body>
      <p>Opravdu chcete smazat žáka „{{ deleting?.name }}“? Tuto akci nelze vrátit zpět.</p><UAlert
        v-if="deleteError"
        class="mt-4"
        color="error"
        :description="deleteError"
      />
    </template>
    <template #footer>
      <UButton
        label="Zrušit"
        color="neutral"
        variant="outline"
        :disabled="busy"
        @click="open = false"
      /><UButton
        label="Smazat žáka"
        color="error"
        :loading="busy"
        :disabled="busy"
        @click="remove"
      />
    </template>
  </UModal>
</template>
