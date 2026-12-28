function ScoreBadge({ score }: { score: number }) {
  return (
    <span className="absolute top-[7px] left-[7px] flex items-center gap-1 rounded-full bg-on-accent px-2 py-1 text-[11px] leading-3.5 font-bold lg:top-2 lg:left-2 lg:gap-[5px] lg:bg-black/72 lg:text-xs lg:leading-[15px]">
      <svg viewBox="0 0 10.5 10" aria-hidden="true" className="h-2.5 w-[10.5px] fill-fg lg:fill-accent">
        <path d="M5.25 0 6.75 3.45 10.5 3.8 7.65 6.3 8.5 10 5.25 8 2 10 2.85 6.3 0 3.8 3.75 3.45Z" />
      </svg>
      {score.toFixed(1)}
    </span>
  )
}

export default ScoreBadge
