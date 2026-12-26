import vue from '@vitejs/plugin-vue';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [vue()],
  build: {
    // Il client compilato finisce in Api/wwwroot, da dove lo serve l'API
    outDir: '../Api/wwwroot',
    emptyOutDir: true,
  },
  server: {
    port: 5173,
    // In sviluppo le chiamate /api vanno all'API: per il browser e' un unico sito
    proxy: {
      '/api': 'http://localhost:5055',
    },
  },
  test: {
    environment: 'jsdom',
  },
});
