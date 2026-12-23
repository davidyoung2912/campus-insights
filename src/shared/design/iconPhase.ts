/**
 * Gives every icon its own starting point in its animation, so that two of the same icon side by side never move in unison. Each gets a random negative delay as it
 * appears on the page, which styles/motion.css reads as --ico-delay: negative, so it starts part way through at once and does not wait. Whether it moves at all is still
 * the stylesheet's decision (Reduce motion, the device setting).
 */

/** Seconds. Several times the longest icon animation, so the point reached is spread across the whole of each. */
export const PHASE_SPAN = 20

export const phaseDelay = (random: number): string => `-${(random * PHASE_SPAN).toFixed(2)}s`

const ICON = 'svg.lucide'

function scatter(node: Node) {
  if (!(node instanceof Element)) return
  const icons = node.matches(ICON) ? [node] : node.querySelectorAll(ICON)
  for (const icon of icons) (icon as SVGElement).style.setProperty('--ico-delay', phaseDelay(Math.random()))
}

/** Call once, before the first render. */
export function scatterIconPhases(root: Element = document.body): void {
  scatter(root)
  new MutationObserver((changes) => { for (const c of changes) c.addedNodes.forEach(scatter) }).observe(root, { childList: true, subtree: true })
}
