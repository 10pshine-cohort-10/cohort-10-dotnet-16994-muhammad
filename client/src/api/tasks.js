import { apiRequest } from './http.js'

export function getTaskCounts() {
  return apiRequest('/api/tasks/counts')
}

export function getTask(id) {
  return apiRequest(`/api/tasks/${id}`)
}

export function deleteTask(id) {
  return apiRequest(`/api/tasks/${id}`, {
    method: 'DELETE',
  })
}
