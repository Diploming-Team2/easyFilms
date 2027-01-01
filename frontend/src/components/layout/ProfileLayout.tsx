import { useState } from 'react'
import { NavLink, Outlet } from 'react-router'
import Breadcrumbs from '@/components/ui/Breadcrumbs'
import Avatar from '@/components/ui/Avatar'
import PlanCard from '@/components/profile/PlanCard'
import { EditProfileModal } from '@/components/profile/EditProfileModal'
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
    const [isEditOpen, setIsEditOpen] = useState(false)

    const displayName = profile?.displayName?.trim() || null
    const userName = profile?.userName?.trim() || null
    const email = profile?.email?.trim() || null
    const primaryName = displayName ?? userName

    const showSecondaryUserName =
      displayName !== null &&
      userName !== null &&
      userName.toLowerCase() !== email?.toLowerCase()

  return (
    <div className="mx-auto px-6 py-4">
         <div className="mx-auto px-6">
            <Breadcrumbs
                items={[
                { label: 'Головна', to: '/' },
                { label: 'Профіль' },
                ]}
            />
            <div className="mt-10 flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
            <div className="flex items-center gap-8">
              <Avatar src={profile?.profilePictureUrl} name={primaryName ?? undefined} size="lg" />
                <div>
                  <h1 className="text-3xl font-bold text-fg mt-8">
                    {primaryName ?? "[Ім'я користувача]"}
                  </h1>
                  <p className="mt-2 text-sm text-fg-muted">
                    {email ?? 'name@example.com'}
                    {showSecondaryUserName && (
                      <>
                        {' · '}@{userName}
                      </>
                    )}
                  </p>
                  <button
                      type="button"
                      onClick={() => setIsEditOpen(true)}
                      className="flex h-12 w-48 items-center justify-center rounded-xl border border-line bg-surface text-xs font-bold text-fg transition-colors hover:border-fg-muted mt-4"
                    >
                      Редагувати профіль
                  </button>
                </div>
            </div>
            <PlanCard />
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

      <EditProfileModal
        open={isEditOpen}
        onOpenChange={setIsEditOpen}
        profile={profile}
      />
    </div>
  )
}

export default ProfileLayout