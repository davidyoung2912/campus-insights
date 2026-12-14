// Guard: the service worker caches the app shell only (docs/data-classification.md). No API response, and so no business data, may enter a browser cache.
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { pwaOptions } from '../../pwa.config'

const workbox = pwaOptions.workbox ?? {}

describe('service worker policy', () => {
  it('has no runtime caching rule', () => {
    expect(workbox.runtimeCaching).toBeUndefined()
  })

  it('never answers an API navigation from the app shell', () => {
    const deny = workbox.navigateFallbackDenylist ?? []
    expect(deny.some((re) => re.test('/api/v1/dashboards/leasing'))).toBe(true)
    expect(deny.some((re) => re.test('/hubs/mycroft'))).toBe(true)
  })

  it('precaches only static asset types', () => {
    const patterns = (workbox.globPatterns ?? []).join(' ')
    expect(patterns).not.toMatch(/json|api/i)
  })

  it('does not import another worker script', () => {
    expect(workbox.importScripts).toBeUndefined()
  })

  it('stays out of the browser storage APIs for data', () => {
    const main = readFileSync('src/app/main.tsx', 'utf8')
    expect(main).not.toMatch(/caches\.open|indexedDB/)
  })
})

describe('Campus Living install manifest', () => {
  const living = JSON.parse(readFileSync('public/living.webmanifest', 'utf8')) as { id: string; scope: string; start_url: string; name: string; icons: { src: string }[] }
  it('installs Campus Living on its own address space', () => {
    expect(living.name).toBe('Campus Living')
    expect(living.scope).toBe('/living/')
    expect(living.start_url.startsWith(living.scope)).toBe(true)
    expect(living.id).toBe('/living/')
  })
  it('does not reuse the Insights scope', () => {
    expect(pwaOptions.manifest && 'scope' in pwaOptions.manifest ? pwaOptions.manifest.scope : '/').toBe('/')
  })
  it('points at icons that exist and are precached', () => {
    for (const icon of living.icons) {
      expect(() => readFileSync(`public${icon.src}`)).not.toThrow()
      expect(pwaOptions.includeAssets).toContain(icon.src.slice(1))
    }
  })
})
