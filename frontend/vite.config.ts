import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

const apiPrefix = '/api'

export default defineConfig({
  plugins: [react()],
  test: {
    include: ['tests/**/*.test.{ts,tsx}'],
    environment: 'node',
    setupFiles: ['./tests/setup.ts'],
  },
  server: {
    proxy: {
      [`${apiPrefix}/`]: {
        target: 'http://localhost:5203',
        changeOrigin: true,
        rewrite: (path) => path.slice(apiPrefix.length),
      },
    },
  },
})

