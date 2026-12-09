<script setup lang="ts">
definePageMeta({ middleware: 'teacher' })
</script>

<template>
  <div>
    <AppNavbar />
    <main><DancesSection school-only /></main>
  </div>
</template>
