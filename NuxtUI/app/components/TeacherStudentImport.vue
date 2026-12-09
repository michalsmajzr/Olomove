<script setup lang="ts">
const props = defineProps<{ classroom: { id: string, name: string } | null }>()
const emit = defineEmits<{ imported: [] }>()
const open = ref(false)
const target = ref<{ id: string, name: string } | null>(null)
const file = ref<File | null>(null)
const busy = ref(false)
const downloading = ref(false)
const errorMessage = ref('')
const toast = useToast()

function show() {
  if (!props.classroom) return
  target.value = { ...props.classroom }
  file.value = null
  errorMessage.value = ''
  open.value = true
}
function selectFile(event: Event) {
  file.value = (event.target as HTMLInputElement).files?.[0] ?? null
  errorMessage.value = ''
}
async function downloadTemplate() {
  downloading.value = true
  try {
    const blob = await $fetch<Blob>('/api/teacher/students/import-template', { credentials: 'include', responseType: 'blob' })
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = 'sablona-zaci.xlsx'
    document.body.appendChild(link)
    link.click()
    link.remove()
    setTimeout(() => URL.revokeObjectURL(url), 1000)
  } catch {
    errorMessage.value = 'Šablonu se nepodařilo stáhnout.'
  } finally {
    downloading.value = false
  }
}
async function importStudents() {
  if (busy.value || !target.value || !file.value) return
  errorMessage.value = ''
  if (!file.value.name.toLowerCase().endsWith('.xlsx') || file.value.size === 0 || file.value.size > 5 * 1024 * 1024) {
    errorMessage.value = 'Vyberte soubor Excel (.xlsx) o velikosti nejvýše 5 MB.'
    return
  }
  busy.value = true
  const body = new FormData()
  body.append('file', file.value)
  body.append('classroomId', target.value.id)
  try {
    const result = await $fetch<{ importedCount: number, incompleteCount: number }>('/api/teacher/students/import', { method: 'POST', credentials: 'include', body })
    open.value = false
    toast.add({ title: `Přidáno žáků: ${result.importedCount}`, description: `Třída: ${target.value.name}. Neúplné údaje: ${result.incompleteCount} (označeno červeným vykřičníkem).`, color: 'success' })
    emit('imported')
  } catch (error: unknown) {
    const response = error as { data?: { detail?: string, errors?: Record<string, string[]> } }
    errorMessage.value = response.data?.detail || Object.values(response.data?.errors ?? {}).flat().join(' ') || 'Import se nezdařil. Zkontrolujte připojení a seznam žáků před opakováním.'
  } finally { busy.value = false }
}
</script>

<template>
  <UButton
    label="Přidat žáky z Excelu"
    icon="i-lucide-file-up"
    color="neutral"
    variant="outline"
    :disabled="!classroom"
    :title="classroom ? 'Import do třídy ' + classroom.name : 'Nejprve vyberte konkrétní třídu'"
    @click="show"
  />
  <UModal
    v-model:open="open"
    title="Přidat žáky z Excelu"
    :description="'Cílová třída: ' + (target?.name ?? '')"
    :dismissible="!busy"
    :close="!busy"
    :ui="{ footer: 'justify-end' }"
  >
    <template #body>
      <div class="space-y-5">
        <p class="text-sm text-muted">
          Stáhněte šablonu a ponechte názvy sloupců v prvním řádku. Každý další řádek představuje jednoho žáka. Importuje se první list, nejvýše 1000 žáků. Prázdné řádky se přeskočí, duplicity se přidají.
        </p>
        <p class="text-sm text-muted">
          Nahrát můžete i soubor ze „Stáhnout žáky“. Sloupce Třída a Třídní učitel se ignorují: všichni žáci se přidají do vybrané třídy. Do sloupce Kurz můžete napsat název existujícího školního kurzu pro každého žáka. Když bude prázdný nebo sloupec chybí, žák se uloží bez kurzu a přiřadíte ho později ručně. Neznámý nebo nejednoznačný název kurzu import zastaví s číslem řádku; žádní žáci se v takovém případě nepřidají.
        </p>
        <UButton
          label="Stáhnout šablonu Excelu"
          icon="i-lucide-download"
          color="neutral"
          variant="outline"
          :loading="downloading"
          :disabled="downloading || busy"
          @click="downloadTemplate"
        />
        <p class="text-sm text-muted">
          Údaje můžete nechat prázdné. Chybějící jméno, příjmení, datum narození, jméno zákonného zástupce nebo jeho kontakt označí červený vykřičník. Datum pište jako DD.MM.RRRR, roli jako Leader nebo Follower a střídání partnerů jako Ano nebo Ne (prázdné znamená Ano). Telefon zadávejte jako text.
        </p>
        <UAlert
          v-if="errorMessage"
          color="error"
          :description="errorMessage"
        />
        <UFormField
          label="Soubor Excel (.xlsx, nejvýše 5 MB)"
          required
        >
          <input
            type="file"
            accept=".xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            class="block w-full text-sm file:mr-3 file:cursor-pointer file:rounded-md file:border file:border-default file:bg-elevated file:px-3 file:py-2"
            :disabled="busy"
            @change="selectFile"
          >
        </UFormField>
      </div>
    </template>
    <template #footer>
      <UButton
        label="Zrušit"
        color="neutral"
        variant="outline"
        :disabled="busy"
        @click="open = false"
      />
      <UButton
        :label="'Přidat do třídy ' + (target?.name ?? '')"
        :loading="busy"
        :disabled="busy || !file"
        @click="importStudents"
      />
    </template>
  </UModal>
</template>
