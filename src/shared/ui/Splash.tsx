import { Logo } from './Logo'

/** A full-screen branded loading state: the logo, the name, what is happening and a moving bar. Matches the boot splash in index.html so the hand-over is seamless. */
export function Splash({ label = 'Loading' }: { label?: string }) {
  return (
    <div className="splash" role="status" aria-live="polite">
      <Logo className="splash__logo" size={112} decorative small />
      <p className="splash__name">Campus Insights</p>
      <p className="splash__label">{label}…</p>
      <div className="splash__bar" aria-hidden="true" />
    </div>
  )
}
