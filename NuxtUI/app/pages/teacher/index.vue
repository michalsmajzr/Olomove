<script setup lang="ts">
definePageMeta({
  middleware: 'teacher'
})

type Lesson = {
  id: string
  sessionId: string
  courseId: string
  courseName: string
  date: string
  startsAt: string
  endsAt: string
  room: string | null
}

// Aktuálně zobrazený měsíc
const today = new Date()
const selectedMonth = ref(
  new Date(today.getFullYear(), today.getMonth(), 1)
)

// Datumy pro API
function toDateString(date: Date): string {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')

  return `${year}-${month}-${day}`
}

const dateFrom = computed(() =>
  toDateString(selectedMonth.value)
)

const dateTo = computed(() =>
  toDateString(
    new Date(
      selectedMonth.value.getFullYear(),
      selectedMonth.value.getMonth() + 1,
      0
    )
  )
)

// Načtení lekcí z backendu
const {
  data: lessons,
  pending,
  error,
  refresh
} = useFetch<Lesson[]>('/api/teacher/lessons', {
  query: {
    from: dateFrom,
    to: dateTo
  },
  credentials: 'include',
  server: false,
  default: () => []
})

const { data: summary, pending: summaryPending, error: summaryError, refresh: refreshSummary } = useFetch<{
  totalCourses: number
  activeCourses: number
  students: number
}>('/api/teacher/lessons/summary', { credentials: 'include', server: false })
const stats = computed(() => [
  { label: 'Všechny moje kurzy', value: summary.value?.totalCourses, icon: 'i-lucide-book-open' },
  { label: 'Právě probíhající kurzy', value: summary.value?.activeCourses, icon: 'i-lucide-circle-check' },
  { label: 'Moji žáci', value: summary.value?.students, icon: 'i-lucide-users' },
  { label: 'Lekce ve vybraném měsíci', value: pending.value || error.value ? undefined : lessons.value.length, icon: 'i-lucide-calendar-days' }
])
// Navigace mezi měsíci
function changeMonth(offset: number) {
  selectedMonth.value = new Date(
    selectedMonth.value.getFullYear(),
    selectedMonth.value.getMonth() + offset,
    1
  )
}

function goToToday() {
  selectedMonth.value = new Date(
    new Date().getFullYear(),
    new Date().getMonth(),
    1
  )
}

const monthTitle = computed(() =>
  selectedMonth.value.toLocaleDateString('cs-CZ', {
    month: 'long',
    year: 'numeric'
  })
)

// Pondělí = první den týdne
const weekDays = [
  'Pondělí',
  'Úterý',
  'Středa',
  'Čtvrtek',
  'Pátek',
  'Sobota',
  'Neděle'
]

// Dny pro kalendář včetně prázdných polí
const calendarDays = computed(() => {
  const year = selectedMonth.value.getFullYear()
  const month = selectedMonth.value.getMonth()

  const firstDay = new Date(year, month, 1)
  const daysInMonth = new Date(year, month + 1, 0).getDate()

  const offset = (firstDay.getDay() + 6) % 7

  const days: (string | null)[] = []

  for (let i = 0; i < offset; i++) {
    days.push(null)
  }

  for (let day = 1; day <= daysInMonth; day++) {
    days.push(toDateString(new Date(year, month, day)))
  }

  while (days.length % 7 !== 0) {
    days.push(null)
  }

  return days
})

// Lekce seskupené podle data
const lessonsByDate = computed<Record<string, Lesson[]>>(() => {
  const grouped: Record<string, Lesson[]> = {}

  for (const lesson of lessons.value ?? []) {
    if (!grouped[lesson.date]) {
      grouped[lesson.date] = []
    }

    grouped[lesson.date]!.push(lesson)
  }

  return grouped
})

function getLessonsForDate(date: string | null): Lesson[] {
  if (!date) return []
  return lessonsByDate.value[date] ?? []
}

// Seznam seřazený podle data a času
const sortedLessons = computed(() =>
  [...(lessons.value ?? [])].sort((a, b) => {
    const dateCompare = a.date.localeCompare(b.date)

    return dateCompare !== 0
      ? dateCompare
      : a.startsAt.localeCompare(b.startsAt)
  })
)

function formatTime(time: string): string {
  return time.slice(0, 5)
}

function isToday(date: string | null): boolean {
  return date === toDateString(new Date())
}
</script>

