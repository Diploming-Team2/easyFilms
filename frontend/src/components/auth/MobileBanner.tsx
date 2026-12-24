import { Link } from 'react-router'
import logo from '../../assets/logo.svg'
import odyssey from '../../assets/posters/odyssey.jpg'

function MobileBanner() {
  return (
    <div className="mb-7 w-full max-w-[400px] lg:hidden">
      <Link to="/" className="block h-12 w-fit">
        <img src={logo} alt="easyFilms" className="w-[54px]" />
      </Link>
      <div className="relative h-[170px] overflow-hidden rounded-2xl">
        <img src={odyssey} alt="" className="size-full rounded-2xl border border-line object-cover" />
        <div className="absolute inset-0 bg-linear-to-b from-page/0 from-30% to-page/95" />
        <p className="absolute right-2 bottom-[31px] left-4 leading-[19px] font-bold">
          Фільми, серіали та аніме в одному місці
        </p>
      </div>
    </div>
  )
}

export default MobileBanner
