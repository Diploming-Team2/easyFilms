import { Link, Outlet } from 'react-router'
import logo from '../assets/logo.svg'

function PlansLayout() {
  return (
    <div className="min-h-screen px-4 pt-4 pb-8 lg:pt-6 lg:pb-16">
      <Link to="/" className="block h-10 w-fit lg:ml-6 lg:h-11">
        <img src={logo} alt="easyFilms" className="w-[54px] lg:w-[60px]" />
      </Link>
      <main>
        <Outlet />
      </main>
    </div>
  )
}

export default PlansLayout
