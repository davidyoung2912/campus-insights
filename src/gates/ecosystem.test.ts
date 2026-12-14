import { existsSync, readdirSync, readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { CONSTITUENT_IDS, PRODUCT_IDS, PRODUCTS } from '../shared/product/product'
import { PRODUCT_LOGOS } from '../shared/product/productLogos'

/** Keeps the product registry, install manifests, themes and routes in step (docs/campus-ecosystem-plan.md, CE1). */

const read = (p: string) => readFileSync(p, 'utf8')

describe('product registry', () => {
  it('has a brand entry, marks and an address space for every product', () => {
    for (const id of PRODUCT_IDS) {
      expect(PRODUCTS[id].id).toBe(id)
      expect(PRODUCT_LOGOS[id].logo).toBeTruthy()
      expect(PRODUCT_LOGOS[id].small).toBeTruthy()
      if (id !== 'insights') {
        expect(PRODUCTS[id].homePath).toBe(`/${id}`)
        expect(PRODUCTS[id].signInPath.startsWith(`/${id}/`)).toBe(true)
        expect(PRODUCTS[id].aboutPath.startsWith(`/${id}/`)).toBe(true)
      }
    }
  })
  it('flags a product as on placeholder art exactly while it uses Campus Living’s marks', () => {
    // When your own art arrives, change the product in productLogos.ts and clear its placeholderArt flag in product.ts; the two must agree.
    for (const id of CONSTITUENT_IDS) {
      const borrowed = PRODUCT_LOGOS[id].logo === PRODUCT_LOGOS.living.logo && PRODUCT_LOGOS[id].small === PRODUCT_LOGOS.living.small
      expect(PRODUCTS[id].placeholderArt, id).toBe(borrowed)
    }
  })
  it('keeps the four new products labelled Preview while their pages are placeholders', () => {
    for (const id of CONSTITUENT_IDS) expect(PRODUCTS[id].preview, id).toBe(true)
  })
})

describe('install manifests', () => {
  it('has one per product scoped to its own address', () => {
    for (const id of PRODUCT_IDS.filter((p) => p !== 'insights')) {
      const file = `public${PRODUCTS[id].manifest}`
      expect(existsSync(file), file).toBe(true)
      const m = JSON.parse(read(file)) as { name: string; id: string; scope: string; start_url: string; icons: { src: string }[] }
      expect(m.name).toBe(PRODUCTS[id].name)
      expect(m.scope).toBe(`/${id}/`)
      expect(m.id).toBe(`/${id}/`)
      expect(m.start_url.startsWith(m.scope)).toBe(true)
      for (const icon of m.icons) expect(existsSync(`public${icon.src}`), icon.src).toBe(true)
    }
  })
})

describe('themes', () => {
  it('gives every non-Insights product its own selector in both themes', () => {
    const css = read('src/styles/themes.css')
    for (const id of PRODUCT_IDS.filter((p) => p !== 'insights')) {
      for (const theme of ['light', 'dark']) expect(css, `${id} ${theme}`).toContain(`:root[data-product='${id}'][data-theme='${theme}']`)
    }
  })
})

describe('routes', () => {
  it('mounts every preview product beside the About sites and keeps those prefixes out of the Insights routes', () => {
    const preview = read('src/app/PreviewProductRoutes.tsx')
    for (const id of CONSTITUENT_IDS) expect(preview).toContain(`path="${id}/*"`)
    const app = read('src/app/App.tsx')
    const shell = app.slice(app.indexOf('<Route element={<Shell />}>'), app.indexOf('</Route>', app.indexOf('<Route element={<Shell />}>')))
    for (const id of CONSTITUENT_IDS) expect(shell, id).not.toMatch(new RegExp(`path="${id}[/"]`))
  })
  it('reaches the server only through the typed client and the one session, never with fetch or the old preview store', () => {
    const files = [...readdirSync('src/features/constituent', { recursive: true, encoding: 'utf8' }).filter((f) => /\.tsx?$/.test(f)).map((f) => `src/features/constituent/${f}`), 'src/app/PreviewProductRoutes.tsx']
    expect(files.length).toBeGreaterThan(10)
    for (const f of files) expect(read(f), f).not.toMatch(/\bfetch\(|localStorage|sessionStorage|usePreview|domain\/preview|setPreviewChoice/)
    expect(existsSync('src/features/constituent/domain/preview.ts')).toBe(false)
    expect(existsSync('src/features/constituent/hooks/usePreview.ts')).toBe(false)
  })
})
