let configurationQueue: Promise<void> = Promise.resolve()

// Anonymous configuration requests can each issue a new antiforgery cookie.
// Serialize them so both providers receive tokens for the same stored cookie.
export function loadAuthConfiguration<T>(url: string): Promise<T> {
  const request = configurationQueue.then(() => $fetch<T>(url, { credentials: 'include' }))
  configurationQueue = request.then(() => {}, () => {})
  return request
}
