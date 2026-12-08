import { apiDownload, apiRequest } from './http.js'

function toQueryString(params = {}) {
  const search = new URLSearchParams()

  Object.entries(params).forEach(([key, value]) => {
    if (value === undefined || value === null || value === '') {
      return
    }

    search.set(key, String(value))
  })

  const query = search.toString()
  return query ? `?${query}` : ''
}

export function getTaskCounts() {
  return apiRequest('/api/tasks/counts')
}

export function listTasks(query = {}) {
  return apiRequest(`/api/tasks${toQueryString(query)}`)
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

export function exportTasks(query = {}) {
  return apiDownload(`/api/tasks/export${toQueryString(query)}`)
}

export function importTasks(file) {
  const body = new FormData()
  body.append('file', file)
  return apiRequest('/api/tasks/import', {
    method: 'POST',
    body,
  })
}
