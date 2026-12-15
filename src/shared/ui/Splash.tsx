import { PRODUCTS, type ProductId } from '../product/product'
import oneSmall from '../../assets/logos/campus-one-small.webp'
import { Logo } from './Logo'
import { WaitBars } from './WaitBars'

/** A full-screen branded loading state: the product mark, its name, what is happening and a moving bar. The boot splash in index.html is brand-neutral and hands over to this. */
export function Splash({ label = 'Loading', product = 'insights', suite }: { label?: string; product?: ProductId; /** Campus One, the mark for every app (the choose-your-app and suite pages), instead of one product's. */ suite?: boolean }) {
  if (suite) {
    return (
      <div className="splash" role="status" aria-live="polite">
        <img className="splash__logo" src={oneSmall} alt="" width={112} height={112} />
        <p className="splash__name">Campus One</p>
        <p className="splash__label">{label}…</p>
        <WaitBars />
      </div>
    )
  }
  return (
    <div className="splash" role="status" aria-live="polite">
      <Logo className="splash__logo" size={112} decorative small product={product} />
      <p className="splash__name">{PRODUCTS[product].name}</p>
      <p className="splash__label">{label}…</p>
      <WaitBars />
    </div>
  )
}
