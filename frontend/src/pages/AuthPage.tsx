import { Navigate, Outlet, useLocation } from 'react-router'
import MobileBanner from '../components/auth/MobileBanner'
import PromoPanel from '../components/auth/PromoPanel'
import { useAuthStore } from '../stores/useAuthStore'

function AuthPage() {
  const token = useAuthStore((state) => state.token)
  const location = useLocation()

  if (token) {
    return <Navigate to={location.state?.from ?? '/'} replace />
  }

  return (
    <div className="flex min-h-screen">
      <PromoPanel />
      <main className="flex flex-1 flex-col items-center px-4 pt-4 pb-8 lg:justify-center lg:py-10">
        <MobileBanner />
        <Outlet />
      </main>
    </div>
  )
}

export default AuthPage
