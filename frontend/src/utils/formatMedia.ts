import type { MediaItem } from '@/types/media.types'

const yearInMs = 365 * 24 * 60 * 60 * 1000

export function getMediaMeta({ releaseDate, genres }: MediaItem) {
  return [releaseDate?.slice(0, 4), ...genres.slice(0, 2)].filter(Boolean).join(' · ')
}

export function getReleaseLabel(releaseDate: string | null) {
  if (!releaseDate) return undefined

  const age = Date.now() - new Date(releaseDate).getTime()
  if (age < 0) return 'Скоро'
  if (age < yearInMs) return 'Новинка'
}
