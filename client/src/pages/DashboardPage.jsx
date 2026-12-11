import { useCallback, useEffect, useState } from 'react'
import { getTaskCounts } from '../api/tasks.js'
import { ApiError } from '../api/http.js'
import { useTaskChanged } from '../realtime/useTaskChanged.js'
import './DashboardPage.css'

function DashboardPage() {
  const [counts, setCounts] = useState(null)
  const [status, setStatus] = useState('loading')
  const [error, setError] = useState('')

  const applyCounts = useCallback((result) => {
    setCounts({
      pending: result.pending ?? 0,
      inProgress: result.inProgress ?? 0,
      completed: result.completed ?? 0,
    })
  }, [])

  const loadCounts = useCallback(
    async ({ silent = false } = {}) => {
      if (!silent) {
        setStatus('loading')
        setError('')
      }

      try {
        const result = await getTaskCounts()
        applyCounts(result)
        setStatus('ready')
        setError('')
      } catch (err) {
        if (silent) {
          return
        }

        const message =
          err instanceof ApiError ? err.message : 'Unable to load dashboard counts.'
        setError(message)
        setStatus('error')
      }
    },
    [applyCounts],
  )

  useEffect(() => {
    let cancelled = false

    async function initialLoad() {
      if (cancelled) {
        return
      }

      await loadCounts({ silent: false })
    }

    initialLoad()

    return () => {
      cancelled = true
    }
  }, [loadCounts])

  useTaskChanged(() => {
    void loadCounts({ silent: true })
  }, status === 'ready' || status === 'error')

  if (status === 'loading') {
    return (
      <section className="dashboard-page" aria-busy="true" aria-live="polite">
        <p className="dashboard-page__eyebrow">Dashboard</p>
        <p className="dashboard-page__lede">Your work at a glance.</p>
        <p className="dashboard-page__status">Loading counts…</p>
      </section>
    )
  }

  if (status === 'error') {
    return (
      <section className="dashboard-page" aria-live="polite">
        <p className="dashboard-page__eyebrow">Dashboard</p>
        <p className="dashboard-page__lede">Your work at a glance.</p>
        <p className="dashboard-page__status dashboard-page__status--error" role="alert">
          {error}
        </p>
      </section>
    )
  }

  return (
    <section className="dashboard-page" aria-labelledby="dashboard-heading">
      <p className="dashboard-page__eyebrow">Dashboard</p>
      <h1 id="dashboard-heading" className="visually-hidden">
        Dashboard
      </h1>
      <p className="dashboard-page__lede">Your work at a glance.</p>

      <div className="dashboard-page__meters" role="list">
        <div className="dashboard-page__meter dashboard-page__meter--pending" role="listitem">
          <p className="dashboard-page__value">{counts.pending}</p>
          <p className="dashboard-page__label">Pending</p>
        </div>
        <div className="dashboard-page__meter dashboard-page__meter--progress" role="listitem">
          <p className="dashboard-page__value">{counts.inProgress}</p>
          <p className="dashboard-page__label">In progress</p>
        </div>
        <div className="dashboard-page__meter dashboard-page__meter--completed" role="listitem">
          <p className="dashboard-page__value">{counts.completed}</p>
          <p className="dashboard-page__label">Completed</p>
        </div>
      </div>
    </section>
  )
}

export default DashboardPage
