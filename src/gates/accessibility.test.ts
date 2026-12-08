// Guard: static accessibility rules over the whole source tree, beside the jsx-a11y lint rules and the contrast test. These cannot prove a screen is accessible
// (docs/accessibility-audit.md lists what still needs a person), but they stop the common regressions: a missing alt, a click handler on a non-control, a removed focus ring.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]))
const files = walk('src')
const tsx = files.filter((f) => f.endsWith('.tsx') && !f.endsWith('.test.tsx'))
const css = files.filter((f) => f.endsWith('.css'))
const read = (f: string) => readFileSync(f, 'utf8')

/** The opening tags of one element name in a source text (up to the closing > of the tag, across lines). */
const tags = (text: string, name: string): string[] => [...text.matchAll(new RegExp(`<${name}(?=[\\s/>])[^>]*?(?:=>[^>]*?)*>`, 'gs'))].map((m) => m[0])

describe('accessibility rules', () => {
  it('every image has an alt attribute (empty is allowed for decoration)', () => {
    const offenders = tsx.filter((f) => tags(read(f), 'img').some((t) => !/\balt=/.test(t)))
    expect(offenders).toEqual([])
  })

  it('a click handler never sits on a non-interactive element', () => {
    const offenders = tsx.filter((f) => ['div', 'span', 'li', 'td', 'p'].some((n) => tags(read(f), n).some((t) => /\bonClick=/.test(t) && !/\brole=/.test(t))))
    expect(offenders).toEqual([])
  })

  it('no element takes a positive tab index', () => {
    const offenders = tsx.filter((f) => /tabIndex=\{?["']?[1-9]/.test(read(f)))
    expect(offenders).toEqual([])
  })

  it('nothing that can take focus sits inside a drawing hidden from assistive technology', () => {
    const offenders = tsx.filter((f) => [...read(f).matchAll(/<svg\b[\s\S]*?<\/svg>/g)].some(([svg]) => /\baria-hidden/.test(tags(svg, 'svg')[0] ?? '') && /\btabIndex=/.test(svg)))
    expect(offenders).toEqual([])
  })

  it('links that open a new tab say how they protect the opener', () => {
    const offenders = tsx.filter((f) => tags(read(f), 'a').some((t) => /target=["']_blank["']/.test(t) && !/rel=["'][^"']*noopener/.test(t)))
    expect(offenders).toEqual([])
  })

  it('every form control that is not hidden has a label or an aria label', () => {
    // The shared Field and SelectField components own their labels; a raw control elsewhere must name itself.
    const raw = tsx.filter((f) => !/shared[\\/]ui[\\/]Field\.tsx$/.test(f))
    const offenders = raw.filter((f) => ['input', 'select', 'textarea'].some((n) => tags(read(f), n).some((t) => !/type=["'](?:hidden|checkbox|radio)["']/.test(t) && !/\baria-label(?:ledby)?=/.test(t) && !/\bid=/.test(t) && !/\{\.\.\./.test(t))))
    expect(offenders).toEqual([])
  })

  it('the stylesheets keep a visible focus indicator and respect reduced motion', () => {
    const all = css.map(read).join('\n')
    expect(all).toMatch(/:focus-visible/)
    expect(all).toMatch(/prefers-reduced-motion:\s*reduce/)
    // Removing an outline is allowed only on a rule that also sets a replacement focus style.
    const bare = [...all.matchAll(/([^{}]+)\{([^{}]*outline:\s*(?:none|0)[^{}]*)\}/g)].filter((m) => !/(box-shadow|border|outline-offset)/.test(m[2] ?? '') && !/:focus-visible/.test(m[1] ?? ''))
    expect(bare.map((m) => (m[1] ?? '').trim())).toEqual(['.shell__main'])
  })

  it('every screen draws a page header (the sign-in page has its own heading)', () => {
    const screens = tsx.filter((f) => /ui[\\/][A-Za-z]+Screen\.tsx$/.test(f) && !/SignInScreen\.tsx$/.test(f))
    expect(screens.length).toBeGreaterThan(10)
    expect(screens.filter((f) => !read(f).includes('PageHeader'))).toEqual([])
  })

  it('the document language and viewport are declared', () => {
    const html = read('index.html')
    expect(html).toMatch(/<html[^>]*\blang="en"/)
    expect(html).toMatch(/viewport-fit=cover/)
    expect(html).not.toMatch(/user-scalable\s*=\s*no|maximum-scale\s*=\s*1(?:\.0)?\b/)
  })
})
