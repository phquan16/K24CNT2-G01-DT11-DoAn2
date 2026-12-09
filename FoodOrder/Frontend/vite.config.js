import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  base: '/spa/',
  build: {
    outDir: '../wwwroot/spa',
    emptyOutDir: true
  },
  server: {
    proxy: {
      '/api': 'http://localhost:5155',
      '/hubs': {
        target: 'http://localhost:5155',
        ws: true
      }
    }
  }
})
