import { Link, NavLink } from 'react-router'
import logo from '@/assets/logo.svg'
import searchIcon from '@/assets/searchIcon.svg'
import watchPartyIcon from '@/assets/watchPartyIcon.svg'
import aiAssistantIcon from '@/assets/aiAssistantIcon.svg'
import profileIcon from '@/assets/profileIcon.svg'
import { useAuthStore } from '@/stores/useAuthStore'
import { useProfile } from '@/hooks/useUserProfile'
import Avatar from '@/components/ui/Avatar'
import { sections } from '@/lib/sections'

function Header() {
  const token = useAuthStore((state) => state.token)
  const { data: profile } = useProfile()

  return (
    <header className="sticky top-0 z-50 border-b border-line bg-bg/95 backdrop-blur">
      <div className="mx-auto flex h-[72px] items-center justify-between gap-4 px-6">
        {/* Logo + Search + Watch Party */}
        <div className="flex items-center gap-6">
          <Link to="/" aria-label="На головну" className="shrink-0">
            <img src={logo} alt="easyFilms" width={48} height={35} />
          </Link>
        </div>

        {/* Category Pill */}
        <div className='flex gap-4'>
          <Link
            to="/search"
            className="flex items-center gap-2 text-sm text-fg-secondary transition-colors hover:text-fg"
          >
            <img src={searchIcon} alt="Пошук" width={10} height={10} />
            <span>Пошук</span>
          </Link>

          <Link
            to="/watch-party"
            className="hidden items-center gap-2 text-sm text-fg-secondary transition-colors hover:text-fg md:flex"
          >
            <img src={watchPartyIcon} alt="Спільний перегляд" width={10} height={10} />
            <span>Спільний перегляд</span>
          </Link>
          <nav className="hidden items-center gap-1 rounded-full border border-line bg-surface px-2 py-1.5 lg:flex">
            {sections.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) =>
                  `rounded-full px-3.5 py-1.5 text-sm transition-colors ${
                    isActive
                      ? 'bg-accent font-bold text-on-accent'
                      : 'text-fg-secondary hover:bg-line/50 hover:text-fg'
                  }`
                }
              >
                {item.label}
              </NavLink>
            ))}
          </nav>
        </div>

        {/* AI Assistant + Language + Profile */}
        <div className="flex items-center gap-3">
          <Link
            to="/ai-assistant"
            className="flex h-10 items-center gap-2 rounded-full bg-accent px-4 text-sm font-bold text-on-accent transition hover:brightness-110"
          >
            <img src={aiAssistantIcon} alt="ШІ-помічник" width={20} height={20} />
            <span>ШІ-помічник</span>
          </Link>

          <button
            type="button"
            className="flex h-10 w-10 items-center justify-center rounded-xl border border-line bg-surface text-xs font-bold text-fg transition-colors hover:border-fg-muted"
          >
            UA
          </button>

          <Link to={token ? '/profile' : '/login'} aria-label={token ? 'Профіль' : 'Увійти'}>
            {token ? (
            <Avatar src={profile?.profilePictureUrl} name={profile?.displayName ?? profile?.userName} size="md" />
          ) : (
            <div className="flex h-10 w-10 items-center justify-center rounded-full border border-line bg-surface text-fg transition-colors hover:border-fg-muted">
              <img src={profileIcon} alt="Профіль" width={20} height={20} />
            </div>
          )}
        </Link>
        </div>
      </div>
    </header>
  )
}

export default Header