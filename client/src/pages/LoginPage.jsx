import { useState } from 'react'
import { Link } from 'react-router-dom'
import { login } from '../api/auth.js'
import { setAccessToken } from '../auth/tokenStorage.js'
import './LoginPage.css'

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
    } catch (caught) {
      void caught
      setError('Error: Invalid email or password')
      setIsSignedIn(false)
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <div className="login-page">
      <header className="login-brand-band" aria-hidden="false">
        <img
          className="login-lockup login-lockup--dark"
          src="/anjaam-lockup-on-dark.svg"
          width="280"
          height="64"
          alt=""
        />
      </header>

      <main className="login-panel">
        <img
          className="login-lockup login-lockup--light"
          src="/anjaam-lockup.svg"
          width="280"
          height="64"
          alt="Anjaam"
        />

        <p className="login-tagline">Bring every task to completion.</p>

        {isSignedIn ? (
          <p className="login-success" role="status">
            You are signed in. The session token is ready.
          </p>
        ) : (
          <form className="login-form" onSubmit={handleSubmit} noValidate>
            <label className="login-field">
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

            <label className="login-field">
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
              <p className="login-error" role="alert">
                {error}
              </p>
            ) : null}

            <button className="login-submit" type="submit" disabled={isSubmitting}>
              {isSubmitting ? 'Signing in…' : 'Log in'}
            </button>
          </form>
        )}

        {!isSignedIn ? (
          <p className="login-signup">
            <Link to="/signup">Sign up</Link>
          </p>
        ) : null}
      </main>
    </div>
  )
}

export default LoginPage
