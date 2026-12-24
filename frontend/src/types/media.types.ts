export interface MovieCard {
  id: string
  title: string
  posterUrl?: string | null
  releaseYear: number
  genre: string
}

export interface ContinueWatchingItem {
  id: string
  title: string
  backdropUrl?: string | null
  progressPercent: number // 0 to 100
  remainingText: string
}
