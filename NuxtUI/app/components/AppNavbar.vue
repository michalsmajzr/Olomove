<script setup lang="ts">
const props = defineProps<{ transparentAtTop?: boolean }>()
const config = useRuntimeConfig()
const route = useRoute()
const isAtTop = ref(true)
const isTransparent = computed(() => props.transparentAtTop && route.path === '/' && isAtTop.value)

function updateScrollPosition() {
  isAtTop.value = window.scrollY <= 0
}
type CurrentUser = { roles: string[] }

const currentUser = useState<CurrentUser | null>('auth-user', () => null)
const isAuthLoaded = useState<boolean>('auth-loaded', () => false)

async function fetchUser() {
  try {
    currentUser.value = await $fetch<CurrentUser>(
      `${config.public.apiBase}/api/auth/me`,
      { credentials: 'include' }
    )

    await fetchCredits()
  } catch {
    currentUser.value = null
    navbarCredit.value = null
  } finally {
    isAuthLoaded.value = true
  }
}
onMounted(() => {
  fetchUser()
  if (props.transparentAtTop) {
    updateScrollPosition()
    window.addEventListener('scroll', updateScrollPosition, { passive: true })
  }
})

onBeforeUnmount(() => {
  window.removeEventListener('scroll', updateScrollPosition)
})

watch(() => route.path, () => {
  fetchUser()
})

const isLoggedIn = computed(() => currentUser.value !== null)
const isAdmin = computed(() => currentUser.value?.roles.includes('Admin') ?? false)
const isInstructor = computed(() =>
  currentUser.value?.roles.includes('Instructor') ?? false
)
const isTeacher = computed(() => currentUser.value?.roles.includes('Teacher') ?? false)

const navbarCredit = useState<number | null>(
  'olomove-credit',
  () => null
)

const creditLabel = computed(() => {
  if (navbarCredit.value === null) return 'Kredity: —'

  return `${new Intl.NumberFormat('cs-CZ').format(navbarCredit.value)} kreditů`
})

async function fetchCredits() {
  if (!currentUser.value || isAdmin.value || isInstructor.value) {
    navbarCredit.value = null
    return
  }

  try {
    const response = await $fetch<{ credit: number }>(
      `${config.public.apiBase}${isTeacher.value ? '/api/teacher/credit' : '/api/user/my-courses'}`,
      { credentials: 'include' }
    )

    navbarCredit.value = response.credit
  } catch {
    navbarCredit.value = null
  }
}

const guestMenuItems = [
  { label: 'Úvod', to: '/' },
  { label: 'O nás', to: '/about-us' },
  { label: 'Lektoři', to: '/lecturers' },
  { label: 'Naše tance', to: '/our-dances' },
  { label: 'Kontakty', to: '/contacts' }
]

const signedInMenuItems = [
  { label: 'Lektoři', to: '/lecturers' },
  { label: 'Naše tance', to: '/our-dances' },
  { label: 'Kontakty', to: '/contacts' }
]

const adminMenuItems = [
  { label: 'O nás', to: '/about-us' },
  { label: 'Uživatelé', to: '/admin/users' },
  { label: 'Plánování kurzů', to: '/admin/courses' },
  { label: 'Kontakty', to: '/contacts' }
]

const instructorMenuItems = [
  { label: 'Přehled', to: '/lecturer', exact: true },
  { label: 'Moje lekce', to: '/lecturer/lessons' },
  { label: 'Moje kurzy', to: '/lecturer/courses' },
]

const teacherMenuItems = [
  { label: 'Rozvrh', to: '/teacher', exact: true },
  { label: 'Přehled kurzů', to: '/teacher/courses' },
  { label: 'Třídy a žáci', to: '/teacher/classes' },
  { label: 'Kontakty', to: '/contacts' }
]

const roleMenu = computed(() => {
  if (route.path === '/') return guestMenuItems
  if (isAdmin.value) return adminMenuItems
  if (isInstructor.value) return instructorMenuItems
  if (isTeacher.value) return teacherMenuItems
  if (isLoggedIn.value) return signedInMenuItems
  return guestMenuItems
})

