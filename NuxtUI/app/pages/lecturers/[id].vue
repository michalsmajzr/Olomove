<script setup lang="ts">
const route = useRoute()
const { lecturers } = usePublicLecturers()
const lecturer = computed(() => lecturers.value?.find(item => item.id === route.params.id))
useHead({ title: computed(() => lecturer.value ? `${lecturer.value.name} | Olomove` : 'Lektor | Olomove') })
</script>

<template>
  <div>
    <AppNavbar />
    <main class="min-h-[calc(100svh-5rem)] bg-white">
      <div v-if="lecturer" class="grid lg:grid-cols-3">
        <LecturerPortrait :name="lecturer.name" :photo="lecturer.photo" class="detail-portrait" />
        <div class="lecturer-details lg:col-span-2">
          <h1 class="text-4xl font-bold text-slate-900 sm:text-5xl">{{ lecturer.name }}</h1>
          <LecturerInfo :lecturer="lecturer" />
        </div>
      </div>
      <div v-else class="p-12 text-center"><h1 class="mb-6 text-2xl font-bold">Lektor nebyl nalezen</h1><UButton to="/lecturers">Zpět na lektory</UButton></div>
    </main>
  </div>
</template>

<style scoped>
.detail-portrait { min-height: 32rem; height: calc(100svh - 5rem); position: sticky; top: 5rem; }
.lecturer-details { padding: 6rem 6.8vw; display: flex; flex-direction: column; gap: 3rem; }
.lecturer-details h1 { margin-bottom: -.75rem; }
@media (max-width: 1023px) { .detail-portrait { position: relative; top: auto; height: 70svh; } .lecturer-details { padding: 3rem 1.5rem; gap: 1.5rem; } .lecturer-details h1 { margin-bottom: 0; } }
</style>
