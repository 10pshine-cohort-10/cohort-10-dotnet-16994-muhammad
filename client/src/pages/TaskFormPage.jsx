import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { createTask, getTask, updateTask } from '../api/tasks.js'
import { listCategories } from '../api/categories.js'
import { listAccounts } from '../api/users.js'
import { ApiError } from '../api/http.js'
import { useProfile } from '../auth/useProfile.js'
import { toDateInputValue } from '../lib/dueDate.js'
import './TaskFormPage.css'

const STATUS_OPTIONS = [
  { value: 0, label: 'Pending' },
  { value: 1, label: 'In progress' },
  { value: 2, label: 'Completed' },
]

const PRIORITY_OPTIONS = [
  { value: 0, label: 'Low' },
  { value: 1, label: 'Medium' },
  { value: 2, label: 'High' },
]


function emptyForm(assigneeId = '') {
  return {
    title: '',
    description: '',
    categoryId: '',
    status: 0,
    priority: 1,
    dueDate: '',
    assigneeId,
  }
}

function TaskFormPage() {
  const { taskId } = useParams()
  const isEdit = Boolean(taskId)
  const navigate = useNavigate()
  const { profile, status: profileStatus, error: profileError, logout } = useProfile()
  const isAdmin = profile?.role === 'Admin'

  const [loadStatus, setLoadStatus] = useState('loading')
  const [loadError, setLoadError] = useState('')
  const [categories, setCategories] = useState([])
  const [accounts, setAccounts] = useState([])
  const [form, setForm] = useState(() => emptyForm())
  const [submitError, setSubmitError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  const cancelTo = useMemo(
    () => (isEdit ? `/app/tasks/${taskId}` : '/app/dashboard'),
    [isEdit, taskId],
  )

  useEffect(() => {
    if (profileStatus !== 'ready' || !profile?.id) {
      setLoadStatus('loading')
      return
    }

    let cancelled = false

    async function load() {
      setLoadStatus('loading')
      setLoadError('')
      setSubmitError('')

      try {
        const categoryPromise = listCategories()
        const accountsPromise = isAdmin ? listAccounts() : Promise.resolve([])
        const taskPromise = isEdit ? getTask(taskId) : Promise.resolve(null)

        const [categoryList, accountList, task] = await Promise.all([
          categoryPromise,
          accountsPromise,
          taskPromise,
        ])

        if (cancelled) {
          return
        }

        const nextCategories = Array.isArray(categoryList) ? categoryList : []
        setCategories(nextCategories)
        setAccounts(Array.isArray(accountList) ? accountList : [])

        if (isEdit && task) {
          setForm({
            title: task.title ?? '',
            description: task.description ?? '',
            categoryId: task.categoryId ?? '',
            status: task.status ?? 0,
            priority: task.priority ?? 1,
            dueDate: toDateInputValue(task.dueDate),
            assigneeId: task.assigneeId ?? profile.id,
          })
        } else {
          setForm({
            ...emptyForm(profile.id),
            categoryId: nextCategories[0]?.id ?? '',
            assigneeId: profile.id,
          })
        }

        setLoadStatus('ready')
      } catch (err) {
        if (cancelled) {
          return
        }

        if (err instanceof ApiError && err.status === 404) {
          setLoadStatus('not-found')
          setLoadError('This task was not found.')
          return
        }

        setLoadStatus('error')
        setLoadError(err instanceof ApiError ? err.message : 'Unable to load the form.')
      }
    }

    load()

    return () => {
      cancelled = true
    }
  }, [isEdit, taskId, isAdmin, profile?.id, profileStatus])

  function updateField(name, value) {
    setForm((current) => ({ ...current, [name]: value }))
  }

  async function handleSubmit(event) {
    event.preventDefault()
    setSubmitError('')
    setIsSubmitting(true)

    const assigneeId = isAdmin ? form.assigneeId : profile?.id
    const payload = {
      title: form.title.trim(),
      description: form.description.trim() ? form.description.trim() : null,
      categoryId: form.categoryId,
      assigneeId,
      status: Number(form.status),
      priority: Number(form.priority),
      dueDate: form.dueDate ? form.dueDate : null,
    }

    try {
      if (isEdit) {
        await updateTask(taskId, payload)
        navigate(`/app/tasks/${taskId}`, { replace: true })
      } else {
        const created = await createTask(payload)
        navigate(`/app/tasks/${created.id}`, { replace: true })
      }
    } catch (err) {
      setSubmitError(err instanceof ApiError ? err.message : 'Unable to save this task.')
      setIsSubmitting(false)
    }
  }

  if (profileStatus === 'error') {
    return (
      <section className="task-form" aria-live="polite">
        <p className="task-form__eyebrow">Task</p>
        <p className="task-form__status task-form__status--error" role="alert">
          {profileError || 'Could not load your profile.'}
        </p>
        <button type="button" className="anjaam-btn anjaam-btn--primary" onClick={logout}>
          Sign out
        </button>
      </section>
    )
  }

  if (loadStatus === 'loading' || profileStatus !== 'ready') {
    return (
      <section className="task-form" aria-busy="true" aria-live="polite">
        <p className="task-form__eyebrow">Task</p>
        <p className="task-form__status">Loading form…</p>
      </section>
    )
  }

  if (loadStatus === 'not-found' || loadStatus === 'error') {
    return (
      <section className="task-form" aria-live="polite">
        <p className="task-form__eyebrow">Task</p>
        <p
          className={
            loadStatus === 'error'
              ? 'task-form__status task-form__status--error'
              : 'task-form__status'
          }
          role={loadStatus === 'error' ? 'alert' : undefined}
        >
          {loadError}
        </p>
        <Link className="task-form__back" to="/app/dashboard">
          Back to dashboard
        </Link>
      </section>
    )
  }

  return (
    <section className="task-form" aria-labelledby="task-form-heading">
      <p className="task-form__eyebrow">{isEdit ? 'Edit task' : 'New task'}</p>
      <h1 id="task-form-heading" className="task-form__title">
        {isEdit ? 'Edit task' : 'Create task'}
      </h1>

      <form className="task-form__form" onSubmit={handleSubmit} noValidate>
        <div className="task-form__row">
          <label htmlFor="task-title">Title</label>
          <input
            id="task-title"
            name="title"
            type="text"
            maxLength={200}
            value={form.title}
            onChange={(event) => updateField('title', event.target.value)}
            required
            disabled={isSubmitting}
          />
        </div>

        <div className="task-form__row task-form__row--top">
          <label htmlFor="task-description">Description</label>
          <textarea
            id="task-description"
            name="description"
            rows={4}
            maxLength={4000}
            value={form.description}
            onChange={(event) => updateField('description', event.target.value)}
            disabled={isSubmitting}
          />
        </div>

        <div className="task-form__row">
          <label htmlFor="task-category">Category</label>
          <select
            id="task-category"
            name="categoryId"
            value={form.categoryId}
            onChange={(event) => updateField('categoryId', event.target.value)}
            required
            disabled={isSubmitting || categories.length === 0}
          >
            {categories.length === 0 ? <option value="">No categories</option> : null}
            {categories.map((category) => (
              <option key={category.id} value={category.id}>
                {category.name}
              </option>
            ))}
          </select>
        </div>

        <div className="task-form__row">
          <label htmlFor="task-status">Status</label>
          <select
            id="task-status"
            name="status"
            value={form.status}
            onChange={(event) => updateField('status', Number(event.target.value))}
            disabled={isSubmitting}
          >
            {STATUS_OPTIONS.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </div>

        <div className="task-form__row">
          <label htmlFor="task-priority">Priority</label>
          <select
            id="task-priority"
            name="priority"
            value={form.priority}
            onChange={(event) => updateField('priority', Number(event.target.value))}
            disabled={isSubmitting}
          >
            {PRIORITY_OPTIONS.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </div>

        <div className="task-form__row">
          <label htmlFor="task-due-date">Due date</label>
          <input
            id="task-due-date"
            name="dueDate"
            type="date"
            value={form.dueDate}
            onChange={(event) => updateField('dueDate', event.target.value)}
            disabled={isSubmitting}
          />
        </div>

        <div className="task-form__row">
          <label htmlFor="task-assignee">Assignee</label>
          {isAdmin ? (
            <select
              id="task-assignee"
              name="assigneeId"
              value={form.assigneeId}
              onChange={(event) => updateField('assigneeId', event.target.value)}
              required
              disabled={isSubmitting || accounts.length === 0}
            >
              {accounts.length === 0 ? <option value="">No accounts</option> : null}
              {accounts.map((account) => (
                <option key={account.id} value={account.id}>
                  {account.displayName}
                </option>
              ))}
            </select>
          ) : (
            <p id="task-assignee" className="task-form__locked">
              {profile?.displayName ?? '—'}
            </p>
          )}
        </div>

        {submitError ? (
          <p className="task-form__status task-form__status--error" role="alert">
            {submitError}
          </p>
        ) : null}

        <div className="task-form__actions">
          <button className="task-form__save" type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Saving…' : 'Save'}
          </button>
          <Link className="task-form__cancel" to={cancelTo}>
            Cancel
          </Link>
        </div>
      </form>
    </section>
  )
}

export default TaskFormPage
