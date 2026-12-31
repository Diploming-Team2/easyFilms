import { useState } from 'react'

interface AvatarProps {
  src?: string | null
  name?: string | null
  size?: 'sm' | 'md' | 'lg'
}

const sizeClasses = {
  sm: 'h-8 w-8 text-xs',
  md: 'h-20 w-20 text-sm',
  lg: 'h-35 w-35 text-2xl',
}

function Avatar({ src, name, size = 'md' }: AvatarProps) {
  const [imgError, setImgError] = useState(false)

  const initial = name?.trim().charAt(0).toUpperCase() || '?'
  const showImage = Boolean(src) && !imgError

  return (
    <div
      className={`${sizeClasses[size]} flex shrink-0 items-center justify-center overflow-hidden 
      rounded-full border border-line bg-surface font-bold text-fg select-none`}
    >
      {showImage ? (
        <img
          src={src!}
          alt={name ? `Аватар ${name}` : 'Аватар користувача'}
          onError={() => setImgError(true)}
          className="h-full w-full object-cover"
        />
      ) : (
        <span>{initial}</span>
      )}
    </div>
  )
}

export default Avatar