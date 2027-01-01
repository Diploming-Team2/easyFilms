import type { ContinueWatchingItem } from '@/types/media.types'
import { getWatchProgress } from '@/utils/formatProgress'

function ContinueCard({ item }: { item: ContinueWatchingItem }) {
  const image = item.backdropUrl ?? item.posterUrl
  const { progressPercent, remainingText } = getWatchProgress(item.secondsWatched, item.durationSeconds)

  return (
    <article className="w-60 shrink-0 lg:w-[300px]">
      <div className="relative h-[135px] overflow-hidden rounded-xl border border-line bg-surface lg:h-[172px]">
        {image && <img src={image} alt="" loading="lazy" className="size-full object-cover" />}
        <div
          role="progressbar"
          aria-label={`Переглянуто: ${item.mediaTitle}`}
          aria-valuenow={progressPercent}
          className="absolute inset-x-[9px] bottom-[9px] h-1 rounded-full bg-line lg:inset-x-0 lg:bottom-0 lg:rounded-none lg:bg-transparent"
        >
          <div
            className="h-full rounded-full bg-accent lg:rounded-none"
            style={{ width: `${progressPercent}%` }}
          />
        </div>
      </div>
      <h3 className="mt-2.5 line-clamp-2 text-sm leading-[17px] font-bold lg:mt-2 lg:text-[15px] lg:leading-[18.75px]">
        {item.mediaTitle}
      </h3>
      <p className="mt-1 text-xs leading-[15px] text-fg-subtle lg:mt-0 lg:text-[13px] lg:leading-4 lg:text-fg-secondary">
        {remainingText}
      </p>
    </article>
  )
}

export default ContinueCard
