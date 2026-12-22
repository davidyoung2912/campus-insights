import type { VitePWAOptions } from 'vite-plugin-pwa'

/**
 * Service-worker policy (docs/data-classification.md, E18-S03). The worker caches the app shell only: built scripts, styles, fonts, icons
 * and the entry page. It has no `runtimeCaching`, so no API response, and no business data, is ever stored by the browser.
 * `src/gates/pwa.test.ts` enforces this; change both together or not at all.
 */
export const pwaOptions: Partial<VitePWAOptions> = {
  registerType: 'prompt',
  includeAssets: ['favicon.svg', 'apple-touch-icon.png', 'living-icon-192.webp', 'living-icon-512.webp', ...['family', 'crew', 'leasing', 'connect', 'capital', 'projects', 'talent', 'marketplace', 'safety'].flatMap((a) => [`${a}-icon-192.webp`, `${a}-icon-512.webp`])],
  workbox: {
    globPatterns: ['**/*.{js,css,html,svg,png,webp,woff2,webmanifest}'],
    // Offline navigations open the app shell, which says it is offline; API calls are never answered from the worker.
    navigateFallback: 'index.html',
    navigateFallbackDenylist: [/^\/api\//, /^\/hubs\//, /^\/swagger\//, /^\/\.well-known\//],
    cleanupOutdatedCaches: true,
    maximumFileSizeToCacheInBytes: 1024 * 1024,
  },
  manifest: {
    name: 'Campus Insights',
    short_name: 'Insights',
    description: 'Student-housing operating intelligence, demonstrated on fictional data.',
    id: '/',
    start_url: '/',
    scope: '/',
    display: 'standalone',
    orientation: 'any',
    background_color: '#003595',
    theme_color: '#003595',
    icons: [
      { src: 'icon-192.png', sizes: '192x192', type: 'image/png', purpose: 'any' },
      { src: 'icon-512.png', sizes: '512x512', type: 'image/png', purpose: 'any' },
      { src: 'icon-maskable-512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' },
      { src: 'favicon.svg', sizes: 'any', type: 'image/svg+xml', purpose: 'any' },
    ],
  },
}
