import { apiRequest } from './http.js'

export function getTaskCounts() {
  return apiRequest('/api/tasks/counts')
}
