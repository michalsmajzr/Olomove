<script setup lang="ts">
  definePageMeta({
    middleware: 'teacher'
  })

  const config = useRuntimeConfig()

  type TeacherCourseSession = {
    id: string
    weekday: string | number
    startsAt: string
    endsAt: string
    room: string | null
  }

  type TeacherCourseItem = {
    id: string
    name: string
    description?: string | null
    courseType?: string | null
    level?: string | null
    startDate: string
    endDate: string
    capacity: number
    enrolledStudentsCount?: number
    sessions?: TeacherCourseSession[]
  }

  type StudentOverviewItem = {
    id: string
    firstName: string
    lastName: string
    className?: string | null
    courseId?: string | null
    courseName?: string | null
  }

  const courses = ref<TeacherCourseItem[]>([])
  const students = ref<StudentOverviewItem[]>([])
  const selectedDay = ref<string>('Vše')
  const isLoading = ref(true)
  const errorMessage = ref('')

  const dayOptions = [
    { label: 'Všechny dny', value: 'Vše' },
    { label: 'Pondělí', value: 'Monday' },
    { label: 'Úterý', value: 'Tuesday' },
    { label: 'Středa', value: 'Wednesday' },
    { label: 'Čtvrtek', value: 'Thursday' },
    { label: 'Pátek', value: 'Friday' }
  ]

  const weekdayLabels: Record<string, string> = {
    Monday: 'Pondělí',
    Tuesday: 'Úterý',
    Wednesday: 'Středa',
    Thursday: 'Čtvrtek',
    Friday: 'Pátek',
    Saturday: 'Sobota',
    Sunday: 'Neděle',
    '1': 'Pondělí',
    '2': 'Úterý',
    '3': 'Středa',
    '4': 'Čtvrtek',
    '5': 'Pátek',
    '6': 'Sobota',
    '0': 'Neděle'
  }

  function formatWeekday(day: string | number) {
    return weekdayLabels[String(day)] ?? String(day)
  }

  const filteredCourses = computed(() => {
    if (selectedDay.value === 'Vše') return courses.value
    return courses.value.filter(course =>
      course.sessions?.some(s => String(s.weekday) === selectedDay.value)
    )
  })

  const totalStudents = computed(() => students.value.length)
  const preparedForCourseCount = computed(
    () => students.value.filter(s => Boolean(s.courseId)).length
  )
  const distinctClassesCount = computed(() => {
    const set = new Set(
      students.value
        .map(s => (s.className ?? '').trim())
        .filter(Boolean)
    )
    return set.size
  })

  onMounted(async () => {
    try {
      isLoading.value = true
      const [coursesRes, studentsRes] = await Promise.allSettled([
        $fetch<TeacherCourseItem[]>(`${config.public.apiBase}/api/teacher/courses`, {
          credentials: 'include'
        }),
        $fetch<StudentOverviewItem[]>(`${config.public.apiBase}/api/teacher/students`, {
          credentials: 'include'
        })
      ])

      if (coursesRes.status === 'fulfilled') {
        courses.value = coursesRes.value
      }
      if (studentsRes.status === 'fulfilled') {
        students.value = studentsRes.value
      }

      if (coursesRes.status === 'rejected' && studentsRes.status === 'rejected') {
        errorMessage.value = 'Nepodařilo se načíst data pro učitele.'
      }
    } catch {
      errorMessage.value = 'Nepodařilo se načíst přehled učitele.'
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
        <div class="mb-8 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h1 class="text-3xl font-semibold tracking-tight text-highlighted">
              Rozvrh a přehled tříd
            </h1>
            <p class="mt-2 text-base text-muted">
              Správa žáků, tříd a příprava dětí na taneční kurzy
            </p>
          </div>

          <div class="flex flex-wrap gap-3">
            <UButton to="/teacher/students"
                     icon="i-lucide-users"
                     color="primary"
                     variant="solid">
              Správa žáků a tříd
            </UButton>
          </div>
        </div>

        <div class="mb-8 grid gap-4 sm:grid-cols-3">
          <UCard>
            <p class="text-sm text-muted">Evidovaní žáci</p>
            <p class="mt-1 text-2xl font-semibold text-highlighted">
              {{ totalStudents }}
            </p>
          </UCard>

          <UCard>
            <p class="text-sm text-muted">Připraveno na kurz</p>
            <p class="mt-1 text-2xl font-semibold text-highlighted">
              {{ preparedForCourseCount }} / {{ totalStudents }}
            </p>
          </UCard>

          <UCard>
            <p class="text-sm text-muted">Počet tříd</p>
            <p class="mt-1 text-2xl font-semibold text-highlighted">
              {{ distinctClassesCount }}
            </p>
          </UCard>
        </div>

        <UCard>
          <template #header>
            <div class="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
              <div>
                <h2 class="text-lg font-semibold text-highlighted">
                  Rozvrh lekcí a kurzů
                </h2>
                <p class="text-sm text-muted">
                  Přehled termínů, sálů a obsazenosti
                </p>
              </div>

              <USelect v-model="selectedDay"
                       :items="dayOptions"
                       label-key="label"
                       value-key="value"
                       class="w-48" />
            </div>
          </template>

          <div v-if="isLoading" class="py-8 text-sm text-muted">
            Načítání rozvrhu…
          </div>

          <div v-else-if="errorMessage" class="py-8 text-sm text-error">
            {{ errorMessage }}
          </div>

          <div v-else-if="filteredCourses.length === 0" class="py-8 text-sm text-muted">
            Pro zvolený filtr nejsou k dispozici žádné lekce ani kurzy.
          </div>

          <div v-else class="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
            <div v-for="course in filteredCourses"
                 :key="course.id"
                 class="rounded-xl border border-slate-200 bg-white p-4 shadow-2xs">
              <div class="flex items-start justify-between gap-2">
                <h3 class="font-semibold text-highlighted">
                  {{ course.name }}
                </h3>
                <span class="rounded-md bg-primary/10 px-2 py-0.5 text-xs font-medium text-primary">
                  {{ course.level || 'Kurz' }}
                </span>
              </div>

              <p v-if="course.description" class="mt-2 line-clamp-2 text-sm text-muted">
                {{ course.description }}
              </p>

              <div class="mt-3 space-y-1 text-sm text-highlighted">
                <div v-for="session in course.sessions ?? []"
                     :key="session.id"
                     class="flex items-center justify-between rounded-lg bg-muted/40 px-2.5 py-1.5 text-xs">
                  <span class="font-medium">
                    {{ formatWeekday(session.weekday) }} · {{ session.startsAt }}–{{ session.endsAt }}
                  </span>
                  <span class="text-muted">
                    {{ session.room || 'Sál neurčen' }}
                  </span>
                </div>
              </div>

              <div class="mt-4 flex items-center justify-between border-t border-slate-100 pt-3 text-xs text-muted">
                <span>
                  Kapacita: {{ course.enrolledStudentsCount ?? 0 }} / {{ course.capacity }}
                </span>
                <NuxtLink :to="`/teacher/students?courseId=${course.id}`"
                          class="font-medium text-primary hover:underline">
                  Připravit žáky →
                </NuxtLink>
              </div>
            </div>
          </div>
        </UCard>
      </div>
    </main>
  </div>
</template>
