export interface MovieCard { // GET: api/Favorites
  mediaItemId: string
  title: string
  posterUrl?: string | null
  releaseDate: string | null
  score: number | null
  genres: string[]
}

export interface ContinueWatchingItem { // GET: api/WatchHistory
  id: string
  mediaItemId: string
  mediaTitle: string
  posterUrl?: string | null
  backdropUrl?: string | null
  durationSeconds: number
  secondsWatched: number
  isFinished: boolean
  lastWatchedAt: string
}