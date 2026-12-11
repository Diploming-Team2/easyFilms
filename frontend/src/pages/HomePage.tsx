import { Link } from 'react-router'
import { useAuthStore } from '../stores/useAuthStore'

function HomePage() {
  const user = useAuthStore((state) => state.user)
  const logout = useAuthStore((state) => state.logout)

  return (
    <main className="p-8">
      <h1 className="text-2xl font-bold">easyFilms</h1>
      {user ? (
        <div className="mt-2 flex items-center gap-4">
          <p className="text-fg-secondary">Ви увійшли як {user.email}</p>
          <button type="button" onClick={logout} className="font-bold text-accent">
            Вийти
          </button>
        </div>
      ) : (
        <div className="mt-2 flex gap-4 font-bold text-accent">
          <Link to="/login">Увійти</Link>
          <Link to="/register">Зареєструватися</Link>
        </div>
      )}
    </main>
  )
}

export default HomePage
