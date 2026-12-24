import { NavLink, Outlet } from 'react-router'
import Breadcrumbs from '@/components/Breadcrumbs'
import Avatar from '@/components/Avatar'
import { useProfile } from '@/hooks/useUserProfile'

const tabs = [
    { label: 'Огляд', to: '/profile', end: true },
    { label: 'Мій список', to: '/profile/list' },
    { label: 'Історія', to: '/profile/history' },
    { label: 'Підписки', to: '/profile/subscriptions' },
    { label: 'Налаштування', to: '/profile/settings' },
]

function ProfileLayout() {
    const { data: profile } = useProfile()
    const name = profile?.displayName ?? profile?.userName
  return (
    <div className="mx-auto px-6 py-4">
         <div className="mx-auto px-6">
            <Breadcrumbs
                items={[
                { label: 'Головна', to: '/' },
                { label: 'Профіль' },
                ]}
            />
            <div className="flex items-center gap-8 mt-10">
                <Avatar src={profile?.ProfilePictureUrl} name={name} size="lg" />
                <div>
                  {name ? (
                    <h1 className="text-3xl font-bold text-fg mt-8">{name}</h1>
                  ) : (
                    <h1 className="text-3xl font-bold text-fg mt-8">[Ім'я користувача]</h1>
                  )}
                    {profile?.email ? (
                      <p className="mt-2 text-sm text-fg-muted">{profile.email}</p>
                    ) : (
                      <p className="mt-2 text-sm text-fg-muted">name@example.com</p>
                    )}
                    <button
                        type="button"
                        className="flex h-12 w-48 items-center justify-center rounded-xl border border-line bg-surface text-xs font-bold text-fg transition-colors hover:border-fg-muted mt-4"
                    >
                        Редагувати профіль
                    </button>
                </div>
            </div>
        </div>
      <nav className="mt-14 flex gap-6 border-b border-line">
        {tabs.map((tab) => (
          <NavLink
            key={tab.to}
            to={tab.to}
            end={tab.end}
            className={({ isActive }) =>
              `border-b-2 pb-3 text-sm font-bold transition-colors ${
                isActive
                  ? 'border-accent text-fg'
                  : 'border-transparent text-fg-secondary hover:text-fg'
              }`
            }
          >
            {tab.label}
          </NavLink>
        ))}
      </nav>

      <div className="mt-6">
        <Outlet />
      </div>
    </div>
  )
}

export default ProfileLayout