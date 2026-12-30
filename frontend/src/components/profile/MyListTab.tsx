import { useState } from "react"
import { Link } from "react-router"
import AccordionItem from "../ui/AccordionItem"
import plusIcon from "@/assets/profile/plusIcon.svg"
import { useMyList } from "@/hooks/useMediaCatalog"

function MyListTab() {
  const { data: myList = [], isLoading: loadingMyList, isError: myListError, } = useMyList()
  
  const [openId, setOpenId] = useState<string | null>(null)
  const toggle = (id: string) => {
    setOpenId((prev) => (prev === id ? null : id))
  }

  return (
    <div className="flex flex-col mb-6">
      <h1 className="text-[22px] font-bold text-fg">Мій список</h1>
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
          <div className="mt-4 space-y-3">
            {myList.map((movie) => {
              const id = String(movie.mediaItemId)
              const subtitle = [movie.releaseDate?.slice(0, 4), movie.genres?.slice(0, 2).join(' · ')].filter(Boolean).join(' · ')
              return (
                <AccordionItem
                  key={id}
                  badge={
                    movie.posterUrl ? (
                      <img
                        src={movie.posterUrl}
                        alt={movie.title}
                        className="h-full w-full object-cover object-bottom"
                      />
                    ) : null
                  }
                  title={movie.title}
                  subtitle={subtitle}
                  value={movie.score != null ? `★ ${movie.score}` : ""}
                  isOpen={openId === id}
                  onToggle={() => toggle(id)}
                >
                  <p>test</p>
                </AccordionItem>
              )
            })}
          </div>
        )}
    </div>
  )
}

export default MyListTab