<script setup lang="ts">
import type { PublicLecturer } from '~/composables/usePublicLecturers'

const props = defineProps<{ inlineDetails?: boolean }>()
const lecturerLink = resolveComponent('NuxtLink')
const { lecturers, pending, error } = usePublicLecturers()
const gallery = ref<HTMLElement | null>(null)
const selectedLecturer = shallowRef<PublicLecturer | null>(null)
const detailOpen = ref(false)
let selectedTrigger: HTMLElement | null = null

function openLecturer(lecturer: PublicLecturer, event: Event) {
  if (!props.inlineDetails) return
  selectedTrigger = event.currentTarget as HTMLElement
  selectedLecturer.value = lecturer
  detailOpen.value = true
}

function restoreGalleryFocus() {
  selectedTrigger?.focus({ preventScroll: true })
}

function moveGallery(direction: number) {
  if (!gallery.value) return
  const slide = gallery.value.querySelector<HTMLElement>('.lecturer-slide')
  const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  gallery.value.scrollBy({
    left: direction * ((slide?.offsetWidth ?? gallery.value.clientWidth) + 12),
    behavior: reducedMotion ? 'instant' : 'smooth'
  })
}
</script>

<template>
  <div class="lecturer-slideshow" role="region" aria-label="Naši lektoři">
  <p v-if="pending" class="py-12 text-center text-muted" role="status">Načítání lektorů…</p>
  <p v-else-if="error" class="py-12 text-center text-muted" role="alert">Lektory se nepodařilo načíst.</p>
  <p v-else-if="!lecturers.length" class="py-12 text-center text-muted">Momentálně nejsou dostupní žádní lektoři.</p>
  <div v-if="lecturers.length > 1" class="gallery-controls" :class="{ 'gallery-controls-overflow': lecturers.length > 3 }">
    <UButton icon="i-lucide-chevron-left" aria-label="Předchozí lektor" color="neutral" variant="outline" size="lg" class="gallery-arrow" @click="moveGallery(-1)" />
    <UButton icon="i-lucide-chevron-right" aria-label="Další lektor" color="neutral" variant="outline" size="lg" class="gallery-arrow" @click="moveGallery(1)" />
  </div>
  <div v-if="lecturers.length" ref="gallery" class="lecturer-gallery" :class="{ 'gallery-centered': lecturers.length < 3, 'gallery-single': lecturers.length === 1 }" tabindex="0" aria-label="Posuvná galerie lektorů">
    <component :is="inlineDetails ? 'button' : lecturerLink" v-for="lecturer in lecturers" :key="lecturer.id" :type="inlineDetails ? 'button' : undefined" :to="inlineDetails ? undefined : `/lecturers/${lecturer.id}`" :aria-haspopup="inlineDetails ? 'dialog' : undefined" class="lecturer-slide" @click="openLecturer(lecturer, $event)">
      <LecturerPortrait :name="lecturer.name" :photo="lecturer.photo" class="slide-photo" />
      <div class="lecturer-card">
        <h2>{{ lecturer.name }}</h2>
        <p v-if="lecturer.aboutMe">{{ lecturer.aboutMe }}</p>
      </div>
    </component>
  </div>
  <UModal v-if="inlineDetails" v-model:open="detailOpen" :title="selectedLecturer?.name" :ui="{ content: 'max-w-5xl', body: 'p-0 sm:p-0' }" @after:leave="restoreGalleryFocus">
    <template #body>
      <div v-if="selectedLecturer" class="grid md:grid-cols-3">
        <LecturerPortrait :name="selectedLecturer.name" :photo="selectedLecturer.photo" class="modal-portrait md:h-full md:min-h-96" />
        <div class="space-y-6 p-6 md:col-span-2 sm:p-8">
          <LecturerInfo :lecturer="selectedLecturer" />
        </div>
      </div>
    </template>
  </UModal>
  </div>
</template>

<style scoped>
.lecturer-slideshow { position: relative; }
.gallery-controls { position: absolute; top: 50%; left: 1rem; right: 1rem; z-index: 1; display: none; justify-content: space-between; transform: translateY(-50%); pointer-events: none; }
.gallery-arrow { pointer-events: auto; border-radius: 9999px; background: white; box-shadow: 0 2px 8px #0002; }
.gallery-controls-overflow { display: flex; }
.lecturer-gallery { display: grid; grid-auto-flow: column; grid-auto-columns: calc((100% - 1.5rem) / 3); gap: .75rem; overflow-x: auto; scroll-snap-type: x mandatory; background: white; }
.gallery-centered { justify-content: center; }
.lecturer-slide { scroll-snap-align: start; }
.lecturer-slide { position: relative; display: flex; min-height: calc(100svh - 5rem); align-items: flex-end; justify-content: center; padding: 3rem 2rem 4.5rem; text-align: left; cursor: pointer; }
.slide-photo { position: absolute; inset: 0; }
.lecturer-card { position: relative; width: 100%; max-width: 24.5rem; padding: 1.75rem; border: 1px solid #e2e8f0; border-radius: .75rem; background: white; }
.lecturer-card h2 { font-size: 1.25rem; line-height: 1.5; font-weight: 600; color: #111827; }
.lecturer-card p { margin-top: .5rem; font-size: 1.125rem; line-height: 1.65; color: #64748b; }
.lecturer-slide:focus-visible { outline: 3px solid #f97316; outline-offset: -3px; }
@media (max-width: 767px) {
  .modal-portrait { width: 100%; height: auto; }
  .modal-portrait :deep(.original-photo) { display: block; width: 100%; height: auto; object-fit: contain; }
}
@media (max-width: 1023px) { .lecturer-slide { padding: 2rem 1rem; } .lecturer-card { padding: 1.25rem; } .lecturer-card p { font-size: 1rem; } }
@media (max-width: 767px) { .lecturer-gallery { grid-auto-columns: 88%; justify-content: start; } .gallery-single { justify-content: center; } .gallery-controls { display: flex; } .lecturer-slide { min-height: 42rem; } }
</style>
