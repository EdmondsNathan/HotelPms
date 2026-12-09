import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

const apiPrefix = '/api'

export default defineConfig({
  plugins: [react()],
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

