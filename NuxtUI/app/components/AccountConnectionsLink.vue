<script setup lang="ts">
const route = useRoute()
const router = useRouter()
const toast = useToast()

onMounted(async () => {
  if (route.query.accountLinked !== '1') return
  toast.add({ title: 'Účet byl propojený. Nyní můžete používat oba způsoby přihlášení.', color: 'success' })
  await router.replace({ query: { ...route.query, accountLinked: undefined } })
})
</script>

<template>
  <UButton
    to="/link-account"
    label="Způsoby přihlášení"
    color="neutral"
    variant="outline"
    size="sm"
    class="mt-3 cursor-pointer"
  />
</template>
