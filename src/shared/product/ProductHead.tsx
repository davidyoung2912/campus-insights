import { useLocation } from 'react-router'
import { PRODUCTS, productForPath, themeProductForPath } from './product'
import { useProductHead } from './useProductHead'

/** Render once inside the router: keeps the document's product settings in step with the address. The suite pages wear Campus Living's colours but keep the Campus Insights install. */
export function ProductHead() {
  const { pathname } = useLocation()
  useProductHead(PRODUCTS[productForPath(pathname)], PRODUCTS[themeProductForPath(pathname)])
  return null
}
