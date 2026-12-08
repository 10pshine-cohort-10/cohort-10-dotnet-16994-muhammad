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

function buildHeaders(options = {}) {
  const token = getAccessToken()
  const isFormData = typeof FormData !== 'undefined' && options.body instanceof FormData

  return {
    Accept: 'application/json',
    ...(options.body && !isFormData ? { 'Content-Type': 'application/json' } : {}),
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
    ...options.headers,
  }
}

async function readErrorPayload(response) {
  const contentType = response.headers.get('content-type') ?? ''
  if (!contentType.includes('application/json')) {
    return null
  }

  try {
    return await response.json()
  } catch {
    return null
  }
}

export async function apiRequest(path, options = {}) {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers: buildHeaders(options),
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

export async function apiDownload(path, options = {}) {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers: buildHeaders({
      ...options,
      headers: {
        Accept: 'text/csv,*/*',
        ...options.headers,
      },
    }),
  })

  if (!response.ok) {
    const payload = await readErrorPayload(response)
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

  const blob = await response.blob()
  const disposition = response.headers.get('content-disposition') ?? ''
  const match = /filename\*?=(?:UTF-8''|")?([^\";]+)/i.exec(disposition)
  const fileName = match
    ? decodeURIComponent(match[1].replace(/"/g, '').trim())
    : 'tasks.csv'

  return { blob, fileName }
}
