export default defineNuxtRouteMiddleware(async () => {
  const config = useRuntimeConfig()
  const requestFetch = useRequestFetch()

  try {
    const currentUser = await requestFetch<{ roles: string[] }>(
      `${config.public.apiBase}/api/auth/me`,
      {
        credentials: 'include'
      }
    )

    if (!currentUser.roles.includes('Teacher')) {
      return navigateTo('/')
    }
  } catch {
    return navigateTo('/login')
  }
})
