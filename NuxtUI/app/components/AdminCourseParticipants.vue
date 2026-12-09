<script setup lang="ts">
const props = defineProps<{ courseId: string }>()
type Participant = {
  id: string
  personType: 'User' | 'Partner' | 'Student'
  name: string
  email: string | null
  danceRole: string | null
  enrollmentId: string | null
  registeredWith: string | null
}
type Overview = {
  capacity: number
  balancedRoles: boolean
  totalCount: number
  instructors: { instructorId: string, name: string, email: string | null }[]
  participants: Participant[]
}
type UserOption = { id: string, name: string, email: string | null, role: string }
const toast = useToast()
const overview = ref<Overview | null>(null)
const users = ref<UserOption[]>([])
const loading = ref(true)
const busy = ref(false)
const errorMessage = ref('')
const selectedUser = ref<string>()
const selectedRole = ref('Leader')
const removing = ref<Participant | null>(null)
const endpoint = computed(() => `/api/admin/courses/${props.courseId}/participants`)
const availableUsers = computed(() => users.value
  .filter(user => user.role === 'User' && !overview.value?.participants.some(p => p.personType === 'User' && p.id === user.id))
  .map(user => ({ label: `${user.name}${user.email ? ` (${user.email})` : ''}`, value: user.id })))
const roleOptions = [
  { label: 'Leader', value: 'Leader' },
  { label: 'Follower', value: 'Follower' }
]
const personLabels = { User: 'Uživatel', Partner: 'Partner', Student: 'Školní student' }

function showError(error: unknown) {
  const data = (error as { data?: unknown }).data
  const detail = typeof data === 'string' ? data : (data as { detail?: string } | undefined)?.detail
  toast.add({ title: 'Chyba', description: detail || 'Změnu se nepodařilo uložit.', color: 'error' })
}

async function load() {
  loading.value = true
  errorMessage.value = ''
  try {
    const [data, available] = await Promise.all([
      $fetch<Overview>(endpoint.value, { credentials: 'include' }),
      $fetch<UserOption[]>('/api/admin/users', { credentials: 'include' })
    ])
    overview.value = data
    users.value = available
  } catch {
    errorMessage.value = 'Účastníky se nepodařilo načíst.'
  } finally {
    loading.value = false
  }
}

async function addParticipant() {
  if (!selectedUser.value || busy.value) return
  busy.value = true
  try {
    await $fetch(endpoint.value, {
      method: 'POST', credentials: 'include',
      body: { userId: selectedUser.value, danceRole: overview.value?.balancedRoles ? selectedRole.value : null }
    })
    selectedUser.value = undefined
    toast.add({ title: 'Účastník byl přidán', color: 'success' })
    await load()
  } catch (error) {
    showError(error)
  } finally {
    busy.value = false
  }
}

