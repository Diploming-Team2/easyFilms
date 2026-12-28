import ContinueCard from '@/components/catalog/ContinueCard'
import HeroBanner from '@/components/catalog/HeroBanner'
import MediaCard from '@/components/catalog/MediaCard'
import MediaRow from '@/components/catalog/MediaRow'
import SectionChips from '@/components/catalog/SectionChips'
import TodayPicker from '@/components/catalog/TodayPicker'
import { continueWatching, heroSlides, newMovies, popularMovies } from '@/lib/moviesDemo'

function MoviesPage() {
  return (
    <div className="mx-auto max-w-[1440px] px-4 pt-[15px] pb-6 lg:px-10 lg:pt-[34px] lg:pb-16">
      <h1 className="sr-only">Фільми</h1>
      <SectionChips />
      <div className="mt-4 lg:mt-0">
        <HeroBanner slides={heroSlides} />
      </div>
      <div className="mt-2.5 lg:mt-[21px]">
        <TodayPicker />
      </div>
      <div className="mt-10 space-y-[34px] lg:mt-11 lg:space-y-[35px]">
        <MediaRow title="Продовжити перегляд">
          {continueWatching.map((movie) => (
            <ContinueCard key={movie.title} {...movie} />
          ))}
        </MediaRow>
        <MediaRow title="Популярне зараз">
          {popularMovies.map((movie) => (
            <MediaCard key={movie.title} {...movie} />
          ))}
        </MediaRow>
        <MediaRow title="Новинки">
          {newMovies.map((movie) => (
            <MediaCard key={movie.title} {...movie} />
          ))}
        </MediaRow>
      </div>
    </div>
  )
}

export default MoviesPage