<template>
  <div>
    <AppNavbar />

    <main class="min-h-screen bg-muted/30">
      <div class="mx-auto max-w-7xl px-6 py-10">
        <!-- Nadpis -->
        <div class="mb-8">
          <h1 class="text-3xl font-semibold text-highlighted">
            Rozvrh
          </h1>

          <p class="mt-2 text-muted">
            Měsíční přehled školních kurzů vašich žáků.
          </p>
        </div>

        <div
          class="mb-8 grid gap-5 sm:grid-cols-2 lg:grid-cols-4"
          :aria-busy="summaryPending"
        >
          <UCard
            v-for="stat in stats"
            :key="stat.label"
          >
            <div class="flex items-center gap-4">
              <div class="rounded-xl bg-orange-100 p-3">
                <UIcon
                  :name="stat.icon"
                  class="size-6 text-orange-600"
                />
              </div>
              <div>
                <p class="text-sm text-muted">
                  {{ stat.label }}
                </p>
                <p class="text-3xl font-semibold text-highlighted">
                  {{ stat.value ?? '—' }}
                </p>
              </div>
            </div>
          </UCard>
        </div>
        <UAlert
          v-if="summaryError"
          class="mb-6"
          color="error"
          title="Souhrn se nepodařilo načíst"
        >
          <template #actions>
            <UButton
              label="Zkusit znovu"
              color="error"
              variant="outline"
              @click="refreshSummary()"
            />
          </template>
        </UAlert>
        <!-- Ovládání -->
        <div
          class="mb-6 flex flex-wrap items-center justify-between gap-4"
        >
          <div class="flex items-center gap-3">
            <UButton
              icon="i-lucide-chevron-left"
              color="neutral"
              variant="outline"
              aria-label="Předchozí měsíc"
              :ui="{ base: 'cursor-pointer' }"
              @click="changeMonth(-1)"
            />

            <h2
              class="min-w-44 text-center text-lg font-semibold capitalize"
            >
              {{ monthTitle }}
            </h2>

            <UButton
              icon="i-lucide-chevron-right"
              color="neutral"
              variant="outline"
              aria-label="Následující měsíc"
              :ui="{ base: 'cursor-pointer' }"
              @click="changeMonth(1)"
            />

            <UButton
              color="neutral"
              variant="ghost"
              @click="goToToday"
            >
              Dnes
            </UButton>
          </div>
        </div>

        <!-- Chyba -->
        <UAlert
          v-if="error"
          color="error"
          title="Nepodařilo se načíst lekce"
          description="Zkontrolujte připojení k serveru."
          class="mb-6"
        >
          <template #actions>
            <UButton
              color="error"
              variant="outline"
              @click="refresh()"
            >
              Zkusit znovu
            </UButton>
          </template>
        </UAlert>

        <!-- Načítání -->
        <div
          v-else-if="pending"
          class="py-16 text-center"
        >
          <UIcon
            name="i-lucide-loader-circle"
            class="size-8 animate-spin text-orange-500"
          />
          <p class="mt-3 text-muted">
            Načítání lekcí…
          </p>
        </div>

        <!-- Kalendář -->
        <template v-else>
          <UAlert
            v-if="!sortedLessons.length"
            class="mb-5"
            color="neutral"
            icon="i-lucide-calendar-x"
            title="V tomto měsíci nejsou naplánované žádné lekce"
            description="Zde se zobrazí termíny školních kurzů přiřazených vašim žákům."
          />
          <UCard :ui="{ body: 'p-0 sm:p-0' }">
            <div class="overflow-x-auto">
              <div class="min-w-[840px]">
                <!-- Dny týdne -->
                <div class="grid grid-cols-7 border-b border-default">
                  <div
                    v-for="day in weekDays"
                    :key="day"
                    class="border-r border-default px-3 py-4 text-center text-sm font-semibold text-muted last:border-r-0"
                  >
                    {{ day }}
                  </div>
                </div>

                <!-- Dny měsíce -->
                <div class="grid grid-cols-7">
                  <div
                    v-for="(day, index) in calendarDays"
                    :key="index"
                    class="min-h-36 border-b border-r border-default p-2"
                    :class="{
                      'bg-muted/20': !day,
                      'bg-orange-50/50': isToday(day)
                    }"
                  >
                    <template v-if="day">
                      <div class="mb-2 flex justify-end">
                        <span
                          class="flex size-7 items-center justify-center rounded-full text-sm"
                          :class="isToday(day)
                            ? 'bg-orange-500 font-semibold text-white'
                            : 'text-muted'"
                        >
                          {{ Number(day.slice(-2)) }}
                        </span>
                      </div>

                      <div class="space-y-1.5">
                        <div
                          v-for="lesson in getLessonsForDate(day)"
                          :key="lesson.id"
                          class="block rounded-lg border border-orange-200 bg-orange-50 p-2"
                        >
                          <p class="text-xs font-semibold text-orange-700">
                            {{ formatTime(lesson.startsAt) }}
                            –
                            {{ formatTime(lesson.endsAt) }}
                          </p>

                          <p class="mt-1 wrap-break-word text-xs font-medium text-slate-800">
                            {{ lesson.courseName }}
                          </p>

                          <p class="mt-1 wrap-break-word text-xs text-slate-500">
                            {{ lesson.room || 'Sál neuveden' }}
                          </p>
                        </div>
                      </div>
                    </template>
                  </div>
                </div>
              </div>
            </div>
          </UCard>
        </template>

        <!-- Počet lekcí -->
        <p
          v-if="!pending && !error"
          class="mt-4 text-right text-sm text-muted"
        >
          Počet lekcí v měsíci: {{ sortedLessons.length }}
        </p>
      </div>
    </main>
  </div>
</template>
