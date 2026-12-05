import { useCallback, useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { getCurrentProfile } from '../api/auth.js'
import { ApiError } from '../api/http.js'
import { ProfileContext } from './profileContext.js'
import { clearAccessToken } from './tokenStorage.js'

export function ProfileProvider({ children }) {
  const navigate = useNavigate()
  const [profile, setProfile] = useState(null)
  const [status, setStatus] = useState('loading')
  const [error, setError] = useState('')

  useEffect(() => {
    let cancelled = false

    async function loadProfile() {
      setStatus('loading')
      setError('')

      try {
        const result = await getCurrentProfile()
        if (cancelled) {
          return
        }
        setProfile(result)
        setStatus('ready')
      } catch (caught) {
        if (cancelled) {
          return
        }

        if (caught instanceof ApiError && caught.status === 401) {
          clearAccessToken()
          navigate('/login', { replace: true })
          return
        }

        setProfile(null)
        setError('Could not load your profile.')
        setStatus('error')
      }
    }

    loadProfile()

    return () => {
      cancelled = true
    }
  }, [navigate])

  const logout = useCallback(() => {
    clearAccessToken()
    navigate('/login', { replace: true })
  }, [navigate])

  const value = useMemo(
    () => ({
      profile,
      status,
      error,
      logout,
    }),
    [profile, status, error, logout],
  )

  return <ProfileContext.Provider value={value}>{children}</ProfileContext.Provider>
}
