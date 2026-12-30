import { useState } from "react"
import { Link } from "react-router"
import AccordionItem from "../ui/AccordionItem"
import playIcon from "@/assets/profile/playIcon.svg"
import { useContinueWatching } from "@/hooks/useMediaCatalog"
import { getWatchProgress } from "@/utils/formatProgress"

function WatchHistoryTab() {
  const { data: continueWatching = [], isLoading: loadingHistory, isError: historyError, } = useContinueWatching()

  const [openId, setOpenId] = useState<string | null>(null)
  const toggle = (id: string) => {
    setOpenId((prev) => (prev === id ? null : id))
  }

  return (
    <div className="flex flex-col mb-6">
      <h1 className="text-[22px] font-bold text-fg">Історія переглядів</h1>
        {loadingHistory ? (
          <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
        ) : historyError || continueWatching.length === 0 ? (
          <div className="mt-4 flex flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-surface px-6 py-8 text-center">
            <img src={playIcon} alt="Дивитись" width={56} height={56} className="justify-center" />

            <h3 className="mt-4 text-base font-bold text-fg">
              Ви ще нічого не дивилися
            </h3>
            <p className="mt-1.5 max-w-xl text-sm text-fg-muted">
              {/* placeholder */}
              Почніть із чогось нового: фільми та серіали, які ви почали, з’являться тут,
              щоб продовжити з того ж місця.
            </p>
            <Link
              to="/movies"
              className="mt-6 rounded-xl bg-accent px-6 py-3 text-sm font-bold text-black transition-opacity hover:opacity-90"
            >
              Знайти що подивитися
            </Link>
          </div>
        ) : (
          <div className="mt-4 space-y-3">
            {continueWatching.map((movie) => {
              const id = String(movie.mediaItemId)
              const { progressPercent, remainingText } = getWatchProgress(
                movie.secondsWatched,
                movie.durationSeconds
              )
              const watchedDate = new Date(movie.lastWatchedAt).toLocaleDateString('uk-UA', {
                day: 'numeric',
                 month: 'long',
                })

              return (
                <AccordionItem
                  key={id}
                  badge={
                    movie.posterUrl ? (
                      <img
                        src={movie.posterUrl}
                        alt={movie.mediaTitle}
                        className="h-full w-full object-cover object-bottom"
                      />
                    ) : null
                  }
                  title={movie.mediaTitle}
                  subtitle={`Переглянуто ${watchedDate}`}
                  value={movie.isFinished ? "Завершено" : remainingText}
                  isOpen={openId === id}
                  onToggle={() => toggle(id)}
                >
                  <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                    {/* progress bar */}
                    <div className="w-full max-w-md">
                      <div className="h-1.5 overflow-hidden rounded-full bg-white/15">
                        <div
                          className="h-full rounded-full bg-accent"
                          style={{ width: `${progressPercent}%` }}
                        />
                      </div>
                    </div>

                    <Link
                      to={`/movies/${movie.mediaItemId}`}
                      className="inline-flex shrink-0 items-center justify-center rounded-xl bg-accent px-4 py-2 text-xs font-bold text-black transition-opacity hover:opacity-90"
                    >
                      Продовжити перегляд
                    </Link>
                  </div>
                </AccordionItem>
              )
            })}
          </div>
        )}
    </div>
  )
}

export default WatchHistoryTab