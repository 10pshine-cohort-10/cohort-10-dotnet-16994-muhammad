import { apiRequest } from './http.js'

export function listCategories() {
  return apiRequest('/api/categories')
}
