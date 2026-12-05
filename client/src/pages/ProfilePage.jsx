import { useProfile } from '../auth/useProfile.js'
import './ProfilePage.css'

function ProfilePage() {
  const { profile, status, error, logout } = useProfile()

  if (status === 'loading') {
    return (
      <section className="profile-page" aria-busy="true" aria-live="polite">
        <p className="profile-page__status">Loading profile…</p>
      </section>
    )
  }

  if (status === 'error') {
    return (
      <section className="profile-page" aria-live="polite">
        <p className="profile-page__status profile-page__status--error" role="alert">
          {error}
        </p>
      </section>
    )
  }

  return (
    <section className="profile-page" aria-labelledby="profile-heading">
      <p className="profile-page__eyebrow">Profile</p>
      <h1 id="profile-heading" className="profile-page__name">
        {profile.displayName}
      </h1>

      <dl className="profile-page__fields">
        <div className="profile-page__row">
          <dt>Name</dt>
          <dd>{profile.displayName}</dd>
        </div>
        <div className="profile-page__row">
          <dt>Email</dt>
          <dd>{profile.email}</dd>
        </div>
        <div className="profile-page__row">
          <dt>Role</dt>
          <dd>
            <span className="profile-page__role">{profile.role}</span>
          </dd>
        </div>
      </dl>

      <button className="profile-page__logout" type="button" onClick={logout}>
        Log out
      </button>
    </section>
  )
}

export default ProfilePage
