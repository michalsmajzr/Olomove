<script setup lang="ts">
definePageMeta({
  middleware: 'admin'
})

type UserRow = {
  id: string
  name: string
  email: string | null
  role: string
  credit: number
}

type PaymentRow = {
  id: string
  amount: number
  variableSymbol: string
  status: 'Pending' | 'Credited' | 'Cancelled'
  createdAt: string
  creditedAt: string | null
  markedPaidAt: string | null
  user: { id: string; name: string; email: string | null }
}

  type AdminHistoryItem = {
    id: string
    paymentId?: string | null
    kind: 'TopUp' | 'ManualAdjustment' | 'CoursePayment'
    status: string
    userId: string
    userName: string
    userEmail: string | null
    amount: number
    creditDelta: number
    variableSymbol: string | null
    note: string | null
    occurredAt: string
  }

const users = ref<UserRow[]>([])
const payments = ref<PaymentRow[]>([])
const isPaymentsLoading = ref(true)
const paymentError = ref('')
const creditingPaymentId = ref<string | null>(null)
const isLoading = ref(true)
const errorMessage = ref('')
const isUpdating = ref<string | null>(null)
const toast = useToast()
const adjustingUserId = ref<string | null>(null)
const creditAdjustmentAmount = ref<number>(100)
const isAdjustingCredit = ref(false)
const deletingUserId = ref<string | null>(null)
const cancelingPaymentId = ref<string | null>(null)
const revertingPaymentId = ref<string | null>(null)
const creditAdjustmentNote = ref<string>('')
const historyItems = ref<AdminHistoryItem[]>([])
const isHistoryLoading = ref(false)
const historyError = ref('')
const activePaymentTab = ref<'pending' | 'history'>('pending')

const columns = [
  { accessorKey: 'name', header: 'Jméno' },
  { accessorKey: 'email', header: 'E-mail' },
  { accessorKey: 'role', header: 'Role' },
  { accessorKey: 'credit', header: 'Kredit' },
  { accessorKey: 'actions', header: 'Akce' }
]

const roleLabels: Record<string, string> = {
  Admin: 'Administrátor',
  Instructor: 'Lektor',
  Teacher: 'Učitel',
  User: 'Klient'
}

const roleOptions = [
  { label: 'Administrátor', value: 'Admin' },
  { label: 'Lektor', value: 'Instructor' },
  { label: 'Učitel', value: 'Teacher' },
  { label: 'Uživatel', value: 'User' }
]

  const tableRows = computed(() => users.value.map(user => ({
    ...user,
    originalRole: user.role,
    roleLabel: roleLabels[user.role] ?? user.role,
    credit: user.role === 'User' ? `${user.credit.toLocaleString('cs-CZ')} Kč` : '—'
  })))

  const paymentStatusLabels: Record<PaymentRow['status'], string> = {
    Pending: 'Čeká na kontrolu',
    Credited: 'Připsáno',
    Cancelled: 'Zrušeno'
  }

  const paymentRows = computed(() => payments.value.map(payment => ({
    ...payment,
    amountLabel: `${payment.amount.toLocaleString('cs-CZ')} Kč`,
    statusLabel: paymentStatusLabels[payment.status] ?? payment.status,
    dateLabel: new Date(payment.createdAt).toLocaleString('cs-CZ')
  })))

  const pendingPaymentRows = computed(() =>
    paymentRows.value
      .filter(p => p.status === 'Pending')
      .sort((a, b) => {
        const aMarked = a.markedPaidAt ? 1 : 0
        const bMarked = b.markedPaidAt ? 1 : 0
        if (aMarked !== bMarked) return bMarked - aMarked
        return new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime()
      })
  )

  onMounted(async () => {
    isHistoryLoading.value = true
    historyError.value = ''

    const results = await Promise.allSettled([
      $fetch<UserRow[]>('/api/admin/users', { credentials: 'include' }),
      $fetch<PaymentRow[]>('/api/admin/payments', { credentials: 'include' }),
      $fetch<AdminHistoryItem[]>('/api/admin/payments/history', { credentials: 'include' })
    ])

    if (results[0]?.status === 'fulfilled') {
      users.value = results[0].value
    } else {
      errorMessage.value = 'Seznam uživatelů se nepodařilo načíst.'
    }

    if (results[1]?.status === 'fulfilled') {
      payments.value = results[1].value
    } else {
      paymentError.value = 'Seznam plateb se nepodařilo načíst.'
    }

    if (results[2]?.status === 'fulfilled') {
      historyItems.value = results[2].value
    } else {
      historyError.value = 'Historii pohybů kreditu se nepodařilo načíst.'
    }

    isLoading.value = false
    isPaymentsLoading.value = false
    isHistoryLoading.value = false
  })

