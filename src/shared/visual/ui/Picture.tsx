import { lazy, Suspense } from 'react'
import { DEPTH_KINDS, FLAT_KIND, type PictureData, type PictureKind } from '../logic/model'
import type { Tilt } from '../logic/iso'
import { Bars, Dots, Ring, Split } from './AmountPictures'
import type { MarkContext } from './context'
import { Arrows, Tiles } from './GridPictures'
import { Path } from './PathPictures'
import { PictureFrame, type PictureProps } from './PictureFrame'
import { Calendar, Lanes, Rail, Span, Timeline } from './TimePictures'

// Each depth picture is its own chunk, loaded only where one is drawn.
const Skyline = lazy(() => import('./depth/Skyline'))
const Building = lazy(() => import('./depth/Building'))
const Terrain = lazy(() => import('./depth/Terrain'))
const River = lazy(() => import('./depth/River'))
const FlowMap = lazy(() => import('./depth/FlowMap'))
const Stairs = lazy(() => import('./depth/Stairs'))
const DayTheatre = lazy(() => import('./depth/DayTheatre'))
const Dial = lazy(() => import('./depth/Dial'))
const Gauge = lazy(() => import('./depth/Gauge'))
const Swimlanes = lazy(() => import('./depth/Swimlanes'))

const TILTS: readonly PictureKind[] = ['skyline', 'building', 'terrain']

function draw(kind: PictureKind, ctx: MarkContext, tilt: Tilt) {
  switch (kind) {
    case 'journey': case 'flow': case 'steps': return <Path ctx={ctx} kind={kind} />
    case 'timeline': return <Timeline ctx={ctx} />
    case 'rail': return <Rail ctx={ctx} />
    case 'span': return <Span ctx={ctx} />
    case 'calendar': return <Calendar ctx={ctx} />
    case 'lanes': return <Lanes ctx={ctx} />
    case 'ring': return <Ring ctx={ctx} />
    case 'split': return <Split ctx={ctx} />
    case 'bars': return <Bars ctx={ctx} />
    case 'dots': return <Dots ctx={ctx} />
    case 'tiles': return <Tiles ctx={ctx} />
    case 'arrows': return <Arrows ctx={ctx} />
    case 'skyline': return <Skyline ctx={ctx} tilt={tilt} />
    case 'building': return <Building ctx={ctx} tilt={tilt} />
    case 'terrain': return <Terrain ctx={ctx} tilt={tilt} />
    case 'river': return <River ctx={ctx} />
    case 'flowmap': return <FlowMap ctx={ctx} />
    case 'stairs': return <Stairs ctx={ctx} />
    case 'daytheatre': return <DayTheatre ctx={ctx} />
    case 'dial': return <Dial ctx={ctx} />
    case 'gauge': return <Gauge ctx={ctx} />
    case 'swimlanes': return <Swimlanes ctx={ctx} />
  }
}

const Waiting = () => <div className="chart__fallback" role="status"><span className="visually-hidden">Loading picture</span><span className="skeleton" aria-hidden="true" /></div>

/** One picture from its data: the kit's single way in. */
export function Picture(props: PictureProps) {
  const { kind } = props.data
  const depth = (DEPTH_KINDS as readonly string[]).includes(kind)
  return (
    <PictureFrame {...props} depth={depth} tilts={TILTS.includes(kind)}
      render={(ctx, { flat, tilt }) => <Suspense fallback={<Waiting />}>{draw((flat && FLAT_KIND[kind]) || kind, flat && FLAT_KIND[kind] === 'tiles' ? { ...ctx, data: { ...ctx.data, marks: ctx.data.marks.map((m) => ({ ...m, group: m.group ?? m.lane })) } } : ctx, tilt)}</Suspense>} />
  )
}

export type { PictureData }
