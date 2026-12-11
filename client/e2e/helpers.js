const API_BASE_URL = (process.env.PLAYWRIGHT_API_BASE_URL || 'http://localhost:5083').replace(
  /\/$/,
  '',
)

export function uniqueEmail(prefix = 'e2e') {
  return `${prefix}.${Date.now()}.${Math.floor(Math.random() * 10000)}@anjaam.test`
}

export async function registerUser(request, { fullName, email, password }) {
  const response = await request.post(`${API_BASE_URL}/api/auth/register`, {
    data: { fullName, email, password },
  })
  return response
}

export async function loginViaUi(page, { email, password }) {
  await page.goto('/login')
  await page.getByPlaceholder('Email').fill(email)
  await page.getByPlaceholder('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.waitForURL(/\/app(\/|$)/)
}

export async function createTaskViaUi(page, title) {
  await page.goto('/app/tasks/new')
  await page.getByLabel('Title').fill(title)
  await page.getByRole('button', { name: 'Save' }).click()
  await page.waitForURL(/\/app\/tasks\/[0-9a-f-]+$/i)
}
