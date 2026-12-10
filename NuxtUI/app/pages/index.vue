<script setup lang="ts">
const { data: aboutData } = useAboutPage()
</script>

<template>
  <div class="bg-white">
    <AppNavbar transparent-at-top class="-mb-20" />
    <main>
      <section id="uvod" class="home-hero" :style="aboutData?.introImage ? { backgroundImage: `url(${aboutData.introImage})` } : undefined">
        <div class="home-hero-content">
          <h1 class="text-orange-500">Olomove tančíme<br>v Olomouci</h1>
          <p class="text-orange-500">Kde radost z pohybu spojuje město</p>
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
  position: relative;
  isolation: isolate;
  min-height: 100svh;
  padding: 5rem 1.5rem 2rem;
  text-align: center;
  background-color: #faf7ef;
  background-image: url('/images/home-hero.webp');
  background-size: cover;
  background-position: center bottom;
}
.home-hero::before {
  content: '';
  position: absolute;
  inset: 0;
  z-index: 0;
  pointer-events: none;
  background: linear-gradient(to bottom, rgb(255 251 242 / 94%) 0%, rgb(255 251 242 / 82%) 35%, rgb(255 251 242 / 25%) 65%, transparent 85%);
}
.home-hero-content { position: relative; z-index: 1; }
.home-hero h1, .home-hero p { font-family: Arial, Helvetica, sans-serif; }
.home-hero h1 { font-size: clamp(3rem, 6.3vw, 7rem); font-weight: 700; line-height: .9; letter-spacing: -.025em; }
.home-hero p { margin-top: .5rem; font-size: clamp(1rem, 2.1vw, 2.3rem); font-weight: 900; line-height: 1.4; text-transform: uppercase; -webkit-text-stroke: .35px currentColor; }
</style>
