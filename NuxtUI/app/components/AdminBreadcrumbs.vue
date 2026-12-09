<script setup lang="ts">
import type { BreadcrumbItem } from '@nuxt/ui'

const props = withDefaults(defineProps<{
  items?: BreadcrumbItem[]
}>(), {
  items: () => []
})

const breadcrumbs = computed<BreadcrumbItem[]>(() => [
  {
    label: 'Plánování kurzů',
    icon: 'i-lucide-calendar-days',
    to: props.items.length ? '/admin/courses' : undefined
  },
  ...props.items
])
</script>

<template>
  <UBreadcrumb
    :items="breadcrumbs"
    aria-label="Drobečková navigace"
    class="mb-4"
    :ui="{ list: 'flex-wrap' }"
  />
</template>
