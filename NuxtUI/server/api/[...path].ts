export default defineEventHandler((event) => {
  const config = useRuntimeConfig(event)
  const target = config.apiProxyTarget.replace(/\/+$/, '')

  return proxyRequest(event, `${target}${event.path}`)
})