async function removeParticipant() {
  const participant = removing.value
  if (!participant || busy.value) return
  busy.value = true
  try {
    await $fetch(`${endpoint.value}/${participant.personType}/${participant.id}`, {
      method: 'DELETE', credentials: 'include',
      query: participant.enrollmentId ? { enrollmentId: participant.enrollmentId } : undefined
    })
    removing.value = null
    toast.add({ title: 'Účastník byl odebrán', color: 'success' })
    await load()
  } catch (error) {
    showError(error)
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <section
    class="rounded-xl border border-default bg-default p-6 shadow-sm"
    aria-label="Účastníci kurzu"
  >
    <p
      v-if="loading"
      role="status"
      class="text-sm text-muted"
    >
      Načítání účastníků…
    </p>
    <div
      v-else-if="errorMessage"
      role="alert"
      class="space-y-3"
    >
      <p class="text-error">
        {{ errorMessage }}
      </p>
      <UButton
        label="Zkusit znovu"
        variant="outline"
        @click="load"
      />
    </div>
    <div
      v-else-if="overview"
      class="space-y-6"
    >
      <div>
        <h2 class="text-xl font-semibold text-highlighted">
          Lektoři kurzu
        </h2>
        <ul class="mt-3 space-y-2">
          <li
            v-for="instructor in overview.instructors"
            :key="instructor.instructorId"
          >
            <span class="font-medium">{{ instructor.name }}</span>
            <span
              v-if="instructor.email"
              class="ml-2 text-sm text-muted"
            >{{ instructor.email }}</span>
          </li>
        </ul>
        <p
          v-if="!overview.instructors.length"
          class="mt-2 text-muted"
        >
          Kurz nemá přiřazeného lektora.
        </p>
      </div>

      <div class="border-t border-default pt-6">
        <h2 class="text-xl font-semibold text-highlighted">
          Účastníci ({{ overview.totalCount }} / {{ overview.capacity }})
        </h2>
        <p class="mt-2 text-sm text-muted">
          Účastníky můžete přidávat a odebírat i v průběhu kurzu. Změny se ukládají ihned a neodečítají ani nevracejí kredity.
        </p>
        <form
          class="mt-4 flex flex-wrap items-end gap-3"
          @submit.prevent="addParticipant"
        >
          <UFormField
            label="Přidat uživatele"
            class="min-w-0 flex-1"
            required
          >
            <USelectMenu
              v-model="selectedUser"
              :items="availableUsers"
              value-key="value"
              placeholder="Vyhledejte jméno nebo e-mail"
              class="w-full"
              :disabled="busy"
            />
          </UFormField>
          <UFormField
            v-if="overview.balancedRoles"
            label="Taneční role"
            required
          >
            <USelect
              v-model="selectedRole"
              :items="roleOptions"
              :disabled="busy"
            />
          </UFormField>
          <UButton
            type="submit"
            label="Přidat účastníka"
            icon="i-lucide-user-plus"
            :loading="busy"
            :disabled="!selectedUser || busy || overview.totalCount >= overview.capacity"
          />
        </form>
        <p
          v-if="overview.totalCount >= overview.capacity"
          class="mt-2 text-sm text-warning"
        >
          Kapacita kurzu je naplněna.
        </p>
      </div>

      <div
        v-if="overview.participants.length"
        class="overflow-x-auto"
      >
        <table class="w-full text-left text-sm">
          <thead class="border-b border-default text-muted">
            <tr>
              <th class="p-3">
                Jméno
              </th><th class="p-3">
                E-mail
              </th><th class="p-3">
                Typ
              </th><th class="p-3">
                Taneční role
              </th><th class="p-3">
                Partner
              </th><th class="p-3">
                Akce
              </th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="person in overview.participants"
              :key="`${person.personType}-${person.enrollmentId ?? person.id}-${person.id}`"
              class="border-b border-default"
            >
              <td class="p-3 font-medium">
                {{ person.name }}
              </td>
              <td class="p-3">
                {{ person.email ?? '—' }}
              </td>
              <td class="p-3">
                {{ personLabels[person.personType] }}
              </td>
              <td class="p-3">
                {{ person.danceRole ?? '—' }}
              </td>
              <td class="p-3">
                {{ person.registeredWith ?? '—' }}
              </td>
              <td class="p-3">
                <UButton
                  label="Odebrat"
                  :aria-label="`Odebrat: ${person.name}`"
                  color="error"
                  variant="ghost"
                  :disabled="busy"
                  @click="removing = person"
                />
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <p
        v-else
        class="text-sm text-muted"
      >
        Na kurz zatím není nikdo přihlášen.
      </p>
    </div>

    <UModal
      :open="!!removing"
      title="Odebrat účastníka"
      :dismissible="!busy"
      :ui="{ footer: 'justify-end gap-3' }"
      @update:open="value => { if (!value) removing = null }"
    >
      <template #body>
        <p>Opravdu chcete odebrat účastníka {{ removing?.name }}?</p>
        <p
          v-if="removing?.personType === 'User' && removing.registeredWith"
          class="mt-3 text-warning"
        >
          Zruší se celá přihláška včetně partnera {{ removing.registeredWith }}.
        </p>
        <p class="mt-3 text-sm text-muted">
          Kredity se automaticky nevracejí.
        </p>
      </template>
      <template #footer>
        <UButton
          label="Zrušit"
          color="neutral"
          variant="outline"
          :disabled="busy"
          @click="removing = null"
        />
        <UButton
          label="Odebrat"
          color="error"
          :loading="busy"
          :disabled="busy"
          @click="removeParticipant"
        />
      </template>
    </UModal>
  </section>
</template>
