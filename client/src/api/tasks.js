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

export function createTask(payload) {
  return apiRequest('/api/tasks', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateTask(id, payload) {
  return apiRequest(`/api/tasks/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}
