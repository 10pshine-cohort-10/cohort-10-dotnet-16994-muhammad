import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr'
import { API_BASE_URL } from '../api/config.js'
import { getAccessToken } from '../auth/tokenStorage.js'

export const TASK_CHANGED_EVENT = 'taskChanged'

export function createTasksHubConnection() {
  return new HubConnectionBuilder()
    .withUrl(`${API_BASE_URL}/hubs/tasks`, {
      accessTokenFactory: () => getAccessToken() ?? '',
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()
}

export async function startTasksHubConnection(connection) {
  if (
    connection.state === HubConnectionState.Connected ||
    connection.state === HubConnectionState.Connecting ||
    connection.state === HubConnectionState.Reconnecting
  ) {
    return
  }

  await connection.start()
}

export async function stopTasksHubConnection(connection) {
  if (connection.state === HubConnectionState.Disconnected) {
    return
  }

  await connection.stop()
}
