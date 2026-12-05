import './ProfilePlaceholderPage.css'

function ProfilePlaceholderPage() {
  return (
    <section className="profile-placeholder" aria-labelledby="profile-placeholder-title">
      <h1 id="profile-placeholder-title" className="profile-placeholder__title">
        Profile
      </h1>
      <p className="profile-placeholder__copy">Your account details will appear here.</p>
    </section>
  )
}

export default ProfilePlaceholderPage
