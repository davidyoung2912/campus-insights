import { lazy, Suspense } from 'react'
import type { ToolsDrawerProps } from '../shared/tools/toolsSlot'

const Drawer = lazy(() => import('../features/tools/ui/EverydayToolDrawer'))

/** The tools drawer of the apps with no Insights workspace, offered to their frames through `ToolsDrawerContext`. Created once, here, because `shared/` cannot import a feature. */
export function EverydayToolsDrawer(props: ToolsDrawerProps) {
  return <Suspense fallback={null}><Drawer {...props} /></Suspense>
}
