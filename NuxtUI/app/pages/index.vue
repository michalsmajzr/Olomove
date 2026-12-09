<script setup lang="ts">
const { data: aboutData } = useAboutPage()
</script>

<template>
  <div class="bg-white">
    <AppNavbar transparent-at-top class="-mb-20" />
    <main>
      <section id="uvod" class="home-hero" :style="aboutData?.introImage ? { backgroundImage: `url(${aboutData.introImage})` } : undefined">
        <div>
          <h1>Olomove tančíme<br>v Olomouci</h1>
          <p>Kde radost z pohybu spojuje město</p>
        </div>
      </section>
      <section id="o-nas" aria-label="O nás"><AboutSection /></section>
      <section id="lektori" aria-label="Lektoři"><LecturersSection inline-details /></section>
      <section id="nase-tance" aria-label="Naše tance"><DancesSection /></section>
      <section id="kontakty" aria-label="Kontakty"><ContactSection /></section>
    </main>
    <PublicFooter />
  </div>
</template>

<style scoped>
#kontakty { padding-bottom: clamp(3rem, 6vw, 6rem); }
#kontakty :deep(.contact-section h1) { text-align: center; margin-bottom: clamp(3.5rem, 5vw, 5rem); }
.home-hero {
  min-height: 100svh;
  padding: 7rem 1.5rem 2rem;
  text-align: center;
  background-color: #faf7ef;
  background-image: url('/images/home-hero.webp');
  background-size: cover;
  background-position: center bottom;
}
.home-hero h1 { font-size: clamp(3rem, 6.3vw, 7rem); font-weight: 800; line-height: .98; letter-spacing: -.025em; color: #e65d00; }
.home-hero p { margin-top: .5rem; font-size: clamp(1rem, 2.1vw, 2.3rem); font-weight: 800; line-height: 1.2; text-transform: uppercase; color: #bd4d00; }
</style>
