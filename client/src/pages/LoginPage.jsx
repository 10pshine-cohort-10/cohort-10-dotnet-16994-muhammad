import { useState } from 'react'
import { Link } from 'react-router-dom'
import { login } from '../api/auth.js'
import { setAccessToken } from '../auth/tokenStorage.js'
import './AuthPage.css'

function LoginPage() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [isSignedIn, setIsSignedIn] = useState(false)

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)

    try {
      const result = await login({ email: email.trim(), password })
      setAccessToken(result.accessToken)
      setIsSignedIn(true)
    } catch {
      setError('Error: Invalid email or password')
      setIsSignedIn(false)
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <header className="auth-brand-band">
        <img
          className="auth-lockup auth-lockup--dark"
          src="/anjaam-lockup-on-dark.svg"
          width="280"
          height="64"
          alt=""
        />
      </header>

      <main className="auth-panel">
        <img
          className="auth-lockup auth-lockup--light"
          src="/anjaam-lockup.svg"
          width="280"
          height="64"
          alt="Anjaam"
        />

        <p className="auth-tagline">Bring every task to completion.</p>

        {isSignedIn ? (
          <p className="auth-success" role="status">
            You are signed in. The session token is ready.
          </p>
        ) : (
          <form className="auth-form" onSubmit={handleSubmit} noValidate>
            <label className="auth-field">
              <span className="visually-hidden">Email</span>
              <input
                type="email"
                name="email"
                autoComplete="email"
                placeholder="Email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                required
              />
            </label>

            <label className="auth-field">
              <span className="visually-hidden">Password</span>
              <input
                type="password"
                name="password"
                autoComplete="current-password"
                placeholder="Password"
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                required
              />
            </label>

            {error ? (
              <p className="auth-error" role="alert">
                {error}
              </p>
            ) : null}

            <button className="auth-submit" type="submit" disabled={isSubmitting}>
              {isSubmitting ? 'Signing in…' : 'Log in'}
            </button>
          </form>
        )}

        {!isSignedIn ? (
          <p className="auth-alt">
            <Link to="/signup">Sign up</Link>
          </p>
        ) : null}
      </main>
    </div>
  )
}

export default LoginPage
