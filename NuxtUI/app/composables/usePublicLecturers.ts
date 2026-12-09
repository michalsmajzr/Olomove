export type PublicLecturer = {
  id: string
  name: string
  aboutMe: string | null
  lessons: string | null
  email: string | null
  phoneNumber: string | null
  photo: string | null
}

export function usePublicLecturers() {
  const { data, pending, error } = useFetch<PublicLecturer[]>('/api/lecturers', { key: 'public-lecturers', server: false })
  const lecturers = computed(() => data.value ?? [])
  return { lecturers, pending, error }
}
