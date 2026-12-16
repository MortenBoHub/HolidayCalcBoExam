import { expect, test } from '@playwright/test';

test.describe('HolidayCalc E2E smoke', () => {
  test('employee can log in and see own holiday overview', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Arbejds-e-mail').fill('employee@businessesbjerg.com');
    await page.getByLabel('Adgangskode').fill('ChangeMe123!');
    await page.getByRole('button', { name: 'Log ind', exact: true }).click();

    await expect(page).toHaveURL(/\/min-ferie/);
    await expect(page.getByText(/Ferie|Saldo|Overblik/i).first()).toBeVisible();
  });

  test('employee cannot open accountant inbox (redirected away)', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Arbejds-e-mail').fill('employee@businessesbjerg.com');
    await page.getByLabel('Adgangskode').fill('ChangeMe123!');
    await page.getByRole('button', { name: 'Log ind', exact: true }).click();
    await expect(page).toHaveURL(/\/min-ferie/);

    await page.goto('/indbakke');
    await expect(page).not.toHaveURL(/\/indbakke/);
    await expect(page).toHaveURL(/\/(min-ferie|login)/);
  });

  test('accountant can log in and see inbox', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Arbejds-e-mail').fill('accountant@businessesbjerg.com');
    await page.getByLabel('Adgangskode').fill('ChangeMe123!');
    await page.getByRole('button', { name: 'Log ind', exact: true }).click();

    await expect(page).toHaveURL(/\/overblik/);
    await page.goto('/indbakke');
    await expect(page).toHaveURL(/\/indbakke/);
    await expect(page.getByText(/Indbakke|Anmodning|Ferie/i).first()).toBeVisible();
  });
});
