import { Link, Outlet } from 'react-router'
import logo from '../assets/logo.svg'

function PlansLayout() {
  return (
    <div className="min-h-screen px-4 pt-6 pb-16">
      <Link to="/" className="block h-11 w-fit lg:ml-6">
        <img src={logo} alt="easyFilms" width={60} height={44} />
      </Link>
      <main>
        <Outlet />
      </main>
    </div>
  )
}

export default PlansLayout