function formatPaymentAmount(amount: number) {
  return amount.toLocaleString('cs-CZ', { maximumFractionDigits: 2 })
}

async function creditPayment(payment: PaymentRow) {
  if (payment.status !== 'Pending' || creditingPaymentId.value) {
    return
  }
  creditingPaymentId.value = payment.id
  try {
    await $fetch(`/api/admin/payments/${payment.id}/credit`, {
      method: 'POST', credentials: 'include'
    })
      payment.status = 'Credited'
    payment.creditedAt = new Date().toISOString()

    const index = payments.value.findIndex(p => p.id === payment.id)
      if (index !== -1) {
          payments.value[index] = {
              ...payments.value[index]!,
              status: 'Credited',
              creditedAt: new Date().toISOString()
      }
    }

    const user = users.value.find(item => item.id === payment.user.id)
    if (user) {
      user.credit += payment.amount
      }
      toast.add({ title: 'Platba připsána', description: `${formatPaymentAmount(payment.amount)} Kč bylo připsáno uživateli.`, color: 'success' })
    await fetchHistory()
  } catch (error: any) {
    toast.add({ title: 'Chyba', description: error?.data?.detail || error?.data || 'Platbu se nepodařilo připsat.', color: 'error' })
  } finally {
    creditingPaymentId.value = null
  }
}

  async function cancelPayment(payment: PaymentRow) {
    if ((payment.status !== 'Pending' && payment.status !== 'Credited') || cancelingPaymentId.value) {
      return
    }
    const wasCredited = payment.status === 'Credited'
    const confirmText = wasCredited
      ? `Platba ${formatPaymentAmount(payment.amount)} Kč (VS: ${payment.variableSymbol}) je již připsaná. Opravdu ji chcete zrušit a odečíst kredit uživateli?`
      : `Opravdu chcete zrušit platbu ${formatPaymentAmount(payment.amount)} Kč (VS: ${payment.variableSymbol})?`

    if (!confirm(confirmText)) {
      return
    }

    cancelingPaymentId.value = payment.id
    try {
      await $fetch(`/api/admin/payments/${payment.id}/cancel`, {
        method: 'DELETE', credentials: 'include'
      })
      if (wasCredited) {
        const user = users.value.find(item => item.id === payment.user.id)
        if (user) {
          user.credit -= payment.amount
        }
      }
      payments.value = payments.value.map(p =>
        p.id === payment.id ? { ...p, status: 'Cancelled', creditedAt: null } : p
      )
      toast.add({
        title: 'Platba zrušena',
        description: wasCredited
          ? 'Platba byla zrušena a připsaný kredit byl odečten.'
          : 'Platební příkaz byl úspěšně zrušen.',
        color: 'neutral'
      })
      await fetchHistory()
    } catch (error: any) {
      toast.add({ title: 'Chyba', description: error?.data?.detail || error?.data || 'Platbu se nepodařilo zrušit.', color: 'error' })
    } finally {
      cancelingPaymentId.value = null
    }
  }

  async function adjustCredit(userId: string, isAdd: boolean) {
    const rawAmount = Number(creditAdjustmentAmount.value)
    if (!Number.isFinite(rawAmount) || rawAmount <= 0) {
      toast.add({ title: 'Chyba', description: 'Zadejte platnou kladnou částku.', color: 'error' })
      return
    }

    const amount = isAdd ? rawAmount : -rawAmount
    const note = creditAdjustmentNote.value.trim() || null
    isAdjustingCredit.value = true

    try {
      const result = await $fetch<{ credit: number }>(`/api/admin/users/${userId}/adjust-credit`, {
        method: 'POST',
        body: { amount, note },
        credentials: 'include'
      })

      const user = users.value.find(u => u.id === userId)
      if (user) {
        user.credit = result.credit
      }

      toast.add({
        title: 'Kredit upraven',
        description: `Změna o ${amount > 0 ? '+' : ''}${amount.toLocaleString('cs-CZ')} Kč byla úspěšně provedena.`,
        color: 'success'
      })

      creditAdjustmentNote.value = ''
      adjustingUserId.value = null
      await fetchHistory()
    } catch (error: any) {
      toast.add({
        title: 'Chyba',
        description: error?.data || 'Kredit se nepodařilo upravit.',
        color: 'error'
      })
    } finally {
      isAdjustingCredit.value = false
    }
  }

  async function revertPayment(payment: PaymentRow) {
    if (payment.status !== 'Credited' || revertingPaymentId.value) {
      return
    }
    if (!confirm(`Opravdu chcete vrátit připsání platby ${formatPaymentAmount(payment.amount)} Kč (VS: ${payment.variableSymbol}) a odečíst kredit uživateli?`)) {
      return
    }

    revertingPaymentId.value = payment.id
    try {
      await $fetch(`/api/admin/payments/${payment.id}/revert`, {
        method: 'POST', credentials: 'include'
      })
      payment.status = 'Pending'
      payment.creditedAt = null
      payment.markedPaidAt = null

      const index = payments.value.findIndex(p => p.id === payment.id)
      if (index !== -1) {
        payments.value[index] = {
          ...payments.value[index]!,
          status: 'Pending',
          creditedAt: null,
          markedPaidAt: null
        }
      }

      const user = users.value.find(item => item.id === payment.user.id)
      if (user) {
        user.credit -= payment.amount
      }

      toast.add({
        title: 'Připsání vráceno',
        description: `${formatPaymentAmount(payment.amount)} Kč bylo odečteno a platba vrácena ke kontrole.`,
        color: 'neutral'
      })

      await fetchHistory()
    } catch (error: any) {
      toast.add({
        title: 'Chyba',
        description: error?.data?.detail || error?.data || 'Připsání platby se nepodařilo vrátit.',
        color: 'error'
      })
    } finally {
      revertingPaymentId.value = null
    }
  }

  function formatMarkedPaidAt(value: string | null): string | null {
    if (!value) return null
    return new Date(value).toLocaleString('cs-CZ', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    })
  }

  async function fetchHistory() {
    isHistoryLoading.value = true
    historyError.value = ''
    try {
      historyItems.value = await $fetch<AdminHistoryItem[]>('/api/admin/payments/history', {
        credentials: 'include'
      })
    } catch {
      historyError.value = 'Historii pohybů kreditu se nepodařilo načíst.'
    } finally {
      isHistoryLoading.value = false
    }
  }

  function findPaymentRow(item: AdminHistoryItem): PaymentRow | undefined {
    if (!item.paymentId) return undefined
    return payments.value.find(p => p.id === item.paymentId)
  }

  async function revertHistoryPayment(item: AdminHistoryItem) {
    const payment = findPaymentRow(item)
    if (!payment) return
    await revertPayment(payment)
  }

  async function cancelHistoryPayment(item: AdminHistoryItem) {
    const payment = findPaymentRow(item)
    if (!payment) return
    await cancelPayment(payment)
  }

  async function deleteUser(user: UserRow) {
    if (user.role === 'Admin') {
      toast.add({ title: 'Akce zakázána', description: 'Administrátora nelze smazat.', color: 'error' })
      return
    }

    if (!confirm(`Opravdu chcete trvale smazat uživatele ${user.name}?`)) {
      return
    }

    deletingUserId.value = user.id
    try {
      await $fetch(`/api/admin/users/${user.id}`, {
        method: 'DELETE',
        credentials: 'include'
      })

      users.value = users.value.filter(u => u.id !== user.id)

      toast.add({
        title: 'Uživatel smazán',
        description: `Uživatel ${user.name} byl úspěšně odstraněn.`,
        color: 'success'
      })
    } catch (error: any) {
      toast.add({
        title: 'Chyba',
        description: error?.data || 'Uživatele se nepodařilo smazat.',
        color: 'error'
      })
    } finally {
      deletingUserId.value = null
    }
  }

