import { useRef, useState } from 'react'
import type { TouchEvent } from 'react'
import arrowLeft from '@/assets/arrow-left.svg'
import arrowRight from '@/assets/arrow-right.svg'
import type { MediaItem } from '@/types/media.types'
import { getMediaMeta, getReleaseLabel } from '@/utils/formatMedia'

const minSwipeDistance = 40

function HeroBanner({ slides }: { slides: MediaItem[] }) {
  const [current, setCurrent] = useState(0)
  const touchStartX = useRef(0)
  const slide = slides[current]

  const showPrevious = () => setCurrent((current - 1 + slides.length) % slides.length)
  const showNext = () => setCurrent((current + 1) % slides.length)

  const handleTouchStart = (event: TouchEvent) => {
    touchStartX.current = event.touches[0].clientX
  }

  const handleTouchEnd = (event: TouchEvent) => {
    const distance = event.changedTouches[0].clientX - touchStartX.current
    if (distance > minSwipeDistance) showPrevious()
    if (distance < -minSwipeDistance) showNext()
  }

  return (
    <section aria-label="Рекомендовані фільми" className="relative">
      <div
        onTouchStart={handleTouchStart}
        onTouchEnd={handleTouchEnd}
        className="relative h-[440px] overflow-hidden rounded-2xl border border-line bg-surface lg:h-[522px] lg:rounded-[20px]"
      >
        {slides.map((item, index) => (
          <img
            key={item.id}
            src={item.backdropUrl ?? undefined}
            alt=""
            className={`absolute inset-0 size-full object-cover object-[50%_25%] transition-opacity duration-500 motion-reduce:transition-none ${
              index === current ? 'opacity-100' : 'opacity-0'
            }`}
          />
        ))}
        <div className="absolute inset-0 bg-linear-to-b from-page/0 from-35% to-page/96 lg:bg-linear-to-r lg:from-black/80 lg:from-0% lg:to-transparent lg:to-70%" />

        <div
          key={current}
          className="absolute inset-x-[15px] top-[211px] animate-slide-in motion-reduce:animate-none lg:inset-x-auto lg:top-auto lg:bottom-[136px] lg:left-16 lg:w-[560px]"
        >
          <span className="block w-fit rounded-full bg-accent px-2.5 py-1 text-xs font-bold text-on-accent lg:px-3 lg:py-1.5 lg:text-[13px]">
            {getReleaseLabel(slide.releaseDate) ?? 'Популярне'}
          </span>
          <h2 className="mt-2.5 line-clamp-2 text-[30px] leading-9 font-bold lg:mt-3.5 lg:text-[52px] lg:leading-[54.6px]">
            {slide.title}
          </h2>
          <p className="mt-1.5 text-[13px] leading-4 text-fg-secondary lg:mt-[18px] lg:text-sm lg:leading-[17px]">
            {getMediaMeta(slide)}
          </p>
          <p className="mt-4 hidden leading-6 text-fg-secondary lg:line-clamp-3">
            {slide.shortDescription}
          </p>
        </div>

        <div className="absolute inset-x-[15px] bottom-[15px] flex gap-2 text-[15px] leading-[18px] font-bold lg:right-auto lg:bottom-[72px] lg:left-16 lg:gap-3 lg:text-base">
          <button
            type="button"
            className="h-11 flex-1 rounded-[10px] bg-accent text-on-accent transition-opacity hover:opacity-90 lg:h-12 lg:flex-none lg:px-6"
          >
            Дивитися
          </button>
          <button
            type="button"
            className="h-11 w-[148px] rounded-[10px] border border-line transition-colors hover:border-fg-muted lg:h-12 lg:w-auto lg:border-[#5a5a68] lg:bg-black/55 lg:px-[23px]"
          >
            Детальніше
          </button>
        </div>

        <button
          type="button"
          onClick={showPrevious}
          aria-label="Попередній слайд"
          className="absolute top-1/2 left-3 hidden -translate-y-1/2 lg:block"
        >
          <img src={arrowLeft} alt="" width={48} height={48} />
        </button>
        <button
          type="button"
          onClick={showNext}
          aria-label="Наступний слайд"
          className="absolute top-1/2 right-3 hidden -translate-y-1/2 lg:block"
        >
          <img src={arrowRight} alt="" width={48} height={48} />
        </button>

        <span className="absolute bottom-[20px] left-7 hidden text-[13px] leading-4 text-fg-muted lg:block">
          {current + 1} / {slides.length}
        </span>
      </div>

      <div className="mt-2 flex h-[18px] justify-center lg:absolute lg:right-[21px] lg:bottom-[18px] lg:mt-0">
        {slides.map((item, index) => (
          <button
            key={item.id}
            type="button"
            onClick={() => setCurrent(index)}
            aria-label={`Слайд ${index + 1}: ${item.title}`}
            aria-current={index === current}
            className="flex items-center justify-center px-0.5 lg:w-7 lg:px-0"
          >
            <span
              className={`h-1.5 rounded-full ${
                index === current ? 'w-[18px] bg-accent lg:w-7' : 'w-1.5 bg-line lg:w-2 lg:bg-dim'
              }`}
            />
          </button>
        ))}
      </div>
    </section>
  )
}

export default HeroBanner
