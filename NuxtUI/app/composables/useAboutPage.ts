export type AboutPage = {
  id: number
  title: string
  content: string
  introImage: string | null
  updatedAt: string
}

export function useAboutPage() {
  return useFetch<AboutPage>('/api/about', { key: 'about-page', server: false })
}
