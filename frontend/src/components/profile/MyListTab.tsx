import AccordionItem, { Accordion } from "../ui/AccordionItem"
import { EmptyState } from "../ui/EmptyState"
import plusIcon from "@/assets/profile/plusIcon.svg"
import { useMyList } from "@/hooks/useMediaCatalog"

function MyListTab() {
  const { data: myList = [], isLoading: loadingMyList, isError: myListError } = useMyList()

  return (
    <div className="flex flex-col mb-6">
      <h1 className="text-[22px] font-bold text-fg">Мій список</h1>
      {loadingMyList ? (
        <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
      ) : myListError || myList.length === 0 ? (
        <EmptyState
          icon={plusIcon}
          iconAlt="Плюс"
          title="Список порожній"
          description="Додавайте фільми та серіали кнопкою «До списку», щоб не загубити їх."
          actionLabel="Переглянути каталог"
          actionTo="/movies"
        />
      ) : (
        <Accordion>
          {myList.map((movie) => {
            const id = String(movie.mediaItemId)
            const subtitle = [movie.releaseDate?.slice(0, 4), movie.genres?.slice(0, 2).join(' · ')].filter(Boolean).join(' · ')
            return (
              <AccordionItem
                key={id}
                id={id}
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
              >
                <p>test</p>
              </AccordionItem>
            )
          })}
        </Accordion>
      )}
    </div>
  )
}

export default MyListTab