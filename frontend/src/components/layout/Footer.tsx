import { Link } from 'react-router'
import logo from '@/assets/logo.svg'
import youtube from '@/assets/youtube.svg'
import telegram from '@/assets/telegram.svg'
import instagram from '@/assets/instagram.svg'
import { sections } from '@/lib/sections'

const columns = [
  { title: 'Розділи', links: sections },
  {
    title: 'Сервіс',
    links: [
      { label: 'Пошук', to: '/search' },
      { label: 'Спільний перегляд', to: '/watch-party' },
      { label: 'ШІ-помічник', to: '/ai-assistant' },
      { label: 'Тарифи', to: '/plans' },
    ],
  },
  {
    title: 'Підтримка',
    links: [
      { label: 'Центр допомоги', to: '/help' },
      { label: 'Зв’язатися з нами', to: '/contact' },
      { label: 'Умови використання', to: '/terms' },
      { label: 'Політика конфіденційності', to: '/privacy' },
    ],
  },
]

function Footer() {
  return (
    <footer className="border-t border-line bg-field lg:bg-surface">
      <div className="mx-auto px-4 pt-[27px] lg:px-10 lg:pt-12">
        <div className="lg:flex lg:justify-between lg:gap-8">
          {/* brand */}
          <div className="lg:max-w-[350px]">
            <Link to="/" aria-label="На головну">
              <img src={logo} alt="easyFilms" width={48} height={35} className="w-[54px] lg:w-12" />
            </Link>
            <p className="mt-3 text-[13px] leading-[1.5] text-fg-subtle lg:text-sm lg:leading-6 lg:text-fg-secondary">
              Фільми, серіали, мультфільми та аніме в одному місці. Дивіться разом із друзями та питайте ШІ-помічника, що подивитися далі.
            </p>
          </div>

          <div className="mt-[30px] border-t border-line lg:hidden">
            {columns.map((column) => (
              <details key={column.title} className="group border-b border-line">
                <summary className="flex h-[51px] cursor-pointer items-center justify-between pr-1 text-[15px] font-bold text-fg [&::-webkit-details-marker]:hidden">
                  {column.title}
                  <span aria-hidden="true" className="text-xl font-normal text-fg-subtle group-open:rotate-45">
                    +
                  </span>
                </summary>
                <div className="flex flex-col pb-3 text-sm">
                  {column.links.map((link) => (
                    <Link key={link.to} to={link.to} className="py-2 text-fg-subtle hover:text-fg">
                      {link.label}
                    </Link>
                  ))}
                </div>
              </details>
            ))}
          </div>

          {/* navigation columns */}
          <div className="ml-10 hidden flex-1 gap-50 text-sm lg:flex">
            {columns.map((column) => (
              <div key={column.title} className="flex flex-col gap-3">
                <p className="mb-1 font-bold text-fg">{column.title}</p>
                {column.links.map((link) => (
                  <Link key={link.to} to={link.to} className="text-fg-secondary hover:text-fg">
                    {link.label}
                  </Link>
                ))}
              </div>
            ))}
          </div>
        </div>

        <div className="border-line lg:mt-10 lg:border-t">
          <div className="flex items-center justify-between py-5 text-xs text-fg-subtle lg:text-sm lg:text-fg-muted">
            © {new Date().getFullYear()} easyFilms. Усі права захищено.
            <div className="hidden items-center gap-4 lg:flex">
              <img src={youtube} alt="youtube" width={50} height={50} />
              <img src={telegram} alt="telegram" width={50} height={50} />
              <img src={instagram} alt="instagram" width={50} height={50} />
              <button
                  type="button"
                  className="flex h-10 w-10 items-center justify-center rounded-xl border border-line bg-surface text-xs font-bold text-fg transition-colors hover:border-fg-muted"
              >
              UA
            </button>
            </div>
          </div>
        </div>
      </div>
    </footer>
  )
}

export default Footer