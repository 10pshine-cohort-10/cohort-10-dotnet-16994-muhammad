import { expect, test } from '@playwright/test'
import { loginViaUi, registerUser, uniqueEmail } from './helpers.js'

const password = 'E2ePass1!'

test.describe('auth flows', () => {
  test('login fails with invalid credentials', async ({ page }) => {
    await page.goto('/login')
    await page.getByPlaceholder('Email').fill('missing@anjaam.test')
    await page.getByPlaceholder('Password').fill('WrongPass1!')
    await page.getByRole('button', { name: 'Sign in' }).click()
    await expect(page.getByRole('alert')).toContainText(/invalid email or password/i)
    await expect(page).toHaveURL(/\/login/)
  })

  test('signup validates then login reaches dashboard', async ({ page, request }) => {
    const email = uniqueEmail('signup')

    await page.goto('/signup')
    await page.getByPlaceholder('Full name').fill('E2E User')
    await page.getByPlaceholder('Email').fill(email)
    await page.getByPlaceholder('Password').fill('short')
    await page.getByRole('button', { name: 'Sign up' }).click()
    await expect(page.getByRole('alert')).toBeVisible()

    const register = await registerUser(request, {
      fullName: 'E2E User',
      email,
      password,
    })
    expect(register.ok()).toBeTruthy()

    await loginViaUi(page, { email, password })
    await expect(page.getByText(/dashboard/i).first()).toBeVisible()
    await expect(page.getByText(/your work at a glance/i)).toBeVisible()
  })
})
