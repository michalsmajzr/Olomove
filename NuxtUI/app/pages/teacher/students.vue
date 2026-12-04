<script setup lang="ts">
  const config = useRuntimeConfig()
  const toast = useToast()

  const NONE_VALUE = '__NONE__'

  interface SchoolClass {
    id: string
    name: string
    teacherName?: string | null
    note?: string | null
    courseId?: string | null
    courseName?: string | null
    studentCount?: number
  }

  interface StudentItem {
    id: string
    firstName: string
    lastName: string
    dateOfBirth?: string | null
    phoneNumber?: string
    guardianName?: string
    guardianEmail?: string
    guardianPhone?: string
    schoolClassId?: string | null
    schoolClassName?: string
    courseId?: string
    courseName?: string
    danceRole?: string
    rotation?: boolean
    note?: string
  }

  interface CourseOption {
    id: string
    name: string
  }

  const classes = ref<SchoolClass[]>([])
  const students = ref<StudentItem[]>([])
  const courses = ref<CourseOption[]>([])

  const isLoadingClasses = ref(true)
  const isLoadingStudents = ref(true)
  const isSavingClass = ref(false)
  const isSavingStudent = ref(false)
  const errorMessage = ref('')
  const selectedClassFilter = ref<string>('ALL')
  const studentMode = ref<'assign' | 'create'>('assign')

  const newClass = reactive({
    name: '',
    teacherName: '',
    note: '',
    courseId: NONE_VALUE
  })

  const editingClassId = ref<string | null>(null)
  const editClassForm = reactive({
    name: '',
    teacherName: '',
    note: '',
    courseId: NONE_VALUE
  })

  const studentSearchQuery = ref('')
  const showSuggestions = ref(false)
  const assignForm = reactive({
    studentId: '',
    schoolClassId: NONE_VALUE,
    courseId: NONE_VALUE,
    note: ''
  })

  const createForm = reactive({
    firstName: '',
    lastName: '',
    dateOfBirth: '',
    phoneNumber: '',
    guardianName: '',
    guardianEmail: '',
    guardianPhone: '',
    danceRole: NONE_VALUE,
    rotation: true,
    schoolClassId: NONE_VALUE,
    courseId: NONE_VALUE,
    note: ''
  })

  const studentColumns = [
    { accessorKey: 'fullName', header: 'Jméno a příjmení' },
    { accessorKey: 'classLabel', header: 'Třída' },
    { accessorKey: 'courseLabel', header: 'Kurz' },
    { accessorKey: 'roleLabel', header: 'Role' },
    { accessorKey: 'contactLabel', header: 'Kontakt' },
    { accessorKey: 'noteLabel', header: 'Poznámka' }
  ]

  const roleOptions = [
    { label: '-- Nevybráno --', value: NONE_VALUE },
    { label: 'Leader (partner)', value: 'Leader' },
    { label: 'Follower (partnerka)', value: 'Follower' }
  ]

  function extractArray<T>(res: unknown): T[] {
    if (Array.isArray(res)) return res as T[]
    if (res && typeof res === 'object') {
      const obj = res as Record<string, unknown>
      if (Array.isArray(obj.items)) return obj.items as T[]
      if (Array.isArray(obj.data)) return obj.data as T[]
      if (Array.isArray(obj.$values)) return obj.$values as T[]
    }
    return []
  }

  function normalizeText(text: string): string {
    return text
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .toLowerCase()
      .trim()
  }

  function sortStudentsList(list: StudentItem[]): StudentItem[] {
    return [...list].sort((a, b) => {
      const lastCmp = (a.lastName || '').localeCompare(b.lastName || '', 'cs')
      if (lastCmp !== 0) return lastCmp
      return (a.firstName || '').localeCompare(b.firstName || '', 'cs')
    })
  }

  function getErrorMessage(error: any, fallback: string): string {
    const errors = error?.data?.errors
    const validationMessage = errors
      ? Object.values(errors).flat().join(' ')
      : null

    return validationMessage
      ?? error?.data?.detail
      ?? error?.data?.message
      ?? fallback
  }

  function toNullableId(val?: string | null): string | null {
    if (!val || val === NONE_VALUE) return null
    return val
  }

  const classSelectItems = computed(() => [
    { label: '-- Bez třídy --', value: NONE_VALUE },
    ...classes.value.map(c => ({
      label: c.teacherName ? `${c.name} (${c.teacherName})` : c.name,
      value: c.id
    }))
  ])

  const filterClassItems = computed(() => [
    { label: 'Všechny třídy', value: 'ALL' },
    { label: 'Bez třídy', value: 'UNASSIGNED' },
    ...classes.value.map(c => ({
      label: c.name,
      value: c.id
    }))
  ])

  const courseSelectItems = computed(() => [
    { label: '-- Vyberte kurz --', value: NONE_VALUE },
    ...courses.value.map(c => ({
      label: c.name,
      value: c.id
    }))
  ])

  const matchingStudents = computed(() => {
    const q = normalizeText(studentSearchQuery.value)
    if (!q) {
      return students.value.slice(0, 12)
    }

    return students.value
      .filter(s => {
        const full1 = normalizeText(`${s.firstName} ${s.lastName}`)
        const full2 = normalizeText(`${s.lastName} ${s.firstName}`)
        return full1.startsWith(q) || full2.startsWith(q) || full1.includes(q)
      })
      .slice(0, 15)
  })

  const selectedExistingStudent = computed(() =>
    students.value.find(s => s.id === assignForm.studentId) || null
  )

  const filteredStudents = computed(() => {
    if (selectedClassFilter.value === 'ALL') {
      return students.value
    }
    if (selectedClassFilter.value === 'UNASSIGNED') {
      return students.value.filter(s => !s.schoolClassId)
    }
    return students.value.filter(s => s.schoolClassId === selectedClassFilter.value)
  })

  const tableRows = computed(() =>
    filteredStudents.value.map(st => ({
      ...st,
      fullName: `${st.firstName} ${st.lastName}`,
      classLabel: st.schoolClassName || '—',
      courseLabel: st.courseName || '—',
      roleLabel: st.danceRole || '—',
      contactLabel: [
        st.guardianName,
        st.guardianPhone || st.phoneNumber,
        st.guardianEmail
      ].filter(Boolean).join(' · ') || '—',
      noteLabel: st.note || '—'
    }))
  )

  function selectSuggestion(st: StudentItem) {
    assignForm.studentId = st.id
    studentSearchQuery.value = `${st.firstName} ${st.lastName}`
    assignForm.schoolClassId = st.schoolClassId || classes.value[0]?.id || NONE_VALUE
    assignForm.courseId = st.courseId || courses.value[0]?.id || NONE_VALUE
    assignForm.note = st.note || ''
    showSuggestions.value = false
  }

  function onSearchInput() {
    showSuggestions.value = true
    if (
      selectedExistingStudent.value &&
      studentSearchQuery.value !== `${selectedExistingStudent.value.firstName} ${selectedExistingStudent.value.lastName}`
    ) {
      assignForm.studentId = ''
    }
  }

  function closeSuggestionsDelayed() {
    setTimeout(() => {
      showSuggestions.value = false
    }, 150)
  }

  async function loadClasses(silent = false) {
    if (!silent) isLoadingClasses.value = true
    try {
      const res = await $fetch(`${config.public.apiBase}/api/teacher/classes`, {
        credentials: 'include'
      })
      classes.value = extractArray<SchoolClass>(res)
      if (assignForm.schoolClassId === NONE_VALUE && classes.value.length > 0) {
        assignForm.schoolClassId = classes.value[0].id
      }
      if (createForm.schoolClassId === NONE_VALUE && classes.value.length > 0) {
        createForm.schoolClassId = classes.value[0].id
      }
    } catch {
      if (!silent) {
        errorMessage.value = 'Seznam tříd a žáků se nepodařilo načíst.'
      }
    } finally {
      if (!silent) isLoadingClasses.value = false
    }
  }

  async function loadStudents(silent = false) {
    if (!silent) isLoadingStudents.value = true
    try {
      const res = await $fetch(`${config.public.apiBase}/api/teacher/students`, {
        credentials: 'include'
      })
      students.value = sortStudentsList(extractArray<StudentItem>(res))
    } catch {
      if (!silent) {
        errorMessage.value = 'Seznam tříd a žáků se nepodařilo načíst.'
      }
    } finally {
      if (!silent) isLoadingStudents.value = false
    }
  }

  async function loadCourses() {
    try {
      const res = await $fetch(`${config.public.apiBase}/api/teacher/courses`, {
        credentials: 'include'
      })
      courses.value = extractArray<CourseOption>(res)
      if (assignForm.courseId === NONE_VALUE && courses.value.length > 0) {
        assignForm.courseId = courses.value[0].id
      }
      if (createForm.courseId === NONE_VALUE && courses.value.length > 0) {
        createForm.courseId = courses.value[0].id
      }
    } catch {
      // kurzy nejsou kritické pro zobrazení přehledu
    }
  }

  async function createClass() {
    if (!newClass.name.trim()) {
      toast.add({
        title: 'Chyba',
        description: 'Vyplňte prosím název třídy.',
        color: 'error'
      })
      return
    }

    isSavingClass.value = true
    try {
      const created = await $fetch<SchoolClass>(`${config.public.apiBase}/api/teacher/classes`, {
        method: 'POST',
        body: {
          name: newClass.name.trim(),
          teacherName: newClass.teacherName.trim() || null,
          note: newClass.note.trim() || null,
          courseId: toNullableId(newClass.courseId)
        },
        credentials: 'include'
      })

      newClass.name = ''
      newClass.teacherName = ''
      newClass.note = ''
      newClass.courseId = NONE_VALUE

      if (created?.id) {
        classes.value = [...classes.value, created].sort((a, b) =>
          a.name.localeCompare(b.name, 'cs')
        )
        assignForm.schoolClassId = created.id
        createForm.schoolClassId = created.id
        selectedClassFilter.value = created.id
      }

      toast.add({
        title: 'Úspěch',
        description: 'Třída byla úspěšně vytvořena.',
        color: 'success'
      })

      await loadClasses(true)
    } catch (error: any) {
      toast.add({
        title: 'Chyba',
        description: getErrorMessage(error, 'Třídu se nepodařilo vytvořit.'),
        color: 'error'
      })
    } finally {
      isSavingClass.value = false
    }
  }

  function startEditClass(cls: SchoolClass) {
    editingClassId.value = cls.id
    editClassForm.name = cls.name
    editClassForm.teacherName = cls.teacherName || ''
    editClassForm.note = cls.note || ''
    editClassForm.courseId = cls.courseId || NONE_VALUE
  }

  function cancelEditClass() {
    editingClassId.value = null
  }

  async function saveEditClass(id: string) {
    if (!editClassForm.name.trim()) {
      toast.add({
        title: 'Chyba',
        description: 'Název třídy nesmí být prázdný.',
        color: 'error'
      })
      return
    }

    isSavingClass.value = true
    try {
      const updated = await $fetch<SchoolClass>(`${config.public.apiBase}/api/teacher/classes/${id}`, {
        method: 'PUT',
        body: {
          name: editClassForm.name.trim(),
          teacherName: editClassForm.teacherName.trim() || null,
          note: editClassForm.note.trim() || null,
          courseId: toNullableId(editClassForm.courseId)
        },
        credentials: 'include'
      })

      editingClassId.value = null
      classes.value = classes.value.map(c => (c.id === id ? { ...c, ...updated } : c))
      if (updated?.name) {
        students.value = students.value.map(s =>
          s.schoolClassId === id ? { ...s, schoolClassName: updated.name } : s
        )
      }

      toast.add({
        title: 'Úspěch',
        description: 'Třída byla úspěšně upravena.',
        color: 'success'
      })

      await Promise.all([loadClasses(true), loadStudents(true)])
    } catch (error: any) {
      toast.add({
        title: 'Chyba',
        description: getErrorMessage(error, 'Třídu se nepodařilo upravit.'),
        color: 'error'
      })
    } finally {
      isSavingClass.value = false
    }
  }

  async function deleteClass(cls: SchoolClass) {
    if (!confirm(`Opravdu chcete smazat třídu "${cls.name}"? Žáci zůstanou v seznamu bez přiřazené třídy.`)) {
      return
    }

    isSavingClass.value = true
    try {
      await $fetch(`${config.public.apiBase}/api/teacher/classes/${cls.id}`, {
        method: 'DELETE',
        credentials: 'include'
      })

      classes.value = classes.value.filter(c => c.id !== cls.id)
      students.value = students.value.map(s =>
        s.schoolClassId === cls.id ? { ...s, schoolClassId: null, schoolClassName: '' } : s
      )

      if (selectedClassFilter.value === cls.id) {
        selectedClassFilter.value = 'ALL'
      }
      if (assignForm.schoolClassId === cls.id) {
        assignForm.schoolClassId = classes.value[0]?.id || NONE_VALUE
      }
      if (createForm.schoolClassId === cls.id) {
        createForm.schoolClassId = classes.value[0]?.id || NONE_VALUE
      }
      if (editingClassId.value === cls.id) {
        editingClassId.value = null
      }

      toast.add({
        title: 'Úspěch',
        description: 'Třída byla úspěšně smazána.',
        color: 'success'
      })

      await Promise.all([loadClasses(true), loadStudents(true)])
    } catch (error: any) {
      toast.add({
        title: 'Chyba',
        description: getErrorMessage(error, 'Třídu se nepodařilo smazat.'),
        color: 'error'
      })
    } finally {
      isSavingClass.value = false
    }
  }

  async function assignExistingStudent() {
    if (!assignForm.studentId) {
      toast.add({
        title: 'Chyba',
        description: 'Vyberte prosím existujícího žáka ze seznamu našeptávače.',
        color: 'error'
      })
      return
    }

    isSavingStudent.value = true
    try {
      const updated = await $fetch<StudentItem>(`${config.public.apiBase}/api/teacher/students/${assignForm.studentId}/assign-class`, {
        method: 'PUT',
        body: {
          schoolClassId: toNullableId(assignForm.schoolClassId),
          courseId: toNullableId(assignForm.courseId),
          note: assignForm.note.trim() || null
        },
        credentials: 'include'
      })

      students.value = sortStudentsList(
        students.value.map(s => (s.id === updated.id ? { ...s, ...updated } : s))
      )

      selectedClassFilter.value = updated.schoolClassId || 'ALL'
      studentSearchQuery.value = ''
      assignForm.studentId = ''
      assignForm.note = ''

      toast.add({
        title: 'Úspěch',
        description: `Žák ${updated.firstName} ${updated.lastName} byl úspěšně přiřazen.`,
        color: 'success'
      })

      await Promise.all([loadClasses(true), loadStudents(true)])
    } catch (error: any) {
      toast.add({
        title: 'Chyba',
        description: getErrorMessage(error, 'Žáka se nepodařilo přiřadit do třídy.'),
        color: 'error'
      })
    } finally {
      isSavingStudent.value = false
    }
  }

  async function createNewStudent() {
    if (!createForm.firstName.trim() || !createForm.lastName.trim()) {
      toast.add({
        title: 'Chyba',
        description: 'Vyplňte prosím jméno i příjmení žáka.',
        color: 'error'
      })
      return
    }

    isSavingStudent.value = true
    try {
      const created = await $fetch<StudentItem>(`${config.public.apiBase}/api/teacher/students`, {
        method: 'POST',
        body: {
          firstName: createForm.firstName.trim(),
          lastName: createForm.lastName.trim(),
          dateOfBirth: createForm.dateOfBirth || null,
          phoneNumber: createForm.phoneNumber.trim() || null,
          guardianName: createForm.guardianName.trim() || null,
          guardianEmail: createForm.guardianEmail.trim() || null,
          guardianPhone: createForm.guardianPhone.trim() || null,
          danceRole: createForm.danceRole === NONE_VALUE ? null : createForm.danceRole,
          rotation: createForm.rotation,
          schoolClassId: toNullableId(createForm.schoolClassId),
          courseId: toNullableId(createForm.courseId),
          note: createForm.note.trim() || null
        },
        credentials: 'include'
      })

      students.value = sortStudentsList([
        ...students.value.filter(s => s.id !== created.id),
        created
      ])

      selectedClassFilter.value = created.schoolClassId || 'ALL'

      createForm.firstName = ''
      createForm.lastName = ''
      createForm.dateOfBirth = ''
      createForm.phoneNumber = ''
      createForm.guardianName = ''
      createForm.guardianEmail = ''
      createForm.guardianPhone = ''
      createForm.danceRole = NONE_VALUE
      createForm.rotation = true
      createForm.note = ''

      toast.add({
        title: 'Úspěch',
        description: `Nový žák ${created.firstName} ${created.lastName} byl úspěšně vytvořen.`,
        color: 'success'
      })

      await Promise.all([loadClasses(true), loadStudents(true)])
    } catch (error: any) {
      toast.add({
        title: 'Chyba',
        description: getErrorMessage(error, 'Nového žáka se nepodařilo vytvořit.'),
        color: 'error'
      })
    } finally {
      isSavingStudent.value = false
    }
  }

  function selectClassCard(cls: SchoolClass) {
    if (editingClassId.value === cls.id) return
    selectedClassFilter.value = cls.id
    assignForm.schoolClassId = cls.id
    createForm.schoolClassId = cls.id
  }

  onMounted(async () => {
    await Promise.all([loadClasses(), loadStudents(), loadCourses()])
  })
