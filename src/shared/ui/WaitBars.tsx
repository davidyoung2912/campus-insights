/** The wave of bars used while something loads: the sign-in wait, the full-screen splash and the page loading card. Decorative; the region around it announces the status. The animation stops for reduced motion. */
export function WaitBars({ small }: { small?: boolean }) {
  return (
    <div className={small ? 'wait__bars wait__bars--small' : 'wait__bars'} aria-hidden="true">
      {[0, 1, 2, 3, 4, 5, 6].map((i) => <span key={i} style={{ animationDelay: `${i * 0.12}s` }} />)}
    </div>
  )
}
