import { useEffect, useRef } from 'react'
import { getAccessToken } from '../auth/tokenStorage.js'
import {
  TASK_CHANGED_EVENT,
  createTasksHubConnection,
  startTasksHubConnection,
  stopTasksHubConnection,
} from './tasksHub.js'

export function useTaskChanged(onTaskChanged, enabled = true) {
  const handlerRef = useRef(onTaskChanged)
  handlerRef.current = onTaskChanged

  useEffect(() => {
    if (!enabled || !getAccessToken()) {
      return undefined
    }

    const connection = createTasksHubConnection()

    const handleEvent = (payload) => {
      try {
        handlerRef.current?.(payload)
      } catch {
        // Live handlers must not break the page.
      }
    }

    connection.on(TASK_CHANGED_EVENT, handleEvent)

    startTasksHubConnection(connection).catch(() => {
      // Connection failures are non-fatal; pages keep their last successful load.
    })

    return () => {
      connection.off(TASK_CHANGED_EVENT, handleEvent)
      stopTasksHubConnection(connection).catch(() => {
        // Ignore stop errors during unmount.
      })
    }
  }, [enabled])
}
