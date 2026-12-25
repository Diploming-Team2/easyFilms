export function getWatchProgress(secondsWatched: number, durationSeconds: number) {
  if (!durationSeconds || durationSeconds <= 0) {
    return { progressPercent: 0, remainingText: '' }
  }

  const progressPercent = Math.min(100, Math.round((secondsWatched / durationSeconds) * 100))
  const remainingMinutes = Math.max(1, Math.ceil((durationSeconds - secondsWatched) / 60))

  const hours = Math.floor(remainingMinutes / 60)
  const mins = remainingMinutes % 60

  const remainingText =
    hours > 0
      ? `Залишилось ${hours} год ${mins} хв`
      : `Залишилось ${mins} хв`

  return { progressPercent, remainingText }
}