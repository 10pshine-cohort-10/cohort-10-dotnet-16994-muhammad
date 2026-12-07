import { Link, useParams } from 'react-router-dom'

function TaskFormPlaceholder() {
  const { taskId } = useParams()

  return (
    <section className="task-detail" aria-live="polite">
      <p className="task-detail__eyebrow">Task</p>
      <p className="task-detail__status">The task form will open here next.</p>
      <Link className="task-detail__back" to={`/app/tasks/${taskId}`}>
        Back to task
      </Link>
    </section>
  )
}

export default TaskFormPlaceholder