</script>

<template>
  <div>
    <AppNavbar />

    <main class="bg-muted/30">
      <div class="mx-auto min-h-[calc(100vh-5rem)] max-w-7xl px-6 py-10 space-y-8">
        <div>
          <h1 class="text-3xl font-semibold tracking-tight text-highlighted">
            Třídy a žáci
          </h1>
          <p class="mt-2 text-base text-muted">
            Správa tříd, přiřazování žáků a zakládání nových žáků
          </p>
        </div>

        <!-- 1. Přidat třídu -->
        <UCard>
          <template #header>
            <h2 class="text-lg font-semibold text-highlighted">
              Přidat třídu
            </h2>
          </template>

          <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
            <UFormField label="Název třídy*" required>
              <UInput v-model="newClass.name" placeholder="např. 8.C" class="w-full" />
            </UFormField>

            <UFormField label="Třídní učitel">
              <UInput v-model="newClass.teacherName" placeholder="např. Petr" class="w-full" />
            </UFormField>

            <UFormField label="Poznámka ke třídě">
              <UInput v-model="newClass.note" placeholder="např. 24 dětí" class="w-full" />
            </UFormField>
          </div>

          <template #footer>
            <UButton color="primary"
                     :loading="isSavingClass"
                     :disabled="isSavingClass"
                     @click="createClass">
              Přidat třídu
            </UButton>
          </template>
        </UCard>

        <!-- Přehled tříd -->
        <UCard>
          <template #header>
            <div class="flex flex-wrap items-center justify-between gap-2">
              <div>
                <h2 class="text-lg font-semibold text-highlighted">
                  Přehled tříd
                </h2>
                <p class="text-sm text-muted">
                  Kliknutím na třídu ji vyberete pro přiřazení žáka a filtr seznamu
                </p>
              </div>
              <UButton v-if="selectedClassFilter !== 'ALL'"
                       variant="ghost"
                       size="sm"
                       @click="selectedClassFilter = 'ALL'">
                Zobrazit všechny žáky
              </UButton>
            </div>
          </template>

          <div v-if="isLoadingClasses" class="py-6 text-sm text-muted">
            Načítání tříd…
          </div>

          <div v-else-if="classes.length === 0" class="py-6 text-sm text-muted">
            Zatím nejsou vytvořeny žádné třídy.
          </div>

          <div v-else class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
            <div v-for="cls in classes"
                 :key="cls.id"
                 @click="selectClassCard(cls)"
                 class="rounded-lg border p-4 transition cursor-pointer"
                 :class="selectedClassFilter === cls.id
                ? 'border-primary bg-primary/5'
                : 'border-default hover:border-primary/50'">
              <div v-if="editingClassId === cls.id" class="space-y-3" @click.stop>
                <UInput v-model="editClassForm.name" placeholder="Název třídy" size="sm" />
                <UInput v-model="editClassForm.teacherName" placeholder="Třídní učitel" size="sm" />
                <UInput v-model="editClassForm.note" placeholder="Poznámka" size="sm" />
                <div class="flex gap-2">
                  <UButton size="xs"
                           color="success"
                           :loading="isSavingClass"
                           @click="saveEditClass(cls.id)">
                    Uložit
                  </UButton>
                  <UButton size="xs"
                           color="neutral"
                           variant="soft"
                           @click="cancelEditClass">
                    Zrušit
                  </UButton>
                </div>
              </div>

              <div v-else class="flex items-start justify-between gap-2">
                <div class="space-y-1">
                  <div class="font-semibold text-highlighted">{{ cls.name }}</div>
                  <div v-if="cls.teacherName" class="text-xs text-muted">
                    Třídní: {{ cls.teacherName }}
                  </div>
                  <div v-if="cls.note" class="text-xs text-muted">
                    {{ cls.note }}
                  </div>
                  <div class="text-xs font-medium text-primary pt-1">
                    Počet žáků: {{ cls.studentCount ?? 0 }}
                  </div>
                </div>

                <div class="flex gap-1.5 shrink-0" @click.stop>
                  <UButton size="xs"
                           color="neutral"
                           variant="outline"
                           @click="startEditClass(cls)">
                    Upravit
                  </UButton>
                  <UButton size="xs"
                           color="error"
                           variant="outline"
                           @click="deleteClass(cls)">
                    Smazat
                  </UButton>
                </div>
              </div>
            </div>
          </div>
        </UCard>

        <!-- 2. Přiřadit existujícího žáka / Vytvořit nového žáka -->
        <UCard>
          <template #header>
            <div class="flex flex-wrap items-center justify-between gap-3">
              <h2 class="text-lg font-semibold text-highlighted">
                Žáci a zařazení do třídy
              </h2>

              <div class="flex gap-2">
                <UButton size="sm"
                         :color="studentMode === 'assign' ? 'primary' : 'neutral'"
                         :variant="studentMode === 'assign' ? 'solid' : 'outline'"
                         @click="studentMode = 'assign'">
                  Přiřadit existujícího žáka
                </UButton>
                <UButton size="sm"
                         :color="studentMode === 'create' ? 'primary' : 'neutral'"
                         :variant="studentMode === 'create' ? 'solid' : 'outline'"
                         @click="studentMode = 'create'">
                  Vytvořit nového žáka
                </UButton>
              </div>
            </div>
          </template>

          <div v-if="studentMode === 'assign'" class="space-y-4">
            <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
              <div class="relative lg:col-span-2">
                <UFormField label="Vybrat žáka (napište první písmeno nebo jméno)*" required>
                  <UInput v-model="studentSearchQuery"
                          placeholder="Začněte psát např. A, Adéla, Novák…"
                          autocomplete="off"
                          class="w-full"
                          @focus="showSuggestions = true"
                          @update:model-value="onSearchInput"
                          @blur="closeSuggestionsDelayed" />
                </UFormField>

                <div v-if="showSuggestions"
                     class="absolute z-20 mt-1 w-full max-h-60 overflow-y-auto rounded-lg border border-default bg-default shadow-lg">
                  <div v-if="matchingStudents.length === 0" class="px-3 py-2 text-sm text-muted">
                    Žádný žák neodpovídá „{{ studentSearchQuery }}“.
                  </div>
                  <button v-for="st in matchingStudents"
                          :key="st.id"
                          type="button"
                          @mousedown.prevent="selectSuggestion(st)"
                          class="w-full text-left px-3 py-2 text-sm hover:bg-muted/50 flex items-center justify-between border-b border-default last:border-b-0">
                    <span class="font-medium text-highlighted">
                      {{ st.firstName }} {{ st.lastName }}
                    </span>
                    <span class="text-xs text-muted">
                      {{ st.schoolClassName || 'Bez třídy' }}
                    </span>
                  </button>
                </div>
              </div>

              <UFormField label="Třída">
                <USelect v-model="assignForm.schoolClassId"
                         :items="classSelectItems"
                         label-key="label"
                         value-key="value"
                         class="w-full" />
              </UFormField>

              <UFormField label="Kurz">
                <USelect v-model="assignForm.courseId"
                         :items="courseSelectItems"
                         label-key="label"
                         value-key="value"
                         class="w-full" />
              </UFormField>
            </div>

            <UFormField label="Poznámka">
              <UInput v-model="assignForm.note" placeholder="např. přezůvky, alergie…" class="w-full" />
            </UFormField>
          </div>

          <div v-else class="grid grid-cols-1 md:grid-cols-3 gap-4">
            <UFormField label="Křestní jméno*" required>
              <UInput v-model="createForm.firstName" placeholder="např. Jan" class="w-full" />
            </UFormField>

            <UFormField label="Příjmení*" required>
              <UInput v-model="createForm.lastName" placeholder="např. Novák" class="w-full" />
            </UFormField>

            <UFormField label="Datum narození">
              <UInput v-model="createForm.dateOfBirth" type="date" class="w-full" />
            </UFormField>

            <UFormField label="Telefon žáka">
              <UInput v-model="createForm.phoneNumber" placeholder="+420 777 123 456" class="w-full" />
            </UFormField>

            <UFormField label="Jméno zákonného zástupce">
              <UInput v-model="createForm.guardianName" placeholder="např. Petr Novák" class="w-full" />
            </UFormField>

            <UFormField label="Telefon zákonného zástupce">
              <UInput v-model="createForm.guardianPhone" placeholder="+420 601 234 567" class="w-full" />
            </UFormField>

            <UFormField label="E-mail zákonného zástupce">
              <UInput v-model="createForm.guardianEmail" type="email" placeholder="rodic@example.cz" class="w-full" />
            </UFormField>

            <UFormField label="Taneční role">
              <USelect v-model="createForm.danceRole"
                       :items="roleOptions"
                       label-key="label"
                       value-key="value"
                       class="w-full" />
            </UFormField>

            <UFormField label="Třída">
              <USelect v-model="createForm.schoolClassId"
                       :items="classSelectItems"
                       label-key="label"
                       value-key="value"
                       class="w-full" />
            </UFormField>

            <UFormField label="Kurz">
              <USelect v-model="createForm.courseId"
                       :items="courseSelectItems"
                       label-key="label"
                       value-key="value"
                       class="w-full" />
            </UFormField>

            <UFormField label="Poznámka">
              <UInput v-model="createForm.note" placeholder="např. přezůvky, alergie…" class="w-full" />
            </UFormField>

            <div class="flex items-end pb-1">
              <UCheckbox v-model="createForm.rotation" label="Střídání partnerů v kurzu (Rotation)" />
            </div>
          </div>

          <template #footer>
            <UButton v-if="studentMode === 'assign'"
                     color="primary"
                     :loading="isSavingStudent"
                     :disabled="isSavingStudent || !assignForm.studentId"
                     @click="assignExistingStudent">
              Přiřadit žáka do třídy
            </UButton>

            <UButton v-else
                     color="primary"
                     :loading="isSavingStudent"
                     :disabled="isSavingStudent"
                     @click="createNewStudent">
              Vytvořit nového žáka
            </UButton>
          </template>
        </UCard>

        <!-- 3. Seznam žáků -->
        <UCard :ui="{ body: 'p-0 sm:p-0' }">
          <template #header>
            <div class="flex flex-wrap items-center justify-between gap-3">
              <h2 class="text-lg font-semibold text-highlighted">
                Seznam žáků ({{ filteredStudents.length }})
              </h2>

              <USelect v-model="selectedClassFilter"
                       :items="filterClassItems"
                       label-key="label"
                       value-key="value"
                       class="w-52" />
            </div>
          </template>

          <UTable v-if="!isLoadingStudents && !errorMessage"
                  :data="tableRows"
                  :columns="studentColumns"
                  class="w-full" />

          <div v-else class="px-6 py-10 text-sm text-muted">
            {{ errorMessage || 'Načítání seznamu žáků…' }}
          </div>
        </UCard>
      </div>
    </main>
  </div>
</template>
