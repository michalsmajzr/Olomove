// middleware to protect routes for admins only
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

    if (!currentUser.roles.includes('Admin')) {
      return navigateTo('/')
    }
  } catch {
    return navigateTo('/login')
  }
})
