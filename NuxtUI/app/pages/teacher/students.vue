<script setup lang="ts">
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

  const loadingClasses = ref(false)
  const loadingStudents = ref(false)
  const loadingCourses = ref(false)
  const savingClass = ref(false)
  const savingStudent = ref(false)
  const selectedClassFilter = ref<string>('ALL')
  const errorMessage = ref('')
  const successMessage = ref('')

  // Režim v sekci 2: 'assign' = přiřadit existujícího žáka, 'create' = vytvořit nového žáka
  const studentMode = ref<'assign' | 'create'>('assign')

  // Formulář: Nová třída
  const newClass = reactive({
    name: '',
    teacherName: '',
    note: '',
    courseId: ''
  })

  // Formulář: Editace třídy
  const editingClassId = ref<string | null>(null)
  const editClassForm = reactive({
    name: '',
    teacherName: '',
    note: '',
    courseId: ''
  })

  // Formulář A: Vyhledání a přiřazení existujícího žáka do třídy
  const studentSearchQuery = ref('')
  const showSuggestions = ref(false)
  const assignForm = reactive({
    studentId: '',
    schoolClassId: '',
    courseId: '',
    note: ''
  })

  // Formulář B: Vytvoření úplně nového žáka se všemi údaji
  const createForm = reactive({
    firstName: '',
    lastName: '',
    dateOfBirth: '',
    phoneNumber: '',
    guardianName: '',
    guardianEmail: '',
    guardianPhone: '',
    danceRole: '',
    rotation: true,
    schoolClassId: '',
    courseId: '',
    note: ''
  })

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

  function selectSuggestion(st: StudentItem) {
    assignForm.studentId = st.id
    studentSearchQuery.value = `${st.firstName} ${st.lastName}`
    if (st.schoolClassId) {
      assignForm.schoolClassId = st.schoolClassId
    } else if (!assignForm.schoolClassId && classes.value.length > 0) {
      assignForm.schoolClassId = classes.value[0].id
    }
    if (st.courseId) {
      assignForm.courseId = st.courseId
    }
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
    if (!silent) loadingClasses.value = true
    try {
      const res = await $fetch('/api/teacher/classes')
      classes.value = extractArray<SchoolClass>(res)
      if (!assignForm.schoolClassId && classes.value.length > 0) {
        assignForm.schoolClassId = classes.value[0].id
      }
      if (!createForm.schoolClassId && classes.value.length > 0) {
        createForm.schoolClassId = classes.value[0].id
      }
    } catch (err: any) {
      console.error('Chyba při načítání tříd:', err)
      errorMessage.value = err?.data?.message || err?.message || 'Nepodařilo se načíst přehled tříd.'
    } finally {
      if (!silent) loadingClasses.value = false
    }
  }

  async function loadStudents(silent = false) {
    if (!silent) loadingStudents.value = true
    try {
      const res = await $fetch('/api/teacher/students')
      students.value = sortStudentsList(extractArray<StudentItem>(res))
    } catch (err: any) {
      console.error('Chyba při načítání žáků:', err)
      errorMessage.value = err?.data?.message || err?.message || 'Nepodařilo se načíst seznam žáků.'
    } finally {
      if (!silent) loadingStudents.value = false
    }
  }

  async function loadCourses(silent = false) {
    if (!silent) loadingCourses.value = true
    try {
      const res = await $fetch('/api/teacher/courses')
      courses.value = extractArray<CourseOption>(res)
      if (!assignForm.courseId && courses.value.length > 0) {
        assignForm.courseId = courses.value[0].id
      }
      if (!createForm.courseId && courses.value.length > 0) {
        createForm.courseId = courses.value[0].id
      }
    } catch (err: any) {
      console.error('Chyba při načítání kurzů:', err)
    } finally {
      if (!silent) loadingCourses.value = false
    }
  }

  async function createClass() {
    errorMessage.value = ''
    successMessage.value = ''
    if (!newClass.name.trim()) {
      errorMessage.value = 'Vyplňte prosím název třídy.'
      return
    }

    savingClass.value = true
    try {
      const created = await $fetch<SchoolClass>('/api/teacher/classes', {
        method: 'POST',
        body: {
          name: newClass.name.trim(),
          teacherName: newClass.teacherName.trim() || null,
          note: newClass.note.trim() || null,
          courseId: newClass.courseId || null
        }
      })

      newClass.name = ''
      newClass.teacherName = ''
      newClass.note = ''
      newClass.courseId = ''
      successMessage.value = 'Třída byla úspěšně vytvořena.'

      if (created?.id) {
        classes.value = [...classes.value, created].sort((a, b) =>
          a.name.localeCompare(b.name, 'cs')
        )
        assignForm.schoolClassId = created.id
        createForm.schoolClassId = created.id
        selectedClassFilter.value = created.id
      }

      await loadClasses(true)
    } catch (err: any) {
      errorMessage.value = err?.data?.message || err?.message || 'Nepodařilo se vytvořit třídu.'
    } finally {
      savingClass.value = false
    }
  }

  function startEditClass(cls: SchoolClass) {
    errorMessage.value = ''
    successMessage.value = ''
    editingClassId.value = cls.id
    editClassForm.name = cls.name
    editClassForm.teacherName = cls.teacherName || ''
    editClassForm.note = cls.note || ''
    editClassForm.courseId = cls.courseId || ''
  }

  function cancelEditClass() {
    editingClassId.value = null
  }

  async function saveEditClass(id: string) {
    errorMessage.value = ''
    successMessage.value = ''
    if (!editClassForm.name.trim()) {
      errorMessage.value = 'Název třídy nesmí být prázdný.'
      return
    }

    savingClass.value = true
    try {
      const updated = await $fetch<SchoolClass>(`/api/teacher/classes/${id}`, {
        method: 'PUT',
        body: {
          name: editClassForm.name.trim(),
          teacherName: editClassForm.teacherName.trim() || null,
          note: editClassForm.note.trim() || null,
          courseId: editClassForm.courseId || null
        }
      })
      editingClassId.value = null
      successMessage.value = 'Třída byla upravena.'

      classes.value = classes.value.map(c => (c.id === id ? { ...c, ...updated } : c))
      if (updated?.name) {
        students.value = students.value.map(s =>
          s.schoolClassId === id ? { ...s, schoolClassName: updated.name } : s
        )
      }

      await Promise.all([loadClasses(true), loadStudents(true)])
    } catch (err: any) {
      errorMessage.value = err?.data?.message || err?.message || 'Nepodařilo se upravit třídu.'
    } finally {
      savingClass.value = false
    }
  }

  async function deleteClass(cls: SchoolClass) {
    errorMessage.value = ''
    successMessage.value = ''
    if (!confirm(`Opravdu chcete smazat třídu "${cls.name}"? Žáci zůstanou v seznamu bez přiřazené třídy.`)) {
      return
    }

    savingClass.value = true
    try {
      await $fetch(`/api/teacher/classes/${cls.id}`, {
        method: 'DELETE'
      })

      classes.value = classes.value.filter(c => c.id !== cls.id)
      students.value = students.value.map(s =>
        s.schoolClassId === cls.id ? { ...s, schoolClassId: null, schoolClassName: '' } : s
      )

      if (selectedClassFilter.value === cls.id) {
        selectedClassFilter.value = 'ALL'
      }
      if (assignForm.schoolClassId === cls.id) {
        assignForm.schoolClassId = classes.value[0]?.id || ''
      }
      if (createForm.schoolClassId === cls.id) {
        createForm.schoolClassId = classes.value[0]?.id || ''
      }
      if (editingClassId.value === cls.id) {
        editingClassId.value = null
      }
      successMessage.value = 'Třída byla smazána.'

      await Promise.all([loadClasses(true), loadStudents(true)])
    } catch (err: any) {
      errorMessage.value = err?.data?.message || err?.message || 'Nepodařilo se smazat třídu.'
    } finally {
      savingClass.value = false
    }
  }

  async function assignExistingStudent() {
    errorMessage.value = ''
    successMessage.value = ''

    if (!assignForm.studentId) {
      errorMessage.value = 'Vyberte prosím existujícího žáka ze seznamu našeptávače.'
      return
    }

    savingStudent.value = true
    try {
      const updated = await $fetch<StudentItem>(`/api/teacher/students/${assignForm.studentId}/assign-class`, {
        method: 'PUT',
        body: {
          schoolClassId: assignForm.schoolClassId || null,
          courseId: assignForm.courseId || null,
          note: assignForm.note.trim() || null
        }
      })

      students.value = sortStudentsList(
        students.value.map(s => (s.id === updated.id ? { ...s, ...updated } : s))
      )

      if (updated.schoolClassId) {
        selectedClassFilter.value = updated.schoolClassId
      } else {
        selectedClassFilter.value = 'ALL'
      }

      successMessage.value = `Žák ${updated.firstName} ${updated.lastName} byl přiřazen do třídy ${updated.schoolClassName || 'bez třídy'}.`
      studentSearchQuery.value = ''
      assignForm.studentId = ''
      assignForm.note = ''

      await Promise.all([loadClasses(true), loadStudents(true)])
    } catch (err: any) {
      console.error('Chyba při přiřazování třídy:', err)
      errorMessage.value = err?.data?.message || err?.message || 'Nepodařilo se přiřadit žáka do třídy.'
    } finally {
      savingStudent.value = false
    }
  }

  async function createNewStudent() {
    errorMessage.value = ''
    successMessage.value = ''

    if (!createForm.firstName.trim()) {
      errorMessage.value = 'Vyplňte prosím křestní jméno žáka.'
      return
    }
    if (!createForm.lastName.trim()) {
      errorMessage.value = 'Vyplňte prosím příjmení žáka.'
      return
    }
    if (!createForm.courseId) {
      errorMessage.value = 'Vyberte prosím kurz.'
      return
    }

    savingStudent.value = true
    try {
      const created = await $fetch<StudentItem>('/api/teacher/students', {
        method: 'POST',
        body: {
          firstName: createForm.firstName.trim(),
          lastName: createForm.lastName.trim(),
          dateOfBirth: createForm.dateOfBirth || null,
          phoneNumber: createForm.phoneNumber.trim() || null,
          guardianName: createForm.guardianName.trim() || null,
          guardianEmail: createForm.guardianEmail.trim() || null,
          guardianPhone: createForm.guardianPhone.trim() || null,
          danceRole: createForm.danceRole || null,
          rotation: createForm.rotation,
          schoolClassId: createForm.schoolClassId || null,
          courseId: createForm.courseId,
          note: createForm.note.trim() || null
        }
      })

      students.value = sortStudentsList([
        ...students.value.filter(s => s.id !== created.id),
        created
      ])

      if (created.schoolClassId) {
        selectedClassFilter.value = created.schoolClassId
      } else {
        selectedClassFilter.value = 'ALL'
      }

      createForm.firstName = ''
      createForm.lastName = ''
      createForm.dateOfBirth = ''
      createForm.phoneNumber = ''
      createForm.guardianName = ''
      createForm.guardianEmail = ''
      createForm.guardianPhone = ''
      createForm.danceRole = ''
      createForm.rotation = true
      createForm.note = ''

      successMessage.value = `Nový žák ${created.firstName} ${created.lastName} byl úspěšně vytvořen.`

      await Promise.all([loadStudents(true), loadClasses(true)])
    } catch (err: any) {
      console.error('Chyba při vytváření žáka:', err)
      errorMessage.value = err?.data?.message || err?.message || 'Nepodařilo se vytvořit nového žáka.'
    } finally {
      savingStudent.value = false
    }
  }

  function selectClassCard(cls: SchoolClass) {
    if (editingClassId.value === cls.id) return
    selectedClassFilter.value = cls.id
    assignForm.schoolClassId = cls.id
    createForm.schoolClassId = cls.id
  }

  const filteredStudents = computed(() => {
    if (selectedClassFilter.value === 'ALL') {
      return students.value
    }
    if (selectedClassFilter.value === 'UNASSIGNED') {
      return students.value.filter(s => !s.schoolClassId)
    }
    return students.value.filter(s => s.schoolClassId === selectedClassFilter.value)
  })

  onMounted(async () => {
    await Promise.all([loadClasses(), loadStudents(), loadCourses()])
  })
