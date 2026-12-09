<script setup lang="ts">
type Course = { id: string, name: string, price: number, startDate: string, endDate: string, studentCount: number, payment: { amount: number, createdAt: string } | null }
const { data, pending, error, refresh } = useFetch<{ credit: number, courses: Course[] }>('/api/teacher/credit', { credentials: 'include', server: false })
const emit = defineEmits<{ changed: [] }>()
const busy = ref(false)
const message = ref('')
const confirming = ref<Course | null>(null)
const confirmOpen = ref(false)
const navbarCredit = useState<number | null>('olomove-credit', () => null)
watch(() => data.value?.credit, (value) => {
  if (typeof value === 'number') navbarCredit.value = value
}, { immediate: true })
const money = (value: number) => new Intl.NumberFormat('cs-CZ', { maximumFractionDigits: 2 }).format(value)
const date = (value: string) => new Date(value).toLocaleDateString('cs-CZ')
async function reload() {
  await refresh()
  emit('changed')
}
async function action(callback: () => Promise<unknown>, success: string) {
  if (busy.value) return
  busy.value = true
  message.value = ''
  try {
    await callback()
    confirmOpen.value = false
    message.value = success
    await reload()
  } catch (e: unknown) {
    const failure = e as { data?: { detail?: string } | string }
    message.value = typeof failure.data === 'string' ? failure.data : failure.data?.detail || 'Akci se nepodařilo dokončit. Obnovte přehled a zkontrolujte stav.'
    await reload()
  } finally { busy.value = false }
}
function pay() {
  const course = confirming.value
  if (!course) return
  return action(() => $fetch(`/api/teacher/credit/courses/${course.id}/pay`, { method: 'POST', credentials: 'include', body: { expectedPrice: course.price } }), 'Celý školní kurz byl uhrazen z vašeho kreditu.')
}
</script>

<template>
  <div class="space-y-6">
    <UAlert
      v-if="error"
      color="error"
      title="Kurzy se nepodařilo načíst"
    >
      <template #actions>
        <UButton
          label="Zkusit znovu"
          @click="reload()"
        />
      </template>
    </UAlert><p v-else-if="pending">
      Načítání…
    </p><UAlert
      v-if="message"
      color="neutral"
      :description="message"
    />        <section
      v-if="data"
      class="space-y-4"
    >
      <h2 class="text-xl font-semibold">
        Úhrady školních kurzů
      </h2>
      <p
        v-if="!data.courses.length"
        class="text-muted"
      >
        Zatím nemáte žáky přiřazené ke školnímu kurzu.
      </p>
      <UCard
        v-for="course in data.courses"
        :key="course.id"
      >
        <div class="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h3 class="font-semibold">
              {{ course.name }}
            </h3>
            <p class="mt-1 text-sm text-muted">
              {{ date(course.startDate) }} – {{ date(course.endDate) }} · Vaši žáci: {{ course.studentCount }}
            </p>
            <p class="mt-2">
              {{ money(course.price) }} kreditů za celou skupinu
            </p>
            <p
              v-if="course.payment"
              class="mt-1 text-sm text-muted"
            >
              Uhrazeno {{ date(course.payment.createdAt) }} · {{ money(course.payment.amount) }} kreditů
            </p>
            <p
              v-else-if="data.credit < course.price"
              class="mt-1 text-sm text-muted"
            >
              K úhradě chybí {{ money(course.price - data.credit) }} kreditů.
            </p>
          </div>
          <UBadge
            v-if="course.payment"
            color="success"
            label="Uhrazeno"
          />
          <UButton
            v-else
            label="Zaplatit celý kurz"
            :disabled="busy || course.price <= 0 || data.credit < course.price"
            @click="confirming = course; confirmOpen = true"
          />
        </div>
      </UCard>
    </section>    <UModal
      v-model:open="confirmOpen"
      title="Zaplatit celý školní kurz"
      :dismissible="!busy"
      :close="!busy"
    >
      <template #body>
        <p>Za kurz <strong>{{ confirming?.name }}</strong> zaplatíte <strong>{{ money(confirming?.price ?? 0) }} kreditů</strong> za celou skupinu. Částka se odečte z vašeho kreditu.</p>
      </template>
      <template #footer>
        <UButton
          label="Zrušit"
          color="neutral"
          variant="outline"
          :disabled="busy"
          @click="confirmOpen = false"
        /><UButton
          label="Potvrdit úhradu"
          :loading="busy"
          :disabled="busy"
          @click="pay()"
        />
      </template>
    </UModal>
  </div>
</template>
