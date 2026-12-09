<script setup lang="ts">
definePageMeta({
  middleware: 'admin'
})

type CourseRow = {
  id: string
  name: string
  courseType: string
  capacity: number
  level: number
  startDate: string
  endDate: string
  instructorIds: string[]
  instructors: string[]
}

type InstructorOption = {
    id: string
    name: string
  }

const courses = ref<CourseRow[]>([])
const isLoading = ref(true)
const errorMessage = ref('')
const route = useRoute()
const toast = useToast()

const instructors = ref<InstructorOption[]>([])
const selectedInstructorId = ref<string>('ALL')
const searchQuery = ref('')

function formatDate(date: string) {
  const parts = date.split('-')
  if (parts.length !== 3) return date

  const year = Number(parts[0] ?? NaN)
  const month = Number(parts[1] ?? NaN)
  const day = Number(parts[2] ?? NaN)

  if ([year, month, day].some(Number.isNaN)) return date

  return new Intl.DateTimeFormat('cs-CZ').format(new Date(year, month - 1, day))
}

const columns = [
  { accessorKey: 'name', header: 'Název kurzu' },
  { accessorKey: 'courseType', header: 'Typ kurzu' },
  { accessorKey: 'instructors', header: 'Lektoři' },
  { accessorKey: 'period', header: 'Období kurzu' },
  { accessorKey: 'capacity', header: 'Kapacita' },
  { accessorKey: 'level', header: 'Úroveň' }
]

  const instructorOptions = computed(() => [
    { label: 'Všichni lektoři', value: 'ALL' },
    ...instructors.value.map(i => ({ label: i.name, value: i.id }))
  ])

  const filteredCourses = computed(() => {
    return courses.value.filter(course => {
      if (selectedInstructorId.value !== 'ALL' && !course.instructorIds.includes(selectedInstructorId.value)) {
        return false
      }
      if (searchQuery.value.trim() && !course.name.toLowerCase().includes(searchQuery.value.trim().toLowerCase())) {
        return false
      }
      return true
    })
  })

function handleRowSelect(rowOrEvent: { original?: CourseRow; id?: string } | Event, selectedRow?: { original?: CourseRow; id?: string }) {
  const row = selectedRow ?? (rowOrEvent instanceof Event ? undefined : rowOrEvent)
  const id = row?.original?.id ?? row?.id

  if (id) {
    navigateTo(`/admin/courses/${id}`)
  }
}

  onMounted(async () => {
    if (route.query.created === '1') {
      toast.add({
        title: 'Úspěch',
        description: 'Kurz byl úspěšně vytvořen.',
        color: 'success'
      })

      await navigateTo('/admin/courses', { replace: true })
    }

    try {
      const [coursesData, usersData] = await Promise.all([
        $fetch<CourseRow[]>('/api/admin/courses', { credentials: 'include' }),
        $fetch<{ id: string; name: string; role: string }[]>('/api/admin/users', { credentials: 'include' })
      ])

      courses.value = coursesData
      instructors.value = usersData
        .filter(u => u.role === 'Instructor')
        .sort((a, b) => a.name.localeCompare(b.name, 'cs-CZ'))
    } catch {
      errorMessage.value = 'Seznam kurzů se nepodařilo načíst.'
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
        <AdminBreadcrumbs />

        <div class="mb-8 flex items-center justify-between">
          <div>
            <h1 class="text-3xl font-semibold tracking-tight text-highlighted">
              Plánování kurzů
            </h1>
            <p class="mt-2 text-base text-muted">
              Správa kurzů, termínů a sálů
            </p>
          </div>
          <div class="flex gap-3">
            <NuxtLink to="/admin/dance">
              <UButton label="Správa tanců" color="primary" :ui="{ base: 'cursor-pointer' }" />
            </NuxtLink>
            <NuxtLink to="/admin/rooms">
              <UButton label="Správa sálů" color="primary" :ui="{ base: 'cursor-pointer' }" />
            </NuxtLink>
            <NuxtLink to="/admin/courses/add">
              <UButton label="Přidat nový kurz" color="primary" :ui="{ base: 'cursor-pointer' }" />
            </NuxtLink>
          </div>
        </div>

          <UCard :ui="{ body: 'p-0 sm:p-0' }">
            <template #header>
              <h2 class="text-lg font-semibold text-highlighted">
                Seznam kurzů
              </h2>
              <div class="flex flex-wrap items-center gap-3">
                <UInput v-model="searchQuery"
                        icon="i-lucide-search"
                        placeholder="Hledat kurz…"
                        size="sm"
                        class="w-48 sm:w-56" />

                <USelect v-model="selectedInstructorId"
                         :items="instructorOptions"
                         label-key="label"
                         value-key="value"
                         size="sm"
                         class="w-56 sm:w-64" />

                <UButton v-if="selectedInstructorId !== 'ALL' || searchQuery"
                         size="sm"
                         color="neutral"
                         variant="ghost"
                         icon="i-lucide-x"
                         :ui="{ base: 'cursor-pointer' }"
                         @click="selectedInstructorId = 'ALL'; searchQuery = ''">
                  Zrušit filtr
                </UButton>
              </div>
            </template>

            <UTable v-if="!isLoading && !errorMessage"
                    :data="filteredCourses"
                    :columns="columns"
                    @select="handleRowSelect"
                    class="w-full"
                    :ui="{ th: 'cursor-default hover:bg-transparent', tr: 'cursor-pointer', tbody: '[&>tr]:hover:bg-elevated/50' }">
              <template #courseType-cell="{ row }">
                {{ row.original.courseType === 'school' ? 'Školní kurz' : 'Běžný kurz' }}
              </template>
              <template #capacity-cell="{ row }">
                {{ row.original.capacity }} míst
              </template>
              <template #period-cell="{ row }">
                {{ formatDate(row.original.startDate) }} – {{ formatDate(row.original.endDate) }}
              </template>
              <template #level-cell="{ row }">
                Úroveň {{ row.original.level }}
              </template>
            </UTable>

            <div v-else class="px-6 py-10 text-sm text-muted">
              {{ errorMessage || 'Načítání kurzů…' }}
            </div>
          </UCard>
        </div>
    </main>
  </div>
</template>
