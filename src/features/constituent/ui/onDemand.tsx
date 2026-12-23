import { createElement, lazy, Suspense, type ComponentType, type ReactNode } from 'react'
import { PageLoading } from '../../../shared/ui/Skeleton'

/**
 * The named page components of one module, each downloaded when first drawn (docs/bundle-size-plan.md, BS2). Call it, and the function it returns, at module level only:
 * a lazy component must not be created during render. Unlike app/screen.tsx there is no minimum loading time, because these are pages within a screen. A failed load is
 * caught by the error boundary.
 */
export function pagesOf<M>(load: () => Promise<M>, waiting: ReactNode = <PageLoading />) {
  return <K extends keyof M>(name: K): M[K] => {
    const Lazy = lazy(async () => ({ default: (await load())[name] as ComponentType<object> }))
    const OnDemand = (props: object) => <Suspense fallback={waiting}>{createElement(Lazy, props)}</Suspense>
    return OnDemand as M[K]
  }
}
