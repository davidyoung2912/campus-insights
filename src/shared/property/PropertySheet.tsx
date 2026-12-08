import type { ReactNode } from 'react'
import { Banner } from '../ui/Banner'
import { Button } from '../ui/Button'
import { Card } from '../ui/Card'
import { SelectField } from '../ui/Field'
import { RefreshCw } from '../ui/icons'
import { PageLoading } from '../ui/Skeleton'
import type { PlainFigure } from '../tools/pageFigures'
import { useReportFigures } from '../tools/useReportFigures'
import { useWorkspace } from '../workspace/useWorkspace'
import { saveProblem } from './saveProblem'
import type { usePropertySheet } from './usePropertySheet'

/** The states around a property page: choose a property, loading, failed, and the last save that did not work. */
export function PropertySheet<T>({ sheet, figures, children }: {
  sheet: ReturnType<typeof usePropertySheet<T>>
  /** The page's headline numbers, for the tools that read the page. Declare it outside the screen. */
  figures?: (data: T) => readonly PlainFigure[]
  children: (data: T) => ReactNode
}) {
  const { filters, selection, setSelection } = useWorkspace()
  const { propertyId, query, save } = sheet
  useReportFigures(propertyId ? query.data : undefined, figures)
  if (!propertyId) {
    const options = (filters?.properties ?? []).filter((p) => !selection?.regionId || p.regionId === selection.regionId).map((p) => ({ value: p.propertyId, label: p.propertyName }))
    return (
      <Card>
        <h2>Choose a property</h2>
        <p className="muted">This page works one property at a time. The choice is the same one as in the bar above.</p>
        <SelectField label="Property" value="" emptyLabel="Choose…" options={options} onChange={(id) => { if (selection && id) setSelection({ ...selection, propertyId: id }) }} />
      </Card>
    )
  }
  if (query.isPending) return <PageLoading label="Loading" />
  if (query.isError) {
    return (
      <Banner kind="warning" title="This could not be loaded" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
        <p>{saveProblem(query.error)}</p>
      </Banner>
    )
  }
  return (
    <>
      {save.isError && <Banner kind="danger" title="That was not saved"><p>{saveProblem(save.error)}</p></Banner>}
      {children(query.data.data)}
    </>
  )
}
