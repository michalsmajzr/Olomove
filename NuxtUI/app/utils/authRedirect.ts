export function authRedirect(roles: string[]) {
  if (roles.includes('Admin')) return '/admin/users'
  if (roles.includes('Instructor')) return '/lecturer'
  if (roles.includes('Teacher')) return '/teacher'
  if (roles.includes('User')) return '/profile'
  return '/'
}
