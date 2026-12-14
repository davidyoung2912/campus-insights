import { useLocation } from 'react-router'
import { PRODUCTS, productForPath, type Product } from './product'

/** The product the current address belongs to. Derived from the URL, so it can never disagree with the page. */
export function useProduct(): Product {
  return PRODUCTS[productForPath(useLocation().pathname)]
}
