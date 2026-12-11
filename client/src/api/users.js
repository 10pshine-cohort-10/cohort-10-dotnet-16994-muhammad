import { apiRequest } from './http.js'

export function listAccounts() {
  return apiRequest('/api/users')
}
