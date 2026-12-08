import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { exportTasks, importTasks, listTasks } from '../api/tasks.js'
import { listCategories } from '../api/categories.js'
import { listAccounts } from '../api/users.js'
import { ApiError } from '../api/http.js'
import { useProfile } from '../auth/useProfile.js'
import { useTaskChanged } from '../realtime/useTaskChanged.js'
import { formatDueDate } from '../lib/dueDate.js'
import './TaskListPage.css'

const STATUS_OPTIONS = [
  { value: '', label: 'All statuses' },
  { value: '0', label: 'Pending' },
  { value: '1', label: 'In progress' },
  { value: '2', label: 'Completed' },
]

const PRIORITY_OPTIONS = [
  { value: '', label: 'All priorities' },
  { value: '0', label: 'Low' },
  { value: '1', label: 'Medium' },
  { value: '2', label: 'High' },
]

const STATUS_LABELS = {
  0: 'Pending',
  1: 'In progress',
  2: 'Completed',
}

const PRIORITY_LABELS = {
  0: 'Low',
  1: 'Medium',
  2: 'High',
}

const PRIORITY_CLASS = {
  0: 'task-list__priority-dot--low',
  1: 'task-list__priority-dot--medium',
  2: 'task-list__priority-dot--high',
}

function emptyFilters() {
  return {
    search: '',
    status: '',
    priority: '',
    categoryId: '',
    dueDateFrom: '',
    dueDateTo: '',
    assigneeId: '',
  }
}

function toIsoDateStart(value) {
  return value ? `${value}T00:00:00.000Z` : undefined
}

function toIsoDateEnd(value) {
  return value ? `${value}T23:59:59.999Z` : undefined
}

function buildQuery(filters, page) {
  return {
    page,
    search: filters.search.trim() || undefined,
    status: filters.status === '' ? undefined : Number(filters.status),
    priority: filters.priority === '' ? undefined : Number(filters.priority),
    categoryId: filters.categoryId || undefined,
    dueDateFrom: toIsoDateStart(filters.dueDateFrom),
    dueDateTo: toIsoDateEnd(filters.dueDateTo),
    assigneeId: filters.assigneeId || undefined,
  }
}

function collectImportErrors(errors) {
  if (!errors || typeof errors !== 'object') {
    return []
  }

  return Object.entries(errors).flatMap(([key, messages]) => {
    if (!Array.isArray(messages)) {
      return []
    }

    return messages.map((message) => `${key}: ${message}`)
  })
}

function triggerDownload(blob, fileName) {
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = fileName
  document.body.appendChild(anchor)
  anchor.click()
  anchor.remove()
  URL.revokeObjectURL(url)
}

