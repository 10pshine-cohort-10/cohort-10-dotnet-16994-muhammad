import { NavLink, Outlet } from 'react-router-dom'
import { ProfileProvider } from '../auth/ProfileProvider.jsx'
import { useProfile } from '../auth/useProfile.js'
import BrandLockup from '../brand/BrandLockup.jsx'
import './AppShell.css'

function ShellGreeting() {
  const { profile, status } = useProfile()

  if (status === 'ready' && profile?.displayName) {
    return <p className="app-shell__greeting">Good morning, {profile.displayName}.</p>
  }

  return <p className="app-shell__greeting">Good morning.</p>
}

function AppShellFrame() {
  return (
    <div className="app-shell">
      <aside className="app-shell__sidebar" aria-label="Main">
        <div className="app-shell__brand">
          <BrandLockup variant="light" size="md" />
        </div>

        <nav className="app-shell__nav">
          <NavLink
            to="/app/dashboard"
            className={({ isActive }) =>
              isActive ? 'app-shell__link app-shell__link--active' : 'app-shell__link'
            }
            end
          >
            <svg
              className="app-shell__link-icon"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.75"
              aria-hidden="true"
            >
              <rect x="3.5" y="3.5" width="7" height="7" rx="1.25" />
              <rect x="13.5" y="3.5" width="7" height="7" rx="1.25" />
              <rect x="3.5" y="13.5" width="7" height="7" rx="1.25" />
              <rect x="13.5" y="13.5" width="7" height="7" rx="1.25" />
            </svg>
            Dashboard
          </NavLink>

          <NavLink
            to="/app/tasks"
            className={({ isActive }) =>
              isActive ? 'app-shell__link app-shell__link--active' : 'app-shell__link'
            }
            end
          >
            <svg
              className="app-shell__link-icon"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.75"
              aria-hidden="true"
            >
              <path d="M8 7h11M8 12h11M8 17h11" strokeLinecap="round" />
              <path d="M5 7h.01M5 12h.01M5 17h.01" strokeLinecap="round" />
            </svg>
            Tasks
          </NavLink>

          <NavLink
            to="/app/tasks/new"
            className={({ isActive }) =>
              isActive ? 'app-shell__link app-shell__link--active' : 'app-shell__link'
            }
          >
            <svg
              className="app-shell__link-icon"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.75"
              aria-hidden="true"
            >
              <path d="M12 5v14M5 12h14" strokeLinecap="round" />
            </svg>
            New task
          </NavLink>

          <NavLink
            to="/app/profile"
            className={({ isActive }) =>
              isActive ? 'app-shell__link app-shell__link--active' : 'app-shell__link'
            }
          >
            <svg
              className="app-shell__link-icon"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.75"
              aria-hidden="true"
            >
              <circle cx="12" cy="8" r="3.25" />
              <path d="M5.5 19.5c1.6-3.2 4-4.75 6.5-4.75s4.9 1.55 6.5 4.75" strokeLinecap="round" />
            </svg>
            Profile
          </NavLink>
        </nav>
      </aside>

      <div className="app-shell__main">
        <header className="app-shell__header">
          <ShellGreeting />
        </header>

        <div className="app-shell__content">
          <Outlet />
        </div>
      </div>
    </div>
  )
}

function AppShell() {
  return (
    <ProfileProvider>
      <AppShellFrame />
    </ProfileProvider>
  )
}

export default AppShell
