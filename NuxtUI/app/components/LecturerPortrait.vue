<script setup lang="ts">
defineProps<{ name: string, photo?: string | null }>()
</script>

<template>
  <div class="portrait">
    <img v-if="photo" :src="photo" :alt="name" class="original-photo">
    <div v-else class="flex h-full items-center justify-center bg-slate-100"><UIcon name="i-lucide-user-round" class="size-24 text-slate-400" /></div>
  </div>
</template>

<style scoped>
.portrait { position: relative; overflow: hidden; }
.original-photo { height: 100%; width: 100%; object-fit: cover; }
</style>