</script>

<template>
  <div class="max-w-6xl mx-auto p-6 space-y-6">
    <div>
      <h1 class="text-2xl font-bold">Správa tříd a žáků</h1>
      <p class="text-sm text-gray-500">Přehled tříd, přiřazování existujících žáků do tříd i zakládání nových žáků</p>
    </div>

    <div v-if="errorMessage"
         role="alert"
         class="p-3 rounded-lg bg-red-50 text-red-700 border border-red-200 text-sm font-medium">
      {{ errorMessage }}
    </div>

    <div v-if="successMessage"
         role="status"
         class="p-3 rounded-lg bg-green-50 text-green-700 border border-green-200 text-sm font-medium">
      {{ successMessage }}
    </div>

    <!-- 1. Přidat třídu -->
    <section class="p-5 bg-white rounded-xl border border-gray-200 space-y-4">
      <h2 class="text-lg font-semibold">1. Přidat třídu</h2>
      <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
        <div>
          <label class="block text-sm font-medium mb-1">Název třídy*</label>
          <input v-model="newClass.name"
                 type="text"
                 placeholder="např. 8.C"
                 class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
        </div>
        <div>
          <label class="block text-sm font-medium mb-1">Třídní učitel (volitelné)</label>
          <input v-model="newClass.teacherName"
                 type="text"
                 placeholder="např. Petr"
                 class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
        </div>
        <div>
          <label class="block text-sm font-medium mb-1">Poznámka ke třídě (volitelné)</label>
          <input v-model="newClass.note"
                 type="text"
                 placeholder="např. 24 dětí"
                 class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
        </div>
      </div>
      <div>
        <button type="button"
                :disabled="savingClass"
                @click="createClass"
                class="px-4 py-2 rounded-lg bg-orange-600 text-white text-sm font-medium hover:bg-orange-700 disabled:opacity-50">
          {{ savingClass ? 'Ukládám…' : 'Přidat třídu' }}
        </button>
      </div>
    </section>

    <!-- Přehled tříd -->
    <section class="p-5 bg-white rounded-xl border border-gray-200 space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h2 class="text-lg font-semibold">Přehled tříd</h2>
          <p class="text-sm text-gray-500">Kliknutím na třídu ji vyberete pro přiřazení žáka i filtr seznamu</p>
        </div>
        <button v-if="selectedClassFilter !== 'ALL'"
                type="button"
                @click="selectedClassFilter = 'ALL'"
                class="text-sm text-orange-600 hover:underline">
          Zrušit filtr třídy (zobrazit všechny)
        </button>
      </div>

      <p v-if="loadingClasses" class="text-sm text-gray-500">Načítání tříd…</p>
      <p v-else-if="classes.length === 0" class="text-sm text-gray-500">Zatím nejsou vytvořeny žádné třídy.</p>

      <div v-else class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
        <div v-for="cls in classes"
             :key="cls.id"
             @click="selectClassCard(cls)"
             class="p-4 rounded-xl border transition cursor-pointer"
             :class="selectedClassFilter === cls.id
            ? 'border-orange-500 bg-orange-50/50'
            : 'border-gray-200 hover:border-gray-400'">
          <div v-if="editingClassId === cls.id" class="space-y-2" @click.stop>
            <input v-model="editClassForm.name"
                   type="text"
                   placeholder="Název třídy"
                   class="w-full border border-gray-300 rounded px-2.5 py-1.5 text-sm" />
            <input v-model="editClassForm.teacherName"
                   type="text"
                   placeholder="Třídní učitel"
                   class="w-full border border-gray-300 rounded px-2.5 py-1.5 text-sm" />
            <input v-model="editClassForm.note"
                   type="text"
                   placeholder="Poznámka"
                   class="w-full border border-gray-300 rounded px-2.5 py-1.5 text-sm" />
            <div class="flex gap-2 pt-1">
              <button type="button"
                      :disabled="savingClass"
                      @click="saveEditClass(cls.id)"
                      class="px-3 py-1 rounded bg-green-600 text-white text-xs font-medium hover:bg-green-700 disabled:opacity-50">
                Uložit
              </button>
              <button type="button"
                      @click="cancelEditClass"
                      class="px-3 py-1 rounded bg-gray-200 text-gray-800 text-xs font-medium hover:bg-gray-300">
                Zrušit
              </button>
            </div>
          </div>

          <div v-else class="flex items-start justify-between gap-2">
            <div>
              <div class="font-semibold text-base">{{ cls.name }}</div>
              <div v-if="cls.teacherName" class="text-xs text-gray-600 mt-0.5">
                Třídní učitel: {{ cls.teacherName }}
              </div>
              <div v-if="cls.note" class="text-xs text-gray-500 mt-0.5">
                {{ cls.note }}
              </div>
              <div class="text-xs font-medium text-orange-700 mt-1.5">
                Počet žáků: {{ cls.studentCount ?? 0 }}
              </div>
            </div>
            <div class="flex gap-1.5 shrink-0" @click.stop>
              <button type="button"
                      @click="startEditClass(cls)"
                      class="px-2.5 py-1 text-xs border border-gray-300 rounded hover:bg-gray-100">
                Upravit
              </button>
              <button type="button"
                      @click="deleteClass(cls)"
                      class="px-2.5 py-1 text-xs border border-red-200 text-red-600 rounded hover:bg-red-50">
                Smazat
              </button>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- 2. Žáci: Přiřadit existujícího žáka / Vytvořit nového žáka -->
    <section class="p-5 bg-white rounded-xl border border-gray-200 space-y-5">
      <div class="flex flex-wrap items-center justify-between gap-3 border-b border-gray-100 pb-3">
        <h2 class="text-lg font-semibold">2. Žáci a zařazení do třídy</h2>

        <div class="inline-flex rounded-lg border border-gray-200 p-1 bg-gray-50">
          <button type="button"
                  @click="studentMode = 'assign'"
                  class="px-3 py-1.5 text-sm font-medium rounded-md transition"
                  :class="studentMode === 'assign'
              ? 'bg-orange-600 text-white shadow-sm'
              : 'text-gray-700 hover:text-gray-900'">
            Přiřadit existujícího žáka do třídy
          </button>
          <button type="button"
                  @click="studentMode = 'create'"
                  class="px-3 py-1.5 text-sm font-medium rounded-md transition"
                  :class="studentMode === 'create'
              ? 'bg-orange-600 text-white shadow-sm'
              : 'text-gray-700 hover:text-gray-900'">
            + Vytvořit nového žáka
          </button>
        </div>
      </div>

      <!-- REŽIM A: Vyhledání existujícího žáka s našeptáváním podle písmen -->
      <div v-if="studentMode === 'assign'" class="space-y-4">
        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
          <div class="relative lg:col-span-2">
            <label class="block text-sm font-medium mb-1">Vybrat žáka (napište první písmeno nebo jméno)*</label>
            <input v-model="studentSearchQuery"
                   type="text"
                   autocomplete="off"
                   placeholder="Začněte psát např. A, Adéla, Novák…"
                   @focus="showSuggestions = true"
                   @input="onSearchInput"
                   @blur="closeSuggestionsDelayed"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />

            <!-- Dropdown našeptávače -->
            <div v-if="showSuggestions"
                 class="absolute z-20 mt-1 w-full max-h-64 overflow-y-auto rounded-lg border border-gray-200 bg-white shadow-lg">
              <div v-if="matchingStudents.length === 0" class="px-3 py-2.5 text-sm text-gray-500">
                Žádný žák neodpovídá hledání „{{ studentSearchQuery }}“.
              </div>
              <button v-for="st in matchingStudents"
                      :key="st.id"
                      type="button"
                      @mousedown.prevent="selectSuggestion(st)"
                      class="w-full text-left px-3 py-2 text-sm hover:bg-orange-50 flex items-center justify-between border-b border-gray-100 last:border-b-0">
                <div>
                  <span class="font-medium">{{ st.firstName }} {{ st.lastName }}</span>
                  <span v-if="st.dateOfBirth" class="text-xs text-gray-400 ml-2">({{ st.dateOfBirth }})</span>
                </div>
                <span class="text-xs px-2 py-0.5 rounded-full"
                      :class="st.schoolClassName ? 'bg-orange-100 text-orange-800' : 'bg-gray-100 text-gray-600'">
                  {{ st.schoolClassName || 'Bez třídy' }}
                </span>
              </button>
            </div>
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Cílová třída*</label>
            <select v-model="assignForm.schoolClassId"
                    class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm bg-white">
              <option value="">-- Odebrat ze třídy (Bez třídy) --</option>
              <option v-for="cls in classes" :key="cls.id" :value="cls.id">
                {{ cls.name }}{{ cls.teacherName ? ` (${cls.teacherName})` : '' }}
              </option>
            </select>
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Kurz</label>
            <select v-model="assignForm.courseId"
                    class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm bg-white">
              <option v-for="course in courses" :key="course.id" :value="course.id">
                {{ course.name }}
              </option>
            </select>
          </div>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 gap-4 items-end">
          <div>
            <label class="block text-sm font-medium mb-1">Poznámka k žákovi (volitelné)</label>
            <input v-model="assignForm.note"
                   type="text"
                   placeholder="např. přezůvky, alergie…"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div class="flex items-center gap-3">
            <button type="button"
                    :disabled="savingStudent || !assignForm.studentId"
                    @click="assignExistingStudent"
                    class="px-4 py-2 rounded-lg bg-orange-600 text-white text-sm font-medium hover:bg-orange-700 disabled:opacity-50">
              {{ savingStudent ? 'Ukládám…' : 'Přiřadit žáka do třídy' }}
            </button>
            <span v-if="selectedExistingStudent" class="text-xs text-gray-600">
              Vybrán: <strong>{{ selectedExistingStudent.firstName }} {{ selectedExistingStudent.lastName }}</strong>
            </span>
          </div>
        </div>
      </div>

      <!-- REŽIM B: Vytvoření nového žáka se všemi údaji -->
      <div v-else class="space-y-4">
        <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
          <div>
            <label class="block text-sm font-medium mb-1">Křestní jméno*</label>
            <input v-model="createForm.firstName"
                   type="text"
                   placeholder="např. Jan"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Příjmení*</label>
            <input v-model="createForm.lastName"
                   type="text"
                   placeholder="např. Novák"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Datum narození</label>
            <input v-model="createForm.dateOfBirth"
                   type="date"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Telefon žáka</label>
            <input v-model="createForm.phoneNumber"
                   type="text"
                   placeholder="+420 777 123 456"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Jméno zákonného zástupce</label>
            <input v-model="createForm.guardianName"
                   type="text"
                   placeholder="např. Petr Novák"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Telefon zákonného zástupce</label>
            <input v-model="createForm.guardianPhone"
                   type="text"
                   placeholder="+420 601 234 567"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">E-mail zákonného zástupce</label>
            <input v-model="createForm.guardianEmail"
                   type="email"
                   placeholder="rodic@example.cz"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Taneční role</label>
            <select v-model="createForm.danceRole"
                    class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm bg-white">
              <option value="">-- Nevybráno --</option>
              <option value="Leader">Leader (partner)</option>
              <option value="Follower">Follower (partnerka)</option>
            </select>
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Třída</label>
            <select v-model="createForm.schoolClassId"
                    class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm bg-white">
              <option value="">-- Bez třídy --</option>
              <option v-for="cls in classes" :key="cls.id" :value="cls.id">
                {{ cls.name }}{{ cls.teacherName ? ` (${cls.teacherName})` : '' }}
              </option>
            </select>
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Kurz*</label>
            <select v-model="createForm.courseId"
                    :disabled="loadingCourses || courses.length === 0"
                    class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm bg-white">
              <option v-if="courses.length === 0" value="">Žádné kurzy k dispozici</option>
              <option v-for="course in courses" :key="course.id" :value="course.id">
                {{ course.name }}
              </option>
            </select>
          </div>

          <div>
            <label class="block text-sm font-medium mb-1">Poznámka</label>
            <input v-model="createForm.note"
                   type="text"
                   placeholder="např. přezůvky, alergie…"
                   class="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm" />
          </div>

          <div class="flex items-center pt-6">
            <label class="inline-flex items-center gap-2 text-sm cursor-pointer">
              <input v-model="createForm.rotation" type="checkbox" class="rounded border-gray-300" />
              <span>Střídání partnerů v kurzu (Rotation)</span>
            </label>
          </div>
        </div>

        <div>
          <button type="button"
                  :disabled="savingStudent"
                  @click="createNewStudent"
                  class="px-4 py-2 rounded-lg bg-orange-600 text-white text-sm font-medium hover:bg-orange-700 disabled:opacity-50">
            {{ savingStudent ? 'Ukládám…' : 'Vytvořit nového žáka' }}
          </button>
        </div>
      </div>
    </section>

    <!-- 3. Seznam žáků -->
    <section class="p-5 bg-white rounded-xl border border-gray-200 space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 class="text-lg font-semibold">Seznam žáků ({{ filteredStudents.length }})</h2>

        <div class="flex items-center gap-2">
          <label for="class-filter-select" class="text-sm text-gray-600">Filtr třídy:</label>
          <select id="class-filter-select"
                  v-model="selectedClassFilter"
                  class="border border-gray-300 rounded-lg px-3 py-1.5 text-sm bg-white">
            <option value="ALL">Všechny třídy</option>
            <option value="UNASSIGNED">Bez třídy</option>
            <option v-for="cls in classes" :key="cls.id" :value="cls.id">
              {{ cls.name }}
            </option>
          </select>
        </div>
      </div>

      <p v-if="loadingStudents" class="text-sm text-gray-500">Načítání seznamu žáků…</p>
      <p v-else-if="filteredStudents.length === 0" class="text-sm text-gray-500">
        Pro vybraný filtr zatím nejsou žádní žáci.
      </p>

      <div v-else class="overflow-x-auto">
        <table class="w-full text-sm text-left border-collapse">
          <thead>
            <tr class="border-b border-gray-200 text-gray-500">
              <th class="py-2.5 pr-4">Jméno a příjmení</th>
              <th class="py-2.5 pr-4">Třída</th>
              <th class="py-2.5 pr-4">Kurz</th>
              <th class="py-2.5 pr-4">Role</th>
              <th class="py-2.5 pr-4">Zákonný zástupce / Tel.</th>
              <th class="py-2.5 pr-4">E-mail</th>
              <th class="py-2.5">Poznámka</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="st in filteredStudents"
                :key="st.id"
                class="border-b border-gray-100 last:border-b-0">
              <td class="py-2.5 pr-4 font-medium">{{ st.firstName }} {{ st.lastName }}</td>
              <td class="py-2.5 pr-4">{{ st.schoolClassName || '—' }}</td>
              <td class="py-2.5 pr-4">{{ st.courseName || '—' }}</td>
              <td class="py-2.5 pr-4">{{ st.danceRole || '—' }}</td>
              <td class="py-2.5 pr-4">
                <span v-if="st.guardianName">{{ st.guardianName }}: </span>
                <span>{{ st.guardianPhone || st.phoneNumber || '—' }}</span>
              </td>
              <td class="py-2.5 pr-4">{{ st.guardianEmail || '—' }}</td>
              <td class="py-2.5">{{ st.note || '—' }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </div>
</template>
