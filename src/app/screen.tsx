import { lazy, Suspense, type ComponentType } from 'react'
import { MIN_PAGE_LOADING_MS } from '../shared/design/loading'
import { PageLoading } from '../shared/ui/Skeleton'

/**
 * A screen loaded on demand, so the first page only carries the frame. Call it once per screen at module level (the lazy component must not be
 * created during render). A failed load is caught by the error boundary.
 */
export function screen(load: () => Promise<{ default: ComponentType }>): ComponentType {
  // The first visit to a screen shows the loading card for at least the minimum, so a fast load is a steady card and not a flash. Later visits have the code already.
  const Lazy = lazy(() => Promise.all([load(), new Promise((done) => setTimeout(done, MIN_PAGE_LOADING_MS))]).then(([module]) => module))
  return function LazyScreen() {
    return (
      <Suspense fallback={<PageLoading />}>
        <Lazy />
      </Suspense>
    )
  }
}
