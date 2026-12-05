import { API_BASE_URL } from './config.js'
import { getAccessToken } from '../auth/tokenStorage.js'

export class ApiError extends Error {
  constructor(status, title, detail, errors = null) {
    super(detail || title || 'Request failed')
    this.name = 'ApiError'
    this.status = status
    this.title = title
    this.detail = detail
    this.errors = errors
  }
}

function firstValidationMessage(errors) {
  if (!errors || typeof errors !== 'object') {
    return null
  }

  for (const value of Object.values(errors)) {
    if (Array.isArray(value) && value.length > 0 && typeof value[0] === 'string') {
      return value[0]
    }
  }

  return null
}

export async function apiRequest(path, options = {}) {
  const token = getAccessToken()
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers: {
      Accept: 'application/json',
      ...(options.body ? { 'Content-Type': 'application/json' } : {}),
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...options.headers,
    },
  })

  if (response.status === 204) {
    return null
  }

  const contentType = response.headers.get('content-type') ?? ''
  const isJson = contentType.includes('application/json')
  const payload = isJson ? await response.json() : null

  if (!response.ok) {
    const errors = payload?.errors ?? null
    const detail =
      firstValidationMessage(errors) ??
      payload?.detail ??
      'Request failed'

    throw new ApiError(
      response.status,
      payload?.title,
      detail,
      errors,
    )
  }

  return payload
}
