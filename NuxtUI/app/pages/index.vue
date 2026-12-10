<script setup lang="ts">
const { data: aboutData } = useAboutPage()
</script>

<template>
  <div class="bg-white">
    <AppNavbar
      transparent-at-top
      class="-mb-20"
    />
    <main>
      <section
        id="uvod"
        class="relative isolate min-h-svh bg-orange-50 bg-cover bg-center px-6 pt-32 pb-8 text-center md:pt-40"
        :style="{ backgroundImage: `url(${aboutData?.introImage || '/images/home-hero.webp'})` }"
      >
        <div
          aria-hidden="true"
          class="pointer-events-none absolute inset-0 z-0 bg-linear-to-b from-orange-50/95 via-orange-50/80 to-transparent"
        />
        <div class="relative z-10 font-sans">
          <h1 class="text-5xl leading-none font-bold tracking-tight text-orange-500 md:text-8xl 2xl:text-9xl">
            Olomove tančíme<br>v Olomouci
          </h1>
          <p class="mt-2 text-base leading-snug font-black text-orange-500 uppercase md:text-2xl lg:text-3xl xl:text-4xl">
            Kde radost z pohybu spojuje město
          </p>
        </div>
      </section>
      <section
        id="o-nas"
        aria-label="O nás"
      >
        <AboutSection />
      </section>
      <section
        id="lektori"
        aria-label="Lektoři"
      >
        <LecturersSection inline-details />
      </section>
      <section
        id="nase-tance"
        aria-label="Naše tance"
      >
        <DancesSection />
      </section>
      <section
        id="kontakty"
        aria-label="Kontakty"
        class="pb-12 md:pb-16 lg:pb-24 [&_.contact-section_h1]:mb-14 [&_.contact-section_h1]:text-center lg:[&_.contact-section_h1]:mb-20"
      >
        <ContactSection />
      </section>
    </main>
    <PublicFooter />
  </div>
</template>
