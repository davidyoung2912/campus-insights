import { useEffect } from 'react'
import type { Product } from './product'

/**
 * Puts the product on the document: `data-product` on <html> (the Living colour tokens key on it), the browser theme colour and the install manifest, so
 * "Add to Home Screen" from Campus Living installs Campus Living. The static index.html cannot know the product (the production policy forbids inline scripts).
 */
export function useProductHead(product: Product, theme: Product = product): void {
  useEffect(() => {
    const root = document.documentElement
    if (theme.id === 'insights') delete root.dataset.product
    else root.dataset.product = theme.id
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', theme.themeColor)
    let link = document.querySelector<HTMLLinkElement>('link[rel="manifest"]')
    if (!link && product.id !== 'insights') {
      link = document.createElement('link')
      link.rel = 'manifest'
      document.head.append(link)
    }
    if (link) {
      // Remember the Insights manifest address the build wrote, so going back restores it.
      link.dataset.insightsHref ??= link.getAttribute('href') ?? ''
      const insights = link.dataset.insightsHref
      if (product.id !== 'insights') link.setAttribute('href', product.manifest)
      else if (insights) link.setAttribute('href', insights)
    }
  }, [product, theme])
}
