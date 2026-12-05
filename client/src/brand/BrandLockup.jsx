import './BrandLockup.css'

/**
 * Serif ANJAAM wordmark with terracotta Double-A swoosh.
 * @param {'light' | 'dark'} variant — light = Forest on cream; dark = Cream on Forest
 * @param {'md' | 'lg'} size
 */
function BrandLockup({ variant = 'light', size = 'md', showTagline = false }) {
  return (
    <div
      className={`brand-lockup brand-lockup--${variant} brand-lockup--${size}`}
      aria-label="ANJAAM"
    >
      <span className="brand-lockup__word" aria-hidden="true">
        ANJ
        <span className="brand-lockup__aa">
          AA
          <svg
            className="brand-lockup__swoosh"
            viewBox="0 0 64 16"
            preserveAspectRatio="none"
            aria-hidden="true"
          >
            <path
              d="M2 12 C18 3, 46 3, 62 12"
              fill="none"
              stroke="currentColor"
              strokeWidth="3.2"
              strokeLinecap="round"
            />
          </svg>
        </span>
        M
      </span>
      {showTagline ? (
        <p className="brand-lockup__tagline">LESS CHAOS. MORE COMPLETION.</p>
      ) : null}
    </div>
  )
}

export default BrandLockup
