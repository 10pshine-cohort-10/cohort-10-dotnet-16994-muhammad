import { expect, test } from '@playwright/test'
import { createTaskViaUi, loginViaUi, registerUser, uniqueEmail } from './helpers.js'

const password = 'E2ePass1!'

test.describe('task journeys', () => {
  test.beforeEach(async ({ page, request }) => {
    const email = uniqueEmail('tasks')
    const register = await registerUser(request, {
      fullName: 'Task Runner',
      email,
      password,
    })
    expect(register.ok()).toBeTruthy()
    await loginViaUi(page, { email, password })
  })

  test('create task, open detail, edit, and see it on list', async ({ page }) => {
    const title = `E2E task ${Date.now()}`

    await createTaskViaUi(page, title)
    await expect(page.getByRole('heading', { name: title })).toBeVisible()

    await page.getByRole('link', { name: 'Edit' }).click()
    await page.waitForURL(/\/edit$/)
    const edited = `${title} edited`
    await page.getByLabel('Title').fill(edited)
    await page.getByRole('button', { name: 'Save' }).click()
    await expect(page.getByRole('heading', { name: edited })).toBeVisible()

    await page.goto('/app/tasks')
    await expect(page.getByRole('link', { name: edited })).toBeVisible()

    await page.getByPlaceholder('Search…').fill('edited')
    await page.getByRole('button', { name: 'Apply' }).click()
    await expect(page.getByRole('link', { name: edited })).toBeVisible()
  })

  test('profile shows account and logout returns to login', async ({ page }) => {
    await page.goto('/app/profile')
    await expect(page.getByRole('heading', { name: 'Task Runner' })).toBeVisible()
    await page.getByRole('button', { name: 'Log out' }).click()
    await page.waitForURL(/\/login/)
    await expect(page.getByRole('heading', { name: 'Welcome back' })).toBeVisible()
  })
})
