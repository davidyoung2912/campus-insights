import react from '@vitejs/plugin-react'
import { loadEnv } from 'vite'
import { VitePWA } from 'vite-plugin-pwa'
import { defineConfig, type Plugin } from 'vitest/config'
import { pwaOptions } from './pwa.config.ts'

/**
 * Production pages may only load from their own origin. The only network call is to the app's own API (`connect-src`).
 * Build-only: the dev server needs inline scripts for hot reload. React sets styles through the DOM, hence 'unsafe-inline' for styles alone.
 */
const cspFor = (apiUrl: string): string => [
  "default-src 'self'",
  "script-src 'self'",
  "style-src 'self' 'unsafe-inline'",
  `img-src 'self' data: blob:`,
  `connect-src 'self'${apiOrigin(apiUrl)}`,
  "worker-src 'self'",
  "manifest-src 'self'",
  "object-src 'none'",
  "base-uri 'self'",
  "form-action 'none'",
].join('; ')

/** The API's origin for `connect-src` when `VITE_API_URL` is an absolute address (a relative one such as `/api/v1` is already 'self'). */
function apiOrigin(apiUrl: string): string {
  try {
    if (!/^https?:\/\//i.test(apiUrl)) return ''
    const origin = new URL(apiUrl).origin
    // The live connection (SignalR) to the API's origin uses wss: (ws: for a plain http address).
    return ` ${origin} ${origin.replace(/^http/i, 'ws')}`
  } catch {
    return ''
  }
}

const contentSecurityPolicy = (apiUrl: string): Plugin => ({
  name: 'content-security-policy',
  apply: 'build',
  transformIndexHtml: () => [
    { tag: 'meta', attrs: { 'http-equiv': 'Content-Security-Policy', content: cspFor(apiUrl) }, injectTo: 'head-prepend' },
    { tag: 'meta', attrs: { name: 'referrer', content: 'no-referrer' }, injectTo: 'head-prepend' },
  ],
})

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), 'VITE_')
  return {
    server: {
      proxy: {
        '/api': { target: env.VITE_API_PROXY || 'https://localhost:7143', changeOrigin: true, secure: false },
        '/swagger': { target: env.VITE_API_PROXY || 'https://localhost:7143', changeOrigin: true, secure: false },
        '/hubs': { target: env.VITE_API_PROXY || 'https://localhost:7143', changeOrigin: true, secure: false, ws: true },
      },
    },
    build: {
      rolldownOptions: {
        // React and the router get their own long-lived chunk, so a release that changes only app code leaves them cached.
        output: { codeSplitting: { groups: [{ name: 'react-vendor', test: /node_modules[\\/](react|react-dom|react-router|scheduler)[\\/]/, priority: 10 }] } },
      },
    },
    plugins: [react(), contentSecurityPolicy(env.VITE_API_URL?.trim() ?? ''), VitePWA(pwaOptions)],
    test: {
      environment: 'node',
      include: ['src/**/*.test.{ts,tsx}'],
      coverage: { provider: 'v8', include: ['src/**/*.{ts,tsx}'] },
    },
  }
})
