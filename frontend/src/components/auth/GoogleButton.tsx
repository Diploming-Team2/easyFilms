import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { getErrorStatus, tooManyRequestsMessage } from '../../lib/errors'
import { loadGoogleScript } from '../../lib/google'
import { useGoogleLogin } from '../../hooks/useAuth'

const clientId = import.meta.env.VITE_GOOGLE_CLIENT_ID

interface GoogleButtonProps {
  rememberMe?: boolean
}

function GoogleButton({ rememberMe = false }: GoogleButtonProps) {
  const codeClientRef = useRef<google.accounts.oauth2.CodeClient | null>(null)
  const handleCodeRef = useRef<(code: string) => void>(() => {})
  const [ready, setReady] = useState(false)
  const [error, setError] = useState('')
  const navigate = useNavigate()
  const googleLogin = useGoogleLogin()

  useEffect(() => {
    handleCodeRef.current = (code) => {
      googleLogin.mutate(
        { code, rememberMe },
        {
          onSuccess: () => navigate('/'),
          onError: (error) => {
            const status = getErrorStatus(error)
            if (status === 403) {
              setError('Акаунт заблоковано')
            } else if (status === 429) {
              setError(tooManyRequestsMessage)
            } else {
              setError('Не вдалося увійти через Google. Спробуйте ще раз.')
            }
          },
        },
      )
    }
  })

  useEffect(() => {
    if (!clientId) {
      return
    }

    loadGoogleScript()
      .then(() => {
        codeClientRef.current = google.accounts.oauth2.initCodeClient({
          client_id: clientId,
          scope: 'openid email profile',
          ux_mode: 'popup',
          callback: (response) => {
            if (response.code) {
              handleCodeRef.current(response.code)
            }
          },
        })
        setReady(true)
      })
      .catch(() => setError('Не вдалося завантажити вхід через Google'))
  }, [])

  const handleClick = () => {
    setError('')
    codeClientRef.current?.requestCode()
  }

  return (
    <>
      <div className="mt-[18px] flex items-center gap-3">
        <span className="h-px flex-1 bg-line" />
        <span className="text-[13px] leading-4 text-fg-muted">або</span>
        <span className="h-px flex-1 bg-line" />
      </div>

      <button
        type="button"
        onClick={handleClick}
        disabled={!ready || googleLogin.isPending}
        title={clientId ? undefined : 'Скоро буде доступно'}
        className="mt-[19px] h-12 w-full rounded-[10px] border border-line-strong font-bold hover:border-fg-muted disabled:cursor-not-allowed"
      >
        {googleLogin.isPending ? 'Вхід…' : 'Продовжити з Google'}
      </button>

      {error && <p className="mt-2 text-center text-sm text-danger">{error}</p>}
    </>
  )
}

export default GoogleButton
