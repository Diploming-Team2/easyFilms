import type { MediaItem } from '@/types/media.types'
import { getMediaMeta } from '@/utils/formatMedia'
import ScoreBadge from './ScoreBadge'

interface MediaCardProps {
  media: MediaItem
  label?: string
}

function MediaCard({ media, label }: MediaCardProps) {
  return (
    <article className="w-[140px] shrink-0 lg:w-[180px]">
      <div className="relative h-[200px] overflow-hidden rounded-xl border border-line bg-surface lg:h-[269px]">
        {media.posterUrl && (
          <img src={media.posterUrl} alt="" loading="lazy" className="size-full object-cover" />
        )}
        {!label && media.score !== null && <ScoreBadge score={media.score} />}
        {label && (
          <span className="absolute top-[7px] left-[7px] rounded-full bg-on-accent px-2 py-1 text-[11px] leading-3.5 font-bold lg:top-2 lg:left-2 lg:bg-accent lg:text-xs lg:leading-[15px] lg:text-on-accent">
            {label}
          </span>
        )}
      </div>
      <h3 className="mt-2.5 line-clamp-2 text-sm leading-[17px] font-bold lg:mt-2 lg:text-[15px] lg:leading-[18.75px]">
        {media.title}
      </h3>
      <p className="mt-1 text-xs leading-[15px] text-fg-subtle lg:mt-0 lg:text-[13px] lg:leading-4 lg:text-fg-secondary">
        {getMediaMeta(media)}
      </p>
      <p className="mt-1 hidden text-[13px] leading-[18.2px] text-fg-muted lg:line-clamp-3">
        {media.shortDescription}
      </p>
    </article>
  )
}

export default MediaCard
