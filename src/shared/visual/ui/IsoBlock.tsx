import type { Block } from '../logic/iso'

/** The three faces of one block. The front edges are the measure; the top is shading. */
export function IsoBlock({ block }: { block: Block }) {
  return (
    <g className="vis-iso" aria-hidden="true">
      <polygon points={block.left} className="vis-face vis-face--left" />
      <polygon points={block.right} className="vis-face vis-face--right" />
      <polygon points={block.top} className="vis-face vis-face--top" />
    </g>
  )
}
