import ScoreBadge from './ScoreBadge'

interface ContinueCardProps {
  title: string
  timeLeft: string
  score: number
  progress: number
  image: string
}

function ContinueCard({ title, timeLeft, score, progress, image }: ContinueCardProps) {
  return (
    <article className="w-60 shrink-0 lg:w-[300px]">
      <div className="relative h-[135px] overflow-hidden rounded-xl border border-line bg-surface lg:h-[172px]">
        <img src={image} alt="" loading="lazy" className="size-full object-cover" />
        <ScoreBadge score={score} />
        <div
          role="progressbar"
          aria-label={`Переглянуто: ${title}`}
          aria-valuenow={progress}
          className="absolute inset-x-[9px] bottom-[9px] h-1 rounded-full bg-line lg:inset-x-0 lg:bottom-0 lg:rounded-none lg:bg-transparent"
        >
          <div className="h-full rounded-full bg-accent lg:rounded-none" style={{ width: `${progress}%` }} />
        </div>
      </div>
      <h3 className="mt-2.5 text-sm leading-[17px] font-bold lg:mt-2 lg:text-[15px] lg:leading-[18.75px]">
        {title}
      </h3>
      <p className="mt-1 text-xs leading-[15px] text-fg-subtle lg:mt-0 lg:text-[13px] lg:leading-4 lg:text-fg-secondary">
        {timeLeft}
      </p>
    </article>
  )
}

export default ContinueCard
