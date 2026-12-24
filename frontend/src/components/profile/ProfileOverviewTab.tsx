import { Link } from "react-router"
import { useContinueWatching, useMyList } from "@/hooks/useMediaCatalog"
import playIcon from '@/assets/profile/playIcon.svg'
import plusIcon from '@/assets/profile/plusIcon.svg'
import heartIcon from '@/assets/profile/heartIcon.svg'

function ProfileOverviewTab() {
  const { data: continueWatching = [], isLoading: loadingHistory, isError: historyError, } = useContinueWatching()
  const { data: myList = [], isLoading: loadingMyList, isError: myListError, } = useMyList()
  return (
    <div className="flex min-h-screen flex-col">
      <section>
        <h1 className="text-[22px] font-bold text-fg">Продовжити перегляд</h1>
        {loadingHistory ? (
          <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
        ) : historyError || continueWatching.length === 0 ? (
          <div className="mt-4 flex flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-surface px-6 py-8 text-center">
            <img src={playIcon} alt="Дивитись" width={56} height={56} className="justify-center" />

            <h3 className="mt-4 text-base font-bold text-fg">
              Ви ще нічого не дивилися
            </h3>
            <p className="mt-1.5 max-w-xl text-sm text-fg-muted">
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
          <div className="mt-4 grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {continueWatching.map((movie) => (
              <Link key={movie.id} to={`/movies/${movie.id}`} className="group block">
                <div className="relative aspect-video overflow-hidden rounded-xl border border-line bg-surface">
                  {movie.backdropUrl && (
                    <img
                      src={movie.backdropUrl}
                      alt={movie.title}
                      className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
                    />
                  )}
                  <div className="absolute inset-x-3 bottom-3 h-1 overflow-hidden rounded-full bg-white/15">
                    <div
                      className="h-full rounded-full bg-accent"
                      style={{ width: `${movie.progressPercent}%` }}
                    />
                  </div>
                </div>

                <p className="mt-2.5 truncate text-sm font-bold text-fg group-hover:text-accent">
                  {movie.title}
                </p>
                <p className="mt-0.5 text-xs text-fg-muted">{movie.remainingText}</p>
              </Link>
            ))}
          </div>
          )}
      </section>

      <section>
        <h1 className="text-[22px] font-bold text-fg mt-8">Мій список</h1>
        {loadingMyList ? (
          <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
        ) : myListError || myList.length === 0 ? (
          <div className="mt-4 flex flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-surface px-6 py-8 text-center">
            <img src={playIcon} alt="Плюс" width={56} height={56} className="justify-center" />

            <h3 className="mt-4 text-base font-bold text-fg">
              Список порожній
            </h3>
            <p className="mt-1.5 max-w-xl text-sm text-fg-muted">
              Додавайте фільми та серіали кнопкою «До списку», щоб не загубити їх.
            </p>
            <Link
              to="/movies"
              className="mt-6 rounded-xl bg-accent px-6 py-3 text-sm font-bold text-black transition-opacity hover:opacity-90"
            >
              Переглянути каталог
            </Link>
          </div>
        ) : (
          <div className="mt-4 grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-6">
            {myList.map((movie) => (
              <Link key={movie.id} to={`/movies/${movie.id}`} className="group block">
                <div className="aspect-[2/3] overflow-hidden rounded-xl border border-line bg-surface">
                  {movie.posterUrl && (
                    <img
                      src={movie.posterUrl}
                      alt={movie.title}
                      className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
                    />
                  )}
                </div>

                <p className="mt-2.5 truncate text-sm font-bold text-fg group-hover:text-accent">
                  {movie.title}
                </p>
                <p className="mt-0.5 text-xs text-fg-muted">
                  {movie.releaseYear} · {movie.genre}
                </p>
              </Link>
            ))}
          </div>
        )}
      </section>
      <section>
        <h1 className="text-[22px] font-bold text-fg mt-8">Підписки на акторів</h1>

      </section>
      <section>
        <h1 className="text-[22px] font-bold text-fg mt-8">Налаштування акаунта</h1>

      </section>
    </div>
  )
}

export default ProfileOverviewTab