import CatalogSkeleton from '@/components/catalog/CatalogSkeleton'
import ContinueCard from '@/components/catalog/ContinueCard'
import HeroBanner from '@/components/catalog/HeroBanner'
import MediaCard from '@/components/catalog/MediaCard'
import MediaRow from '@/components/catalog/MediaRow'
import SectionChips from '@/components/catalog/SectionChips'
import TodayPicker from '@/components/catalog/TodayPicker'
import { EmptyState } from '@/components/ui/EmptyState'
import { useContinueWatching, useMediaList } from '@/hooks/useMediaCatalog'
import { getReleaseLabel } from '@/utils/formatMedia'

function MoviesPage() {
  const popular = useMediaList('Movie', 'score')
  const newest = useMediaList('Movie')
  const { data: history = [] } = useContinueWatching()

  const popularMovies = popular.data ?? []
  const newMovies = newest.data ?? []
  const unfinished = history.filter((item) => !item.isFinished)
  const slides = popularMovies.filter((movie) => movie.backdropUrl).slice(0, 4)

  const isLoading = popular.isPending || newest.isPending
  const isError = popular.isError || newest.isError

  const retry = () => {
    popular.refetch()
    newest.refetch()
  }

  return (
    <div className="mx-auto max-w-[1440px] px-4 pt-[15px] pb-6 lg:px-10 lg:pt-[34px] lg:pb-16">
      <h1 className="sr-only">Фільми</h1>
      <SectionChips />

      {isError ? (
        <EmptyState
          title="Не вдалося завантажити фільми"
          description="Перевірте з’єднання з інтернетом і спробуйте ще раз."
          actionLabel="Спробувати ще раз"
          onAction={retry}
        />
      ) : isLoading ? (
        <CatalogSkeleton />
      ) : newMovies.length === 0 ? (
        <EmptyState title="Фільмів поки немає" description="Незабаром тут з’являться нові фільми." />
      ) : (
        <>
          {slides.length > 0 && (
            <div className="mt-4 lg:mt-0">
              <HeroBanner key={slides.map((movie) => movie.id).join()} slides={slides} />
            </div>
          )}
          <div className="mt-2.5 lg:mt-[21px]">
            <TodayPicker />
          </div>
          <div className="mt-10 space-y-[34px] lg:mt-11 lg:space-y-[35px]">
            {unfinished.length > 0 && (
              <MediaRow title="Продовжити перегляд">
                {unfinished.map((item) => (
                  <ContinueCard key={item.id} item={item} />
                ))}
              </MediaRow>
            )}
            <MediaRow title="Популярне зараз">
              {popularMovies.map((movie) => (
                <MediaCard key={movie.id} media={movie} />
              ))}
            </MediaRow>
            <MediaRow title="Новинки">
              {newMovies.map((movie) => (
                <MediaCard key={movie.id} media={movie} label={getReleaseLabel(movie.releaseDate)} />
              ))}
            </MediaRow>
          </div>
        </>
      )}
    </div>
  )
}

export default MoviesPage
