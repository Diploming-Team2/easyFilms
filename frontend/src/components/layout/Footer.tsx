import { Link } from 'react-router'
import logo from '@/assets/logo.svg'
import youtube from '@/assets/youtube.svg'
import telegram from '@/assets/telegram.svg'
import instagram from '@/assets/instagram.svg'

function Footer() {
  return (
    <footer className="border-t border-line bg-surface">
      <div className="mx-auto px-10 mt-12">
        <div className="flex flex-col justify-between gap-8 md:flex-row">
          {/* brand */}
          <div className="max-w-[350px]">
            <Link to="/" aria-label="На головну">
              <img src={logo} alt="easyFilms" width={48} height={35} />
            </Link>
            <p className="mt-3 text-sm leading-6 text-fg-secondary">
              Фільми, серіали, мультфільми та аніме в одному місці. Дивіться разом із друзями та питайте ШІ-помічника, що подивитися далі.
            </p>
          </div>

          {/* navigation columns */}
          <div className="flex flex-1 gap-50 text-sm ml-10">
            <div className="flex flex-col gap-3">
              <p className="font-bold text-fg">Розділи</p>
              <Link to="/movies" className="text-fg-secondary hover:text-fg mt-1">Фільми</Link>
              <Link to="/series" className="text-fg-secondary hover:text-fg">Серіали</Link>
              <Link to="/cartoons" className="text-fg-secondary hover:text-fg">Мультфільми</Link>
              <Link to="/anime" className="text-fg-secondary hover:text-fg">Аніме</Link>
              <Link to="/actors" className="text-fg-secondary hover:text-fg">Актори</Link>
            </div>
            <div className="flex flex-col gap-3">
              <p className="font-bold text-fg">Сервіс</p>
              <Link to="/search" className="text-fg-secondary hover:text-fg mt-1">Пошук</Link>
              <Link to="/watch-party" className="text-fg-secondary hover:text-fg">Спільний перегляд</Link>
              <Link to="/ai-assistant" className="text-fg-secondary hover:text-fg">ШІ-помічник</Link>
              <Link to="/plans" className="text-fg-secondary hover:text-fg">Тарифи</Link>
            </div>
            <div className="flex flex-col gap-3">
              <p className="font-bold text-fg">Підтримка</p>
              <Link to="/help" className="text-fg-secondary hover:text-fg mt-1">Центр допомоги</Link>
              <Link to="/contact" className="text-fg-secondary hover:text-fg">Зв’язатися з нами</Link>
              <Link to="/terms" className="text-fg-secondary hover:text-fg">Умови використання</Link>
              <Link to="/privacy" className="text-fg-secondary hover:text-fg">Політика конфіденційності</Link>
            </div>
          </div>
        </div>

        <div className="mt-10 border-t border-line">
          <div className='py-5 flex items-center justify-between text-sm text-fg-muted'>
            © {new Date().getFullYear()} easyFilms. Усі права захищено.
            <div className="flex items-center gap-4">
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