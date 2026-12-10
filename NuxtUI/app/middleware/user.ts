// middleware to protect routes for authenticated users only
export default defineNuxtRouteMiddleware(async () => {
  const config = useRuntimeConfig()
  const requestFetch = useRequestFetch()

  try {
    await requestFetch(`${config.public.apiBase}/api/auth/me`, {
      credentials: 'include'
    })
  } catch {
    return navigateTo('/login')
  }
})
