import { defineConfig } from 'vite';
import { resolve } from 'node:path';

export default defineConfig({
  base: '/dist/',
  resolve: {
    alias: {
      '@core': resolve(import.meta.dirname, 'src/core'),
      '@shared': resolve(import.meta.dirname, 'src/shared'),
      '@widgets': resolve(import.meta.dirname, 'src/widgets'),
      '@features': resolve(import.meta.dirname, 'src/features'),
      '@pages': resolve(import.meta.dirname, 'src/pages'),
      '@styles': resolve(import.meta.dirname, 'src/styles')
    }
  },
  build: {
    outDir: resolve(import.meta.dirname, '../wwwroot/dist'),
    emptyOutDir: true,
    manifest: true,
    sourcemap: true,
    minify: true,
    cssMinify: true,
    rollupOptions: {
      input: {
        appShell: resolve(import.meta.dirname, 'src/pages/shared/appShell.ts'),
        hydrantMapInterop: resolve(import.meta.dirname, 'src/features/hydrants/map/hydrantMapInterop.ts'),
        accountLogin: resolve(import.meta.dirname, 'src/pages/account/login.ts'),
        accountManage: resolve(import.meta.dirname, 'src/pages/account/manage.ts'),
        sw: resolve(import.meta.dirname, 'src/core/pwa/sw.ts')
      },
      output: {
        entryFileNames: (chunkInfo) =>
          chunkInfo.name === 'sw' ? 'sw.js' : 'assets/[name]-[hash].js',
        chunkFileNames: 'assets/[name]-[hash].js',
        assetFileNames: 'assets/[name]-[hash][extname]'
      }
    }
  },
  css: {
    preprocessorOptions: {
      scss: {
        quietDeps: true,
        silenceDeprecations: ['import', 'global-builtin', 'color-functions', 'if-function']
      }
    }
  }
});
