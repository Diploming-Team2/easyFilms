import { Link } from "react-router"
import { useContinueWatching, useMyList } from "@/hooks/useMediaCatalog"
import { useActors } from "@/hooks/useActors"
import { useProfile } from "@/hooks/useUserProfile"
import playIcon from '@/assets/profile/playIcon.svg'
import plusIcon from '@/assets/profile/plusIcon.svg'
import heartIcon from '@/assets/profile/heartIcon.svg'
import AccordionItem from "../ui/AccordionItem"
import { DeleteAccountModal } from "./DeleteAccountModal"
import { LogoutModal } from "./LogoutModal"
import { useState } from "react"
import { getWatchProgress } from "@/utils/formatProgress"

function ProfileOverviewTab() {
  const { data: profile } = useProfile()
  const { data: continueWatching = [], isLoading: loadingHistory, isError: historyError, } = useContinueWatching()
  const { data: myList = [], isLoading: loadingMyList, isError: myListError, } = useMyList()
  const { data: favoriteActors = [], isLoading: loadingActors, isError: actorsError, } = useActors()

  const [openId, setOpenId] = useState<string | null>(null)
  const [isLogoutOpen, setIsLogoutOpen] = useState(false)
  const [isDeleteOpen, setIsDeleteOpen] = useState(false)
  const [language] = useState('Українська') //setLanguage
  const [subtitle] = useState('Українські') //setSubtitle
  const [quality] = useState('Авто') //setQuality
  const [password] = useState('Змінити') //setPassword
  const [notifications] = useState('Увімкнено') //setNotifications

  const toggle = (id: string) => {
    setOpenId((prev) => (prev === id ? null : id))
  }

  return (
    <div className="flex flex-col">
      <section>
        <h2 className="text-[22px] font-bold text-fg">Продовжити перегляд</h2>
        {loadingHistory ? (
          <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
        ) : historyError || continueWatching.length === 0 ? ( //make a component for empty state boxes, this is absurd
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
            {continueWatching.slice(0, 4).map((movie) => {
              const { progressPercent, remainingText } = getWatchProgress(
                movie.secondsWatched,
                movie.durationSeconds
              )
              return (
              <Link key={movie.id} to={`/movies/${movie.id}`} className="group block">
                <div className="relative aspect-video overflow-hidden rounded-xl border border-line bg-surface">
                  {movie.backdropUrl && (
                    <img
                      src={movie.backdropUrl}
                      alt={movie.mediaTitle}
                      className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
                    />
                  )}
                  <div className="absolute inset-x-3 bottom-3 h-1 overflow-hidden rounded-full bg-white/15">
                    <div
                      className="h-full rounded-full bg-accent"
                      style={{ width: `${progressPercent}%` }}
                    />
                  </div>
                </div>

                <p className="mt-2.5 truncate text-sm font-bold text-fg group-hover:text-accent">
                  {movie.mediaTitle}
                </p>
                <p className="mt-0.5 text-xs text-fg-muted">{remainingText}</p>
              </Link>
              )
            })}
          </div>
          )}
      </section>

      <section>
        <h2 className="text-[22px] font-bold text-fg mt-8">Мій список</h2>
        {loadingMyList ? (
          <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
        ) : myListError || myList.length === 0 ? (
          <div className="mt-4 flex flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-surface px-6 py-8 text-center">
            <img src={plusIcon} alt="Плюс" width={56} height={56} className="justify-center" />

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
            {myList.slice(0, 6).map((movie) => {
              const subtitle = [movie.releaseDate?.slice(0, 4), movie.genres?.slice(0, 2).join(' · ')].filter(Boolean).join(' · ')
              return(
              <Link key={movie.mediaItemId} to={`/movies/${movie.mediaItemId}`} className="group block">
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
                  {subtitle}
                </p>
              </Link>
              )
            })}
          </div>
        )}
      </section>
      <section>
        <h2 className="text-[22px] font-bold text-fg mt-8">Підписки на акторів</h2>
        {loadingActors ? (
          <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
        ) : actorsError || favoriteActors.length === 0 ? (
          <div className="mt-4 flex flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-surface px-6 py-8 text-center">
            <img src={heartIcon} alt="Серце" width={56} height={56} className="justify-center" />

            <h3 className="mt-4 text-base font-bold text-fg">
              Ви ще ні на кого не підписані
            </h3>
            <p className="mt-1.5 max-w-xl text-sm text-fg-muted">
              Підписуйтесь на улюблених акторів і отримуйте сповіщення про їхні нові роботи.
            </p>
            <Link
              to="/actors"
              className="mt-6 rounded-xl bg-accent px-6 py-3 text-sm font-bold text-black transition-opacity hover:opacity-90"
            >
              Знайти акторів
            </Link>
          </div>
        ) : (
          <div className="mt-4 grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-6">
            {favoriteActors.map((actor) => (
              <Link key={actor.actorId} to={`/actors/${actor.actorId}`} className="group block">
                <div className="overflow-hidden border border-line bg-surface rounded-full h-35 w-35 flex shrink-0 items-center justify-center">
                  {actor.actorImageUrl && (
                    <img
                      src={actor.actorImageUrl}
                      alt={actor.name}
                      className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
                    />
                  )}
                </div>

                <p className="mt-2.5 truncate text-sm font-bold text-fg group-hover:text-accent">
                  {actor.name}
                </p>
              </Link>
            ))}
          </div>
        )}
      </section>
      <section>
        <h2 className="text-[22px] font-bold text-fg mt-8">Налаштування акаунта</h2>
        <div className="mt-5 space-y-3">
          <AccordionItem
            badge="UA"
            title="Мова інтерфейсу"
            subtitle="Мова меню та підказок"
            value={language}
            isOpen={openId === 'language'}
            onToggle={() => toggle('language')}
          >
            <p>test</p>
          </AccordionItem>
          <AccordionItem
            badge="CC"
            title="Субтитри за замовчуванням"
            subtitle="Для фільмів і серіалів"
            value={subtitle}
            isOpen={openId === 'subtitle'}
            onToggle={() => toggle('subtitle')}
          >
            <p>test</p>
          </AccordionItem>
          <AccordionItem
            badge="HD"
            title="Якість відео"
            subtitle="Роздільна здатність відео"
            value={quality}
            isOpen={openId === 'quality'}
            onToggle={() => toggle('quality')}
          >
            <p>test</p>
          </AccordionItem>
          <AccordionItem
            badge="PW"
            title="Пароль"
            subtitle="Востаннє змінено [дата]"
            value={password}
            isOpen={openId === 'password'}
            onToggle={() => toggle('password')}
          >
            <p>test</p>
          </AccordionItem>
          <AccordionItem
            badge="NT"
            title="Сповіщення про нові серії"
            subtitle="Нові серії та роботи акторів"
            value={notifications}
            isOpen={openId === 'notifications'}
            onToggle={() => toggle('notifications')}
          >
            <p>test</p>
          </AccordionItem>
        </div>
        <div className="flex gap-3 py-5">
          <button
            type="button"
            onClick={() => setIsLogoutOpen(true)}
            className="flex h-12 w-42 items-center justify-center rounded-[10px] border border-fg text-fg text-[15px] font-bold hover:border-fg-muted"
          >
            Вийти з акаунта
          </button>
          <button
            type="button"
            onClick={() => setIsDeleteOpen(true)}
            className="flex h-12 w-42 items-center justify-center rounded-[10px] border border-danger text-danger text-[15px] font-bold hover:border-fg-muted"
          >
            Видалити акаунт
          </button>
        </div>
      </section>

      <LogoutModal open={isLogoutOpen} onOpenChange={setIsLogoutOpen} />
      <DeleteAccountModal
        open={isDeleteOpen}
        onOpenChange={setIsDeleteOpen}
        userName={profile?.userName}
      />
    </div>
  )
}

export default ProfileOverviewTab