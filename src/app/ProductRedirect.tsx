import { Navigate, useLocation } from 'react-router'
import type { ProductId } from '../shared/product/product'
import { signedInRedirect } from './routes/productRoutes'

/** Sends someone already signed in away from an address that is not theirs (the other sign-in page, the other product's app). Convenience only: the server decides access. */
export function ProductRedirect({ product }: { product: ProductId }) {
  const to = signedInRedirect(useLocation().pathname, product) ?? (product === 'living' ? '/living' : '/')
  return <Navigate to={to} replace />
}
