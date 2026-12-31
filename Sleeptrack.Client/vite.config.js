// Configuration de Vite et de Vitest.
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const api = process.env.SLEEPTRACK_API ?? 'http://localhost:5255';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: api, changeOrigin: true },
      '/hubs': { target: api, changeOrigin: true, ws: true }
    }
  },
  test: {
    environment: 'jsdom',
    setupFiles: './src/test-setup.js'
  }
});