function TaskListPage() {
  const { profile, status: profileStatus, error: profileError, logout } = useProfile()
  const isAdmin = profile?.role === 'Admin'
  const fileInputRef = useRef(null)
  const listRequestIdRef = useRef(0)

  const [draftFilters, setDraftFilters] = useState(emptyFilters)
  const [appliedFilters, setAppliedFilters] = useState(emptyFilters)
  const [page, setPage] = useState(1)
  const [categories, setCategories] = useState([])
  const [accounts, setAccounts] = useState([])
  const [items, setItems] = useState([])
  const [totalCount, setTotalCount] = useState(0)
  const [pageSize, setPageSize] = useState(20)
  const [listStatus, setListStatus] = useState('loading')
  const [listError, setListError] = useState('')
  const [actionError, setActionError] = useState('')
  const [importErrors, setImportErrors] = useState([])
  const [importNotice, setImportNotice] = useState('')
  const [isExporting, setIsExporting] = useState(false)
  const [isImporting, setIsImporting] = useState(false)

  const assigneeNames = useMemo(() => {
    const map = new Map()
    accounts.forEach((account) => {
      map.set(account.id, account.displayName || account.email)
    })
    if (profile?.id) {
      map.set(profile.id, profile.displayName)
    }
    return map
  }, [accounts, profile])

  useEffect(() => {
    if (profileStatus !== 'ready') {
      return
    }

    let cancelled = false

    async function loadLookups() {
      try {
        const [categoryList, accountList] = await Promise.all([
          listCategories(),
          isAdmin ? listAccounts() : Promise.resolve([]),
        ])

        if (cancelled) {
          return
        }

        setCategories(Array.isArray(categoryList) ? categoryList : [])
        setAccounts(Array.isArray(accountList) ? accountList : [])
      } catch {
        if (!cancelled) {
          setCategories([])
          setAccounts([])
        }
      }
    }

    loadLookups()

    return () => {
      cancelled = true
    }
  }, [profileStatus, isAdmin])

  const loadList = useCallback(
    async ({ silent = false } = {}) => {
      const requestId = ++listRequestIdRef.current

      if (!silent) {
        setListStatus('loading')
        setListError('')
      }

      try {
        const result = await listTasks(buildQuery(appliedFilters, page))
        if (requestId !== listRequestIdRef.current) {
          return
        }

        const nextTotal = result?.totalCount ?? 0
        const nextPageSize = result?.pageSize ?? 20
        const lastPage = Math.max(1, Math.ceil(nextTotal / nextPageSize) || 1)

        setTotalCount(nextTotal)
        setPageSize(nextPageSize)

        if (page > lastPage) {
          setPage(lastPage)
          setListStatus('ready')
          setListError('')
          return
        }

        setItems(Array.isArray(result?.items) ? result.items : [])
        setListStatus('ready')
        setListError('')
      } catch (err) {
        if (requestId !== listRequestIdRef.current) {
          return
        }

        if (silent) {
          return
        }

        setListError(
          err instanceof ApiError ? err.message : 'Unable to load tasks.',
        )
        setListStatus('error')
      }
    },
    [appliedFilters, page],
  )

  useEffect(() => {
    if (profileStatus !== 'ready') {
      return
    }

    let cancelled = false

    async function initialLoad() {
      if (cancelled) {
        return
      }

      await loadList({ silent: false })
    }

    initialLoad()

    return () => {
      cancelled = true
    }
  }, [profileStatus, loadList])

  useTaskChanged(() => {
    if (profileStatus !== 'ready') {
      return
    }

    void loadList({ silent: true })
  }, profileStatus === 'ready')

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize) || 1)
  const rangeStart = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const rangeEnd = Math.min(page * pageSize, totalCount)

  function updateDraft(field, value) {
    setDraftFilters((current) => ({ ...current, [field]: value }))
  }

  function handleApply(event) {
    event.preventDefault()
    setAppliedFilters({ ...draftFilters })
    setPage(1)
  }

  async function handleExport() {
    setActionError('')
    setIsExporting(true)

    try {
      const query = buildQuery(appliedFilters, 1)
      delete query.page
      const { blob, fileName } = await exportTasks(query)
      triggerDownload(blob, fileName || 'tasks.csv')
    } catch (err) {
      setActionError(
        err instanceof ApiError ? err.message : 'Unable to export tasks.',
      )
    } finally {
      setIsExporting(false)
    }
  }

  function handleImportClick() {
    setActionError('')
    setImportNotice('')
    fileInputRef.current?.click()
  }

  async function handleImportChange(event) {
    const file = event.target.files?.[0]
    event.target.value = ''

    if (!file) {
      return
    }

    setIsImporting(true)
    setActionError('')
    setImportErrors([])
    setImportNotice('')

    try {
      const result = await importTasks(file)
      setImportNotice(
        `Imported ${result?.importedCount ?? 0} task${result?.importedCount === 1 ? '' : 's'}.`,
      )
      setPage(1)
      setAppliedFilters((current) => ({ ...current }))
    } catch (err) {
      if (err instanceof ApiError && err.errors) {
        const messages = collectImportErrors(err.errors)
        setImportErrors(
          messages.length > 0 ? messages : [err.message || 'Import failed.'],
        )
      } else {
        setImportErrors([
          err instanceof ApiError ? err.message : 'Unable to import tasks.',
        ])
      }
    } finally {
      setIsImporting(false)
    }
  }

  if (profileStatus === 'error') {
    return (
      <section className="task-list" aria-live="polite">
        <p className="task-list__eyebrow">Tasks</p>
        <p className="task-list__banner task-list__banner--error" role="alert">
          {profileError || 'Could not load your profile.'}
        </p>
        <button
          type="button"
          className="task-list__btn task-list__btn--secondary"
          onClick={logout}
        >
          Sign out
        </button>
      </section>
    )
  }

  if (profileStatus !== 'ready') {
    return (
      <section className="task-list" aria-busy="true" aria-live="polite">
        <p className="task-list__eyebrow">Tasks</p>
        <p className="task-list__lede">Loading tasks…</p>
      </section>
    )
  }

  return (
    <section className="task-list" aria-labelledby="task-list-heading">
      <div className="task-list__header">
        <div className="task-list__intro">
          <p className="task-list__eyebrow">Tasks</p>
          <h1 id="task-list-heading" className="visually-hidden">
            Tasks
          </h1>
          <p className="task-list__lede">All work you can act on.</p>
        </div>

        <div className="task-list__actions">
          <Link to="/app/tasks/new" className="task-list__btn task-list__btn--primary">
            New task
          </Link>
          <button
            type="button"
            className="task-list__btn task-list__btn--secondary"
            onClick={handleExport}
            disabled={isExporting || isImporting}
          >
            {isExporting ? 'Exporting…' : 'Export'}
          </button>
          <button
            type="button"
            className="task-list__btn task-list__btn--secondary"
            onClick={handleImportClick}
            disabled={isExporting || isImporting}
          >
            {isImporting ? 'Importing…' : 'Import'}
          </button>
          <input
            ref={fileInputRef}
            type="file"
            accept=".csv,text/csv"
            className="visually-hidden"
            tabIndex={-1}
            aria-hidden="true"
            onChange={handleImportChange}
          />
        </div>
      </div>

      {actionError ? (
        <p className="task-list__banner task-list__banner--error" role="alert">
          {actionError}
        </p>
      ) : null}

      {importNotice ? (
        <p className="task-list__banner task-list__banner--success" role="status">
          {importNotice}
        </p>
      ) : null}

      {importErrors.length > 0 ? (
        <div className="task-list__import-errors" role="alert">
          <p className="task-list__import-errors-title">Import failed. Nothing was written.</p>
          <ul>
            {importErrors.map((message) => (
              <li key={message}>{message}</li>
            ))}
          </ul>
        </div>
      ) : null}

      <form className="task-list__filters" onSubmit={handleApply}>
        <label className="task-list__filter task-list__filter--search">
          <span className="visually-hidden">Search</span>
          <input
            type="search"
            placeholder="Search…"
            value={draftFilters.search}
            onChange={(event) => updateDraft('search', event.target.value)}
          />
        </label>

        <label className="task-list__filter">
          <span className="visually-hidden">Status</span>
          <select
            value={draftFilters.status}
            onChange={(event) => updateDraft('status', event.target.value)}
          >
            {STATUS_OPTIONS.map((option) => (
              <option key={option.label} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </label>

        <label className="task-list__filter">
          <span className="visually-hidden">Priority</span>
          <select
            value={draftFilters.priority}
            onChange={(event) => updateDraft('priority', event.target.value)}
          >
            {PRIORITY_OPTIONS.map((option) => (
              <option key={option.label} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </label>

        <label className="task-list__filter">
          <span className="visually-hidden">Category</span>
          <select
            value={draftFilters.categoryId}
            onChange={(event) => updateDraft('categoryId', event.target.value)}
          >
            <option value="">All categories</option>
            {categories.map((category) => (
              <option key={category.id} value={category.id}>
                {category.name}
              </option>
            ))}
          </select>
        </label>

        <label className="task-list__filter">
          <span className="task-list__filter-label">Due from</span>
          <input
            type="date"
            value={draftFilters.dueDateFrom}
            onChange={(event) => updateDraft('dueDateFrom', event.target.value)}
          />
        </label>

        <label className="task-list__filter">
          <span className="task-list__filter-label">Due to</span>
          <input
            type="date"
            value={draftFilters.dueDateTo}
            onChange={(event) => updateDraft('dueDateTo', event.target.value)}
          />
        </label>

        {isAdmin ? (
          <label className="task-list__filter">
            <span className="visually-hidden">Assignee</span>
            <select
              value={draftFilters.assigneeId}
              onChange={(event) => updateDraft('assigneeId', event.target.value)}
            >
              <option value="">All assignees</option>
              {accounts.map((account) => (
                <option key={account.id} value={account.id}>
                  {account.displayName || account.email}
                </option>
              ))}
            </select>
          </label>
        ) : null}

        <button type="submit" className="task-list__btn task-list__btn--apply">
          Apply
        </button>
      </form>

      {listStatus === 'loading' ? (
        <p className="task-list__status" aria-live="polite">
          Loading tasks…
        </p>
      ) : null}

      {listStatus === 'error' ? (
        <p className="task-list__status task-list__status--error" role="alert">
          {listError}
        </p>
      ) : null}

      {listStatus === 'ready' && items.length === 0 ? (
        <p className="task-list__status" aria-live="polite">
          No tasks match these filters.
        </p>
      ) : null}

      {listStatus === 'ready' && items.length > 0 ? (
        <>
          <div className="task-list__table-wrap">
            <table className="task-list__table">
              <thead>
                <tr>
                  <th scope="col">Title</th>
                  <th scope="col">Priority</th>
                  <th scope="col">Status</th>
                  <th scope="col">Due date</th>
                  {isAdmin ? <th scope="col">Assignee</th> : null}
                </tr>
              </thead>
              <tbody>
                {items.map((task) => (
                  <tr key={task.id}>
                    <td data-label="Title">
                      <Link to={`/app/tasks/${task.id}`} className="task-list__title-link">
                        {task.title}
                      </Link>
                    </td>
                    <td data-label="Priority">
                      <span className="task-list__priority">
                        <span
                          className={`task-list__priority-dot ${PRIORITY_CLASS[task.priority] ?? ''}`}
                          aria-hidden="true"
                        />
                        {PRIORITY_LABELS[task.priority] ?? '—'}
                      </span>
                    </td>
                    <td data-label="Status">{STATUS_LABELS[task.status] ?? '—'}</td>
                    <td data-label="Due date">{formatDueDate(task.dueDate)}</td>
                    {isAdmin ? (
                      <td data-label="Assignee">
                        {assigneeNames.get(task.assigneeId) ?? '—'}
                      </td>
                    ) : null}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="task-list__footer">
            <p className="task-list__range">
              Showing {rangeStart}–{rangeEnd} of {totalCount}
            </p>
            <div className="task-list__pager">
              <button
                type="button"
                className="task-list__btn task-list__btn--secondary"
                disabled={page <= 1}
                onClick={() => setPage((current) => Math.max(1, current - 1))}
              >
                Prev
              </button>
              <button
                type="button"
                className="task-list__btn task-list__btn--secondary"
                disabled={page >= totalPages}
                onClick={() => setPage((current) => Math.min(totalPages, current + 1))}
              >
                Next
              </button>
            </div>
          </div>
        </>
      ) : null}
    </section>
  )
}

export default TaskListPage
