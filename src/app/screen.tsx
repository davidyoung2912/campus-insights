import { lazy, Suspense, type ComponentType } from 'react'
import { PageLoading } from '../shared/ui/Skeleton'

/**
 * A screen loaded on demand, so the first page only carries the frame. Call it once per screen at module level (the lazy component must not be
 * created during render). A failed load is caught by the error boundary.
 */
export function screen(load: () => Promise<{ default: ComponentType }>): ComponentType {
  const Lazy = lazy(load)
  return function LazyScreen() {
    return (
      <Suspense fallback={<PageLoading />}>
        <Lazy />
      </Suspense>
    )
  }
}