async function updateRole(userId: string, selectedRole: string) {
  if (!selectedRole) return

  isUpdating.value = userId
  try {
    await $fetch(`/api/admin/users/${userId}/role`, {
      method: 'PUT',
      body: { role: selectedRole },
      credentials: 'include'
    })
    const user = users.value.find(u => u.id === userId)
    if (user) {
      user.role = selectedRole
    }
    toast.add({
      title: 'Úspěch',
      description: 'Role uživatele byla úspěšně změněna.',
      color: 'success'
    })
  } catch (error: any) {
    const errors = error?.data?.errors
    const validationMessage = errors
      ? Object.values(errors).flat().join(' ')
      : null

    toast.add({
      title: 'Chyba',
      description: validationMessage
        ?? error?.data?.detail
        ?? error?.data?.message
        ?? 'Roli uživatele se nepodařilo změnit.',
      color: 'error'
    })
  } finally {
    isUpdating.value = null
  }
}
</script>

<template>
  <div>
    <AppNavbar />

    <main class="bg-muted/30">
      <div class="mx-auto min-h-[calc(100vh-5rem)] max-w-7xl px-6 py-10">
        <div class="mb-8">
          <h1 class="text-3xl font-semibold tracking-tight text-highlighted">
            Uživatelé
          </h1>
          <p class="mt-2 text-base text-muted">
            Správa klientů a rolí
          </p>
        </div>

        <UCard :ui="{ body: 'p-0 sm:p-0' }">
          <template #header>
            <h2 class="text-lg font-semibold text-highlighted">
              Seznam uživatelů
            </h2>
          </template>

          <UTable v-if="!isLoading && !errorMessage"
                  :data="tableRows"
                  :columns="columns"
                  class="w-full">
            <template #role-cell="{ row }">
              <span v-if="row.original.originalRole === 'Admin'" class="font-medium text-slate-500">
                {{ row.original.roleLabel }}
              </span>

              <USelect v-else
                       :model-value="row.original.originalRole"
                       :items="roleOptions"
                       label-key="label"
                       value-key="value"
                       :loading="isUpdating === row.original.id"
                       :disabled="isUpdating === row.original.id"
                       class="w-40"
                       @update:model-value="updateRole(row.original.id, $event)" />
            </template>

            <template #credit-cell="{ row }">
              <div>
                <div class="flex items-center gap-2">
                  <span>{{ row.original.credit }}</span>

                  <UButton v-if="row.original.originalRole === 'User'"
                           size="xs"
                           color="neutral"
                           variant="outline"
                           :ui="{ base: 'cursor-pointer' }"
                           @click="adjustingUserId = adjustingUserId === row.original.id ? null : row.original.id; creditAdjustmentNote = ''">
                    Upravit kredit
                  </UButton>
                </div>

                <div v-if="adjustingUserId === row.original.id && row.original.originalRole === 'User'"
                     class="mt-2 inline-flex flex-wrap items-center gap-2 rounded-lg border border-default bg-muted/20 p-2">
                  <UInput v-model.number="creditAdjustmentAmount"
                          type="number"
                          min="1"
                          size="xs"
                          class="w-24"
                          placeholder="Částka" />
                  <UInput v-model="creditAdjustmentNote"
                          type="text"
                          size="xs"
                          class="w-44"
                          maxlength="250"
                          placeholder="Poznámka (např. hotovost)" />
                  <UButton size="xs"
                           color="success"
                           variant="outline"
                           :loading="isAdjustingCredit"
                           :ui="{ base: 'cursor-pointer' }"
                           @click="adjustCredit(row.original.id, true)">
                    Přidat
                  </UButton>
                  <UButton size="xs"
                           color="error"
                           variant="outline"
                           :loading="isAdjustingCredit"
                           :ui="{ base: 'cursor-pointer' }"
                           @click="adjustCredit(row.original.id, false)">
                    Odebrat
                  </UButton>
                </div>
              </div>
            </template>

            <template #actions-cell="{ row }">
              <div class="flex items-center gap-2">

                <UButton v-if="row.original.originalRole !== 'Admin'"
                         size="xs"
                         color="error"
                         variant="outline"
                         :loading="deletingUserId === row.original.id"
                         :ui="{ base: 'cursor-pointer'}"
                         @click="deleteUser(row.original)">
                  Smazat uživatele
                </UButton>
              </div>
            </template>
          </UTable>

          <div v-else class="px-6 py-10 text-sm text-muted">
            {{ errorMessage || 'Načítání uživatelů…' }}
          </div>
        </UCard>

        <UCard class="mt-8" :ui="{ body: 'p-0 sm:p-0' }">
          <template #header>
            <div class="flex flex-wrap items-center justify-between gap-3">
              <div>
                <h2 class="text-lg font-semibold text-highlighted">Dobití a pohyb kreditů</h2>
                <p class="mt-1 text-sm text-muted">
                  Schvalování čekajících plateb a přehled všech vyřízených plateb i ručních úprav.
                </p>
              </div>
              <div class="flex gap-2">
                <UButton size="sm"
                         :variant="activePaymentTab === 'pending' ? 'solid' : 'outline'"
                         :ui="{ base: 'cursor-pointer' }"
                         @click="activePaymentTab = 'pending'">
                  Čekající ({{ pendingPaymentRows.length }})
                </UButton>
                <UButton size="sm"
                         :variant="activePaymentTab === 'history' ? 'solid' : 'outline'"
                         :ui="{ base: 'cursor-pointer' }"
                         @click="activePaymentTab = 'history'; fetchHistory()">
                  Historie
                </UButton>
              </div>
            </div>
          </template>

          <template v-if="activePaymentTab === 'pending'">
            <div v-if="isPaymentsLoading" class="px-6 py-10 text-sm text-muted">Načítání plateb…</div>
            <UAlert v-else-if="paymentError" color="error" :description="paymentError" class="m-6" />
            <div v-else-if="!pendingPaymentRows.length" class="px-6 py-10 text-sm text-muted">
              Žádné platby nečekají na schválení.
            </div>
            <UTable v-else
                    :data="pendingPaymentRows"
                    :columns="[
              { accessorKey: 'dateLabel', header: 'Vytvořeno' },
              { accessorKey: 'user.name', header: 'Uživatel' },
              { accessorKey: 'amountLabel', header: 'Částka' },
              { accessorKey: 'variableSymbol', header: 'Variabilní symbol' },
              { accessorKey: 'statusLabel', header: 'Stav' },
              { accessorKey: 'action', header: 'Akce' }
            ]"
                    class="w-full">
              <template #user.name-cell="{ row }">
                <div>{{ row.original.user.name }}</div>
                <div class="text-xs text-muted">{{ row.original.user.email }}</div>
              </template>
              <template #statusLabel-cell="{ row }">
                <div class="space-y-1">
                  <UBadge color="warning" variant="subtle">{{ row.original.statusLabel }}</UBadge>
                  <div v-if="row.original.markedPaidAt" class="text-xs font-medium text-emerald-700">
                    Označeno jako uhrazené ({{ formatMarkedPaidAt(row.original.markedPaidAt) }})
                  </div>
                </div>
              </template>
              <template #action-cell="{ row }">
                <div class="flex items-center gap-2">
                  <UButton size="sm"
                           :ui="{ base: 'cursor-pointer' }"
                           :loading="creditingPaymentId === row.original.id"
                           @click="creditPayment(row.original)">
                    Připsat kredit
                  </UButton>
                  <UButton size="sm"
                           color="neutral"
                           variant="outline"
                           :loading="cancelingPaymentId === row.original.id"
                           :ui="{ base: 'cursor-pointer' }"
                           @click="cancelPayment(row.original)">
                    Zrušit
                  </UButton>
                </div>
              </template>
            </UTable>
          </template>

          <template v-else>
            <div v-if="isHistoryLoading" class="px-6 py-10 text-sm text-muted">Načítání historie…</div>
            <UAlert v-else-if="historyError" color="error" :description="historyError" class="m-6" />
            <div v-else-if="!historyItems.length" class="px-6 py-10 text-sm text-muted">
              Zatím nejsou evidovány žádné vyřízené platby ani ruční úpravy.
            </div>
            <UTable v-else
                    :data="historyItems"
                    :columns="[
              { accessorKey: 'occurredAt', header: 'Datum' },
              { accessorKey: 'userName', header: 'Uživatel' },
              { accessorKey: 'kind', header: 'Typ' },
              { accessorKey: 'creditDelta', header: 'Změna kreditu' },
              { accessorKey: 'variableSymbol', header: 'VS / Poznámka' },
              { accessorKey: 'action', header: 'Akce' }

            ]"
                    class="w-full">
              <template #occurredAt-cell="{ row }">
                {{ new Date(row.original.occurredAt).toLocaleString('cs-CZ') }}
              </template>
              <template #userName-cell="{ row }">
                <div>{{ row.original.userName }}</div>
                <div class="text-xs text-muted">{{ row.original.userEmail }}</div>
              </template>
              <template #kind-cell="{ row }">
                <UBadge :color="row.original.kind === 'ManualAdjustment' ? 'neutral' : row.original.status === 'Credited' ? 'success' : 'neutral'"
                        variant="subtle">
                  {{
            row.original.kind === 'ManualAdjustment'
              ? (row.original.creditDelta >= 0 ? 'Ruční přidání' : 'Ruční odebrání')
              : row.original.kind === 'CoursePayment' ? 'Úhrada školního kurzu' : (row.original.status === 'Credited' ? 'Připsaná platba' : 'Zrušená platba')
                  }}
                </UBadge>
              </template>
              <template #creditDelta-cell="{ row }">
                <span :class="row.original.creditDelta > 0 ? 'font-semibold text-emerald-700' : row.original.creditDelta < 0 ? 'font-semibold text-red-700' : 'text-muted'">
                  {{ row.original.creditDelta > 0 ? `+${formatPaymentAmount(row.original.creditDelta)}` : formatPaymentAmount(row.original.creditDelta) }} Kč
                </span>
              </template>
              <template #variableSymbol-cell="{ row }">
                <span v-if="row.original.variableSymbol">VS {{ row.original.variableSymbol }}</span>
                <span v-else-if="row.original.note">{{ row.original.note }}</span>
                <span v-else class="text-muted">—</span>
              </template>
              <template #action-cell="{ row }">
                <div v-if="row.original.kind === 'TopUp' && row.original.status === 'Credited'"
                     class="flex items-center gap-2">
                  <UButton size="sm"
                           color="warning"
                           variant="outline"
                           :loading="revertingPaymentId === row.original.paymentId"
                           :ui="{ base: 'cursor-pointer' }"
                           @click="revertHistoryPayment(row.original)">
                    Vrátit
                  </UButton>
                  <UButton size="sm"
                           color="error"
                           variant="outline"
                           :loading="cancelingPaymentId === row.original.paymentId"
                           :ui="{ base: 'cursor-pointer' }"
                           @click="cancelHistoryPayment(row.original)">
                    Zrušit
                  </UButton>
                </div>
              </template>
            </UTable>
          </template>
        </UCard>
      </div>
    </main>
  </div>
</template>
