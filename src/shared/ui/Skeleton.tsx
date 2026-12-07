/** A grey placeholder block while content loads. Hidden from screen readers; the region around it announces loading. */
export function Skeleton({ height = '1rem', width = '100%' }: { height?: string; width?: string }) {
  return <div className="skeleton" aria-hidden="true" style={{ height, width }} />
}

/** A page-sized loading state: a status for screen readers and a few skeleton lines. */
export function PageLoading({ label = 'Loading' }: { label?: string }) {
  return (
    <div className="page" role="status" aria-live="polite">
      <span className="visually-hidden">{label}</span>
      <Skeleton height="6rem" />
      <Skeleton height="1.25rem" width="60%" />
      <Skeleton height="1.25rem" width="80%" />
    </div>
  )
}