const homeSectionLinks: Record<string, string> = {
  '/': '#uvod',
  '/about-us': '#o-nas',
  '/lecturers': '#lektori',
  '/our-dances': '#nase-tance',
  '/contacts': '#kontakty'
}

const computedRole = computed(() => roleMenu.value.map(item => {
  const to = route.path === '/' ? (homeSectionLinks[item.to] ?? item.to) : item.to
  const exact = 'exact' in item && item.exact === true
  return {
    ...item,
    to,
    exactHash: to.startsWith('#'),
    active: to.includes('#')
      ? route.path === '/' && (route.hash || '#uvod') === to
      : route.path === to || (!exact && to !== '/' && route.path.startsWith(`${to}/`))
  }
}))

async function logout() {
  await $fetch(`${config.public.apiBase}/api/auth/logout`, {
    method: 'POST',
    credentials: 'include'
  })
  currentUser.value = null
  navbarCredit.value = null
  isAuthLoaded.value = false
  await navigateTo('/')
}
</script>

<template>
  <header class="sticky top-0 z-40 h-20 border-b transition-colors duration-200 motion-reduce:transition-none" :class="isTransparent ? 'border-transparent bg-transparent' : 'border-slate-200 bg-white'">
    <div class="relative mx-auto flex h-20 w-[90%] items-center justify-between">
      <NuxtLink to="/">
        <AppLogo class="h-14 pt-2 pb-4 w-auto" />
      </NuxtLink>

      <UNavigationMenu
        :items="computedRole"
        orientation="horizontal"
        class="hidden md:absolute md:left-1/2 md:flex md:-translate-x-1/2"
        :ui="{
          list: 'gap-2',
          link: 'rounded-lg px-3 py-1.5 text-sm font-medium leading-6 text-muted hover:bg-elevated hover:text-primary data-[active]:bg-elevated data-[active]:text-primary'
        }"
      />

      <div class="hidden items-center gap-5 md:flex">
        <template v-if="isLoggedIn">
          <UButton
            v-if="!isAdmin && !isInstructor"
            :label="creditLabel"
            to="/profile"
            icon="i-lucide-coins"
            color="primary"
            variant="solid"
            size="sm"
            class="cursor-pointer"
          />
          <UButton
            :to="isAdmin ? '/admin/profile' : isInstructor ? '/lecturer/profile' : '/profile'"
            icon="i-lucide-circle-user-round"
            aria-label="Můj profil"
            variant="ghost"
            color="neutral"
            class="text-highlighted hover:bg-transparent hover:opacity-80"
            :ui="{ base: 'size-6 p-0', leadingIcon: 'size-6' }"
          />
          <UButton
            icon="i-lucide-log-out"
            aria-label="Odhlášení"
            variant="ghost"
            color="neutral"
            class="cursor-pointer text-highlighted hover:bg-transparent hover:opacity-80"
            :ui="{ base: 'size-6 p-0', leadingIcon: 'size-6' }"
            @click="logout"
          />
        </template>

        <template v-else>
          <UButton
            to="https://www.instagram.com/"
            target="_blank"
            icon="i-lucide-instagram"
            aria-label="Instagram"
            variant="ghost"
            color="neutral"
            class="text-highlighted hover:bg-transparent hover:opacity-80"
            :ui="{ base: 'size-6 p-0', leadingIcon: 'size-6' }"
          />
          <UButton
            to="/login"
            icon="i-lucide-log-in"
            aria-label="Přihlášení"
            variant="ghost"
            color="neutral"
            class="text-highlighted hover:bg-transparent hover:opacity-80"
            :ui="{ base: 'size-6 p-0', leadingIcon: 'size-6' }"
          />
        </template>
      </div>

      <HamburgerMenu 
        :items="computedRole" 
        :authenticated="isLoggedIn" 
        :show-profile="true"
        @logout="logout" 
      />
    </div>
  </header>
</template>
