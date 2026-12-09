<script setup lang="ts">
definePageMeta({ middleware: 'teacher' })
</script>
<template><div><AppNavbar /><main class="bg-muted/30"><div class="mx-auto min-h-[calc(100vh-5rem)] max-w-7xl px-6 py-10"><UButton to="/teacher/classes" icon="i-lucide-arrow-left" color="neutral" variant="ghost" class="mb-6">Zpět na seznam tříd a žáků</UButton><h1 class="mb-8 text-3xl font-semibold tracking-tight text-highlighted">Upravit žáka</h1><TeacherStudentForm :student-id="String($route.params.id)" /></div></main></div></template>
