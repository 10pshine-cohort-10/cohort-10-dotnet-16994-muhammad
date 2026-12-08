import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { deleteTask, getTask } from '../api/tasks.js'
import { listCategories } from '../api/categories.js'
import { listAccounts } from '../api/users.js'
import { ApiError } from '../api/http.js'
import { useProfile } from '../auth/useProfile.js'
import { formatDueDate } from '../lib/dueDate.js'
import { useTaskChanged } from '../realtime/useTaskChanged.js'
import './TaskDetailPage.css'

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

function TaskDetailPage() {
  const { taskId } = useParams()
  const navigate = useNavigate()
  const { profile } = useProfile()
  const detailRequestIdRef = useRef(0)
  const taskIdRef = useRef(taskId)
  taskIdRef.current = taskId

  const [task, setTask] = useState(null)
  const [categoryName, setCategoryName] = useState('')
  const [assigneeName, setAssigneeName] = useState('')
  const [status, setStatus] = useState('loading')
  const [error, setError] = useState('')
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [isDeleting, setIsDeleting] = useState(false)
  const [deleteError, setDeleteError] = useState('')

  useEffect(() => {
    const requestId = ++detailRequestIdRef.current

    async function load() {
      setStatus('loading')
      setError('')
      setConfirmDelete(false)
      setDeleteError('')

      try {
        const [taskResult, categories] = await Promise.all([
          getTask(taskId),
          listCategories(),
        ])

        if (requestId !== detailRequestIdRef.current) {
          return
        }

        const category = Array.isArray(categories)
          ? categories.find((item) => item.id === taskResult.categoryId)
          : null

        let assigneeLabel = '—'
        if (profile?.id === taskResult.assigneeId) {
          assigneeLabel = profile.displayName
        } else if (profile?.role === 'Admin') {
          try {
            const accounts = await listAccounts()
            if (requestId === detailRequestIdRef.current) {
              const account = Array.isArray(accounts)
                ? accounts.find((item) => item.id === taskResult.assigneeId)
                : null
              assigneeLabel = account?.displayName ?? '—'
            }
          } catch {
            assigneeLabel = '—'
          }
        }

        if (requestId !== detailRequestIdRef.current) {
          return
        }

        setTask(taskResult)
        setCategoryName(category?.name ?? '—')
        setAssigneeName(assigneeLabel)
        setStatus('ready')
      } catch (err) {
        if (requestId !== detailRequestIdRef.current) {
          return
        }

        if (err instanceof ApiError && err.status === 404) {
          setStatus('not-found')
          setError('This task was not found.')
          return
        }

        setStatus('error')
        setError(err instanceof ApiError ? err.message : 'Unable to load this task.')
      }
    }

    load()

    return () => {
      detailRequestIdRef.current += 1
    }
  }, [taskId, profile?.id, profile?.displayName, profile?.role])

  useTaskChanged((payload) => {
    if (!payload) {
      return
    }

    const changeType = payload.changeType ?? payload.ChangeType
    const activeTaskId = taskIdRef.current

    if (changeType === 'reconnected') {
      const requestId = ++detailRequestIdRef.current
      const requestedTaskId = activeTaskId

      getTask(requestedTaskId)
        .then((taskResult) => {
          if (
            requestId !== detailRequestIdRef.current ||
            String(taskIdRef.current) !== String(requestedTaskId)
          ) {
            return
          }

          setTask(taskResult)
          setStatus('ready')
        })
        .catch((err) => {
          if (
            requestId !== detailRequestIdRef.current ||
            String(taskIdRef.current) !== String(requestedTaskId)
          ) {
            return
          }

          if (err instanceof ApiError && err.status === 404) {
            navigate('/app/tasks', { replace: true })
          }
        })
      return
    }

    const eventTaskId = payload.taskId ?? payload.TaskId
    if (!eventTaskId || String(eventTaskId) !== String(activeTaskId)) {
      return
    }

    if (changeType === 'removed') {
      navigate('/app/tasks', { replace: true })
      return
    }

    const nextTask = payload.task ?? payload.Task
    if (nextTask) {
      setTask(nextTask)
      setStatus('ready')
    }
  }, Boolean(taskId))

  async function handleDelete() {
    setIsDeleting(true)
    setDeleteError('')

    try {
      await deleteTask(taskId)
      navigate('/app/dashboard', { replace: true })
    } catch (err) {
      setDeleteError(err instanceof ApiError ? err.message : 'Unable to delete this task.')
      setIsDeleting(false)
    }
  }

  if (status === 'loading') {
    return (
      <section className="task-detail" aria-busy="true" aria-live="polite">
        <p className="task-detail__eyebrow">Task</p>
        <p className="task-detail__status">Loading task…</p>
      </section>
    )
  }

  if (status === 'not-found' || status === 'error') {
    return (
      <section className="task-detail" aria-live="polite">
        <p className="task-detail__eyebrow">Task</p>
        <p
          className={
            status === 'error'
              ? 'task-detail__status task-detail__status--error'
              : 'task-detail__status'
          }
          role={status === 'error' ? 'alert' : undefined}
        >
          {error}
        </p>
        <Link className="task-detail__back" to="/app/dashboard">
          Back to dashboard
        </Link>
      </section>
    )
  }

  const statusLabel = STATUS_LABELS[task.status] ?? 'Unknown'
  const priorityLabel = PRIORITY_LABELS[task.priority] ?? 'Unknown'

  return (
    <section className="task-detail" aria-labelledby="task-detail-heading">
      <p className="task-detail__eyebrow">Task</p>
      <h1 id="task-detail-heading" className="task-detail__title">
        {task.title}
      </h1>
      <p className="task-detail__meta">
        {statusLabel} · {priorityLabel}
      </p>

      <dl className="task-detail__fields">
        <div className="task-detail__row">
          <dt>Description</dt>
          <dd>{task.description?.trim() ? task.description : '—'}</dd>
        </div>
        <div className="task-detail__row">
          <dt>Category</dt>
          <dd>{categoryName}</dd>
        </div>
        <div className="task-detail__row">
          <dt>Due date</dt>
          <dd>{formatDueDate(task.dueDate)}</dd>
        </div>
        <div className="task-detail__row">
          <dt>Assignee</dt>
          <dd>{assigneeName}</dd>
        </div>
      </dl>

      {!confirmDelete ? (
        <div className="task-detail__actions">
          <Link className="task-detail__edit" to={`/app/tasks/${task.id}/edit`}>
            Edit
          </Link>
          <button
            className="task-detail__delete"
            type="button"
            onClick={() => setConfirmDelete(true)}
          >
            Delete
          </button>
        </div>
      ) : (
        <div className="task-detail__confirm" role="group" aria-label="Confirm delete">
          <p className="task-detail__confirm-copy">Delete this task?</p>
          {deleteError ? (
            <p className="task-detail__status task-detail__status--error" role="alert">
              {deleteError}
            </p>
          ) : null}
          <div className="task-detail__actions">
            <button
              className="task-detail__cancel"
              type="button"
              onClick={() => {
                setConfirmDelete(false)
                setDeleteError('')
              }}
              disabled={isDeleting}
            >
              Cancel
            </button>
            <button
              className="task-detail__delete-confirm"
              type="button"
              onClick={handleDelete}
              disabled={isDeleting}
            >
              {isDeleting ? 'Deleting…' : 'Delete'}
            </button>
          </div>
        </div>
      )}
    </section>
  )
}

export default TaskDetailPage
