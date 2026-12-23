import { saveBlob } from '../../ui/download'
import { safeFileName } from '../logic/chartExport'
import { CHART_SVG_SELECTOR, pictureSize } from '../logic/chartPicture'

/** Style properties copied onto each element so the picture looks the same outside the page (the page's CSS and theme variables do not travel with it). */
const STYLE_PROPS = ['fill', 'stroke', 'stroke-width', 'stroke-dasharray', 'stroke-opacity', 'fill-opacity', 'opacity', 'font-size', 'font-weight', 'font-family', 'text-anchor', 'dominant-baseline', 'paint-order'] as const
const TITLE_BAND = 34

/** The chart's drawing (never an icon or a legend swatch), or null when the view has no single SVG (bars, funnel, heat map, one drawing per row). */
export const findChartSvg = (root: HTMLElement): SVGSVGElement | null => root.querySelector<SVGSVGElement>(CHART_SVG_SELECTOR)

const escapeXml = (t: string) => t.replace(/[<>&"']/g, (c) => ({ '<': '&lt;', '>': '&gt;', '&': '&amp;', '"': '&quot;', "'": '&apos;' })[c] as string)

/** The chart as a standalone SVG document with the title above it, theme colours baked in. */
export function chartSvgDocument(svg: SVGSVGElement, title: string): { xml: string; width: number; height: number } {
  const clone = svg.cloneNode(true) as SVGSVGElement
  const from = [svg, ...svg.querySelectorAll('*')]
  const to = [clone, ...clone.querySelectorAll('*')]
  from.forEach((el, i) => {
    const cs = getComputedStyle(el)
    const target = to[i] as SVGElement | undefined
    if (!target) return
    // A computed url() is made absolute (url("https://host/page#grad")), which points nowhere inside a saved file; keep only the #fragment.
    for (const p of STYLE_PROPS) target.style.setProperty(p, cs.getPropertyValue(p).replace(/url\(["']?[^"')#]*(#[^"')]+)["']?\)/g, 'url($1)'))
  })
  clone.removeAttribute('class')
  clone.removeAttribute('aria-hidden')
  clone.removeAttribute('style')
  const vb = svg.viewBox.baseVal
  const { width: chartWidth, height: chartHeight } = pictureSize(vb.width || 640, vb.height || 280)
  // The page's CSS sized this SVG (for example width 100%); outside the page it needs a size of its own or it stretches over the title band.
  clone.setAttribute('width', String(chartWidth))
  clone.setAttribute('height', String(chartHeight))
  const width = chartWidth
  const height = chartHeight + TITLE_BAND
  const page = getComputedStyle(document.documentElement)
  const bg = page.getPropertyValue('--bg').trim() || '#ffffff'
  const ink = page.getPropertyValue('--text').trim() || '#000000'
  const inner = new XMLSerializer().serializeToString(clone)
  const xml = `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}" role="img"><title>${escapeXml(title)}</title><rect width="100%" height="100%" fill="${bg}"/><text x="12" y="22" font-family="Figtree, system-ui, sans-serif" font-size="16" font-weight="700" fill="${ink}">${escapeXml(title)}</text><g transform="translate(0 ${TITLE_BAND})">${inner}</g></svg>`
  return { xml, width, height }
}

export function downloadSvg(svg: SVGSVGElement, title: string): void {
  saveBlob(new Blob([chartSvgDocument(svg, title).xml], { type: 'image/svg+xml' }), `${safeFileName(title)}.svg`)
}

/** Draws the SVG onto a canvas at twice its size and downloads a PNG. Resolves false when the browser cannot make the picture. */
export function downloadPng(svg: SVGSVGElement, title: string): Promise<boolean> {
  const { xml, width, height } = chartSvgDocument(svg, title)
  return new Promise((resolve) => {
    const img = new Image()
    const url = URL.createObjectURL(new Blob([xml], { type: 'image/svg+xml' }))
    img.onload = () => {
      const canvas = document.createElement('canvas')
      canvas.width = width * 2
      canvas.height = height * 2
      const ctx = canvas.getContext('2d')
      if (!ctx) { URL.revokeObjectURL(url); resolve(false); return }
      ctx.scale(2, 2)
      ctx.drawImage(img, 0, 0, width, height)
      URL.revokeObjectURL(url)
      canvas.toBlob((b) => { if (b) saveBlob(b, `${safeFileName(title)}.png`); resolve(!!b) }, 'image/png')
    }
    img.onerror = () => { URL.revokeObjectURL(url); resolve(false) }
    img.src = url
  })
}
