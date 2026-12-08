const ISO_DATE_PREFIX = /^(\d{4}-\d{2}-\d{2})/

export function toDateInputValue(value) {
  if (!value) {
    return ''
  }

  const match = String(value).match(ISO_DATE_PREFIX)
  if (match) {
    return match[1]
  }

  const date = new Date(value)
  if (Number.isNaN(date.getTime())) {
    return ''
  }

  const year = date.getUTCFullYear()
  const month = String(date.getUTCMonth() + 1).padStart(2, '0')
  const day = String(date.getUTCDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

export function formatDueDate(value) {
  if (!value) {
    return '—'
  }

  const match = String(value).match(ISO_DATE_PREFIX)
  const date = match
    ? new Date(`${match[1]}T00:00:00.000Z`)
    : new Date(value)

  if (Number.isNaN(date.getTime())) {
    return '—'
  }

  return new Intl.DateTimeFormat('en-GB', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    timeZone: 'UTC',
  }).format(date)
}
