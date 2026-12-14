import { PRODUCTS, type ProductId } from '../product/product'
import { Logo } from './Logo'
import { WaitBars } from './WaitBars'

/** A full-screen branded loading state: the product mark, its name, what is happening and a moving bar. The boot splash in index.html is brand-neutral and hands over to this. */
export function Splash({ label = 'Loading', product = 'insights' }: { label?: string; product?: ProductId }) {
  return (
    <div className="splash" role="status" aria-live="polite">
      <Logo className="splash__logo" size={112} decorative small product={product} />
      <p className="splash__name">{PRODUCTS[product].name}</p>
      <p className="splash__label">{label}…</p>
      <WaitBars />
    </div>
  )
}
