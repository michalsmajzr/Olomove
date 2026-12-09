<script setup lang="ts">
import type { PublicLecturer } from '~/composables/usePublicLecturers'

defineProps<{ lecturer: PublicLecturer }>()
</script>

<template>
  <div v-for="block in [{ title: 'Něco o mně', icon: 'i-lucide-rocket', text: lecturer.aboutMe }, { title: 'Lekce', icon: 'i-lucide-bookmark', text: lecturer.lessons }]" :key="block.title" class="rounded-lg border border-slate-200 p-6 sm:p-8">
    <UIcon :name="block.icon" class="mb-3 size-7 text-orange-500" />
    <h2 class="text-xl font-semibold text-slate-900">{{ block.title }}</h2>
    <p class="mt-2 whitespace-pre-line text-lg leading-relaxed text-slate-500">{{ block.text || 'Zatím nevyplněno.' }}</p>
  </div>
  <div class="rounded-lg border border-slate-200 p-6 sm:p-8">
    <UIcon name="i-lucide-contact" class="mb-3 size-7 text-orange-500" />
    <h2 class="text-xl font-semibold text-slate-900">Kontaktní údaje</h2>
    <div class="mt-2 flex flex-col items-start text-lg text-slate-500">
      <a v-if="lecturer.email" :href="`mailto:${lecturer.email}`" class="break-all hover:text-orange-600">{{ lecturer.email }}</a>
      <a v-if="lecturer.phoneNumber" :href="`tel:${lecturer.phoneNumber.replace(/[^+\d]/g, '')}`" class="hover:text-orange-600">{{ lecturer.phoneNumber }}</a>
      <p v-if="!lecturer.email && !lecturer.phoneNumber">Zatím nevyplněno.</p>
    </div>
  </div>
</template>
