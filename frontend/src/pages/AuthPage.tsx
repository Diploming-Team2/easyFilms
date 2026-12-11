import { Navigate, Outlet } from 'react-router'
import PromoPanel from '../components/auth/PromoPanel'
import { useAuthStore } from '../stores/useAuthStore'

function AuthPage() {
  const token = useAuthStore((state) => state.token)

  if (token) {
    return <Navigate to="/" replace />
  }

  return (
    <div className="flex min-h-screen">
      <PromoPanel />
      <main className="flex flex-1 items-center justify-center px-4 py-10">
        <Outlet />
      </main>
    </div>
  )
}

export default AuthPage
