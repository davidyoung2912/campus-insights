import { useProduct } from './useProduct'
import { useProductHead } from './useProductHead'

/** Render once inside the router: keeps the document's product settings in step with the address. */
export function ProductHead() {
  useProductHead(useProduct())
  return null
}
