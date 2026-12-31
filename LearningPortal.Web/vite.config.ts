import react from '@vitejs/plugin-react'
import { resolve } from 'node:path'
import { defineConfig } from 'vite'

// The dev server runs at http://localhost:5173, the origin that the API's local CORS policy allows.
// redirect.html is MSAL's redirect bridge page, from Section 20: Vite serves it, and builds it as a second page.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
  },
  build: {
    // MSAL and the Azure Storage library make the main chunk bigger than 500 kB, Vite's default warning size.
    chunkSizeWarningLimit: 1500,
    rolldownOptions: {
      input: {
        main: resolve(import.meta.dirname, 'index.html'),
        redirect: resolve(import.meta.dirname, 'redirect.html'),
      },
    },
  },
})
