import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  timeout: 45_000,
  expect: {
    timeout: 8_000,
  },
  fullyParallel: false,
  workers: 1,
  reporter: 'list',
  use: {
    baseURL: 'http://localhost:5173',
    viewport: { width: 1440, height: 900 },
    channel: 'msedge',
    headless: true,
  },
  projects: [
    {
      name: 'e2e-core',
      testMatch: /0[1-4]-.*\.spec\.ts/,
    },
    {
      name: 'video-audit',
      testMatch: /05-video-walkthrough\.spec\.ts/,
      outputDir: '../test-results/playwright-video-raw',
      use: {
        video: {
          mode: 'on',
          size: { width: 1440, height: 900 },
        },
        trace: 'on',
      },
    },
    {
      name: 'visual-regression',
      testMatch: /06-visual-regression\.spec\.ts/,
      snapshotPathTemplate: '../test-results/visual-baselines/{arg}{ext}',
    },
    {
      name: 'forms-fidelity',
      testMatch: /09-official-forms-fidelity\.spec\.ts/,
      snapshotPathTemplate: '../test-results/visual-baselines/forms/{arg}{ext}',
    },
    {
      name: 'chaos-and-a11y',
      testMatch: /0[78]-.*\.spec\.ts/,
    },
  ],
  webServer: [
    {
      command:
        'dotnet run --no-build --project "../backend/QLDeTaiNCKH.Api/QLDeTaiNCKH.Api.csproj" --urls http://localhost:5180',
      url: 'http://localhost:5180/swagger/index.html',
      reuseExistingServer: true,
      timeout: 30_000,
    },
    {
      command: 'npm.cmd run dev',
      url: 'http://localhost:5173',
      reuseExistingServer: true,
      timeout: 30_000,
    },
  ],
});
