/**
 * Which SVG in a chart card is the chart. Icons and legend swatches are SVGs with a viewBox too, so the chart is named by its class. A view drawn as one SVG
 * per row or per series (bullet, timeline spans, small multiples) has no single picture and is left out, so the picture downloads are not offered for it.
 */
export const CHART_SVG_CLASSES = ['chart__svg', 'donut__svg', 'slope__svg', 'calendar__svg', 'treemap__svg', 'fan__svg', 'sankey__svg', 'sunburst__svg', 'scatter__svg', 'radar__svg', 'waffle__grid', 'process'] as const

export const CHART_SVG_SELECTOR = CHART_SVG_CLASSES.map((c) => `svg.${c}`).join(', ')

/** A narrower drawing (a donut, a waffle) is enlarged to this width, so the title above it is not clipped. Untuned. */
export const MIN_PICTURE_WIDTH = 640

export function pictureSize(viewWidth: number, viewHeight: number): { width: number; height: number } {
  const scale = Math.max(1, MIN_PICTURE_WIDTH / viewWidth)
  return { width: Math.round(viewWidth * scale), height: Math.round(viewHeight * scale) }
}
