import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  server: {
    // Em desenvolvimento, o Vite repassa /api para a API .NET e dispensa CORS.
    proxy: { '/api': 'http://localhost:5062' },
  },
  test: {
    environment: 'jsdom',
    setupFiles: './src/testes.setup.ts',
  },
});
