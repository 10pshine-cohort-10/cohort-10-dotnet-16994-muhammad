import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { register } from '../api/auth.js'
import { ApiError } from '../api/http.js'
import BrandLockup from '../brand/BrandLockup.jsx'
import './AuthPage.css'

function formatSignupError(caught) {
  if (!(caught instanceof ApiError)) {
    return 'Error: Could not create the account'
  }

  const detail = caught.detail || 'Could not create the account'
  return detail.startsWith('Error:') ? detail : `Error: ${detail}`
}

function SignupPage() {
  const navigate = useNavigate()
  const [fullName, setFullName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)

    try {
      await register({
        fullName: fullName.trim(),
        email: email.trim(),
        password,
      })
      navigate('/login', { replace: true })
    } catch (caught) {
      setError(formatSignupError(caught))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <aside className="auth-brand-panel">
        <BrandLockup variant="dark" size="lg" showTagline />
      </aside>

      <main className="auth-form-panel">
        <h1 className="auth-heading">Create account</h1>

        <form className="auth-form" onSubmit={handleSubmit} noValidate>
          <label className="auth-field">
            <span className="visually-hidden">Full name</span>
            <input
              type="text"
              name="fullName"
              autoComplete="name"
              placeholder="Full name"
              value={fullName}
              onChange={(event) => setFullName(event.target.value)}
              maxLength={200}
              required
            />
          </label>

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
              autoComplete="new-password"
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
            {isSubmitting ? 'Creating account…' : 'Sign up'}
          </button>
        </form>

        <p className="auth-alt">
          <Link to="/login">Log in</Link>
        </p>
      </main>
    </div>
  )
}

export default SignupPage
