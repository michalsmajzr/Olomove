export function authRedirect(roles: string[], linkProvider?: unknown) {
  if (linkProvider === 'google' || linkProvider === 'facebook') return `/link-account?provider=${linkProvider}`
  if (linkProvider === 'accounts') return '/link-account'
  if (roles.includes('Admin')) return '/admin/users'
  if (roles.includes('Instructor')) return '/lecturer'
  if (roles.includes('Teacher')) return '/teacher'
  if (roles.includes('User')) return '/profile'
  return '/'
}
