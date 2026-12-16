import { useState } from 'react'
import { Link } from 'react-router'
import logo from '../../assets/logo.svg'
import arrowLeft from '../../assets/arrow-left.svg'
import arrowRight from '../../assets/arrow-right.svg'
import odyssey from '../../assets/posters/odyssey.jpg'
import frieren from '../../assets/posters/frieren.jpg'
import shawshank from '../../assets/posters/shawshank.jpg'
import knight from '../../assets/posters/knight.jpg'

const slides = [
  { badge: 'Хіт тижня', title: 'Одіссея', meta: '2026 · Пригоди', poster: odyssey },
  { badge: 'Аніме', title: 'Фрірен: Після кінця пригоди', meta: '2023 · Фентезі', poster: frieren },
  { badge: 'Класика', title: 'Втеча з Шоушенка', meta: '1994 · Драма', poster: shawshank },
  { badge: 'Серіал', title: 'Лицар Сімох королівств', meta: '2026 · Фентезі', poster: knight },
]

function PromoPanel() {
  const [current, setCurrent] = useState(0)
  const slide = slides[current]

  const showPrevious = () => setCurrent((current - 1 + slides.length) % slides.length)
  const showNext = () => setCurrent((current + 1) % slides.length)

  return (
    <aside className="sticky top-0 hidden h-screen w-[560px] shrink-0 flex-col border-r border-line bg-surface px-8 pt-8 pb-8 lg:flex">
      <Link to="/" aria-label="На головну">
        <img src={logo} alt="easyFilms" width={60} height={44} />
      </Link>

      <div className="relative mt-6 min-h-0 flex-1 overflow-hidden rounded-[20px] border border-line bg-surface">
        {slides.map((item, index) => (
          <img
            key={item.title}
            src={item.poster}
            alt=""
            className={`absolute inset-0 size-full object-cover transition-opacity duration-500 motion-reduce:transition-none ${
              index === current ? 'opacity-100' : 'opacity-0'
            }`}
          />
        ))}
        <div className="absolute inset-0 bg-linear-to-r from-black/80 to-transparent to-70%" />

        <button
          type="button"
          onClick={showPrevious}
          aria-label="Попередній слайд"
          className="absolute top-1/2 left-[13px] -translate-y-1/2"
        >
          <img src={arrowLeft} alt="" width={48} height={48} />
        </button>
        <button
          type="button"
          onClick={showNext}
          aria-label="Наступний слайд"
          className="absolute top-1/2 right-[13px] -translate-y-1/2"
        >
          <img src={arrowRight} alt="" width={48} height={48} />
        </button>

        <div className="absolute right-[21px] bottom-[20px] left-[29px]">
          <div key={current} className="animate-slide-in motion-reduce:animate-none">
            <span className="inline-block rounded-full bg-accent px-3 py-1.5 text-[13px] leading-4 font-bold text-on-accent">
              {slide.badge}
            </span>
            <h2 className="mt-1.5 text-[28px] leading-[34px] font-bold">{slide.title}</h2>
            <p className="mt-2 text-sm text-fg-secondary">{slide.meta}</p>
          </div>
          <div className="mt-5 flex items-center justify-between">
            <span className="text-[13px] leading-4 text-fg-muted">
              {current + 1} / {slides.length}
            </span>
            <div className="flex">
              {slides.map((item, index) => (
                <button
                  key={item.title}
                  type="button"
                  onClick={() => setCurrent(index)}
                  aria-label={`Слайд ${index + 1}: ${item.title}`}
                  className="flex h-1.5 w-7 justify-center"
                >
                  <span
                    className={
                      index === current
                        ? 'h-1.5 w-7 rounded-full bg-accent'
                        : 'h-1.5 w-2 rounded-full bg-dim'
                    }
                  />
                </button>
              ))}
            </div>
          </div>
        </div>
      </div>

      <h2 className="mt-[22px] max-w-[400px] text-[28px] leading-[34px] font-bold">
        Фільми, серіали та аніме в одному місці
      </h2>
      <p className="mt-2 max-w-[442px] leading-6 text-fg-secondary">
        Дивіться разом із друзями та питайте ШІ-помічника, що подивитися далі.
      </p>
    </aside>
  )
}

export default PromoPanel
