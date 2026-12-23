import { useState } from 'react'
import { useQueries } from '@tanstack/react-query'
import { getDashboard, type DashboardPage } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { Printer } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { WidgetBoard } from '../../../shared/widgets/ui/WidgetBoard'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useReportReading } from '../../../shared/tools/useReportReading'
import { PACK_LAYOUTS, packReadiness } from '../logic/studioModel'

/** A pack is its dashboards under your own access, with your commentary, laid out for the printer. "Save as PDF" in the print dialog makes the file. */
export default function PacksScreen() {
  const { owner, filters } = useWorkspace()
  const [code, setCode] = useState(PACK_LAYOUTS[0].code)
  const [propertyId, setPropertyId] = useState('')
  const [commentary, setCommentary] = useState('')
  const [now] = useState(() => Date.now())
  const layout = PACK_LAYOUTS.find((l) => l.code === code) ?? PACK_LAYOUTS[0]
  const needsProperty = layout.code === 'property'
  const query: Record<string, string> = needsProperty && propertyId ? { propertyId } : {}
  const pages = useQueries({
    queries: layout.dashboards.map((d) => ({
      queryKey: queryKeys.analytics(owner, `pack-${d}`, query),
      queryFn: ({ signal }: { signal: AbortSignal }) => getDashboard(d as DashboardPage, query, signal),
      enabled: !needsProperty || !!propertyId,
    })),
  })
  const loaded = pages.some((p) => p.data) && !pages.some((p) => p.isLoading)
  useReportReading('pack-freshness', loaded ? packReadiness(layout.dashboards.map((d, i) => {
    const page = pages[i]?.data
    return page
      ? {
          title: page.data.title, dataStatus: page.meta.dataStatus, asOfUtc: page.meta.asOfUtc, warnings: page.meta.warnings,
          uncertified: [...page.data.kpis, ...page.data.widgets.flatMap((w) => w.kpis ?? [])].filter((k) => k.metric.certificationStatus !== 'CERTIFIED').length,
        }
      : { title: `The ${d} page` }
  })) : null)
  return (
    <>
      <PageHeader title="Printable packs" subtext="Board, investor, partner, lender and property layouts" icon={Printer} back />
      <div className="page">
        <div className="no-print">
          <SelectField label="Pack" value={code} options={PACK_LAYOUTS.map((l) => ({ value: l.code, label: l.title }))} onChange={setCode} />
          {needsProperty && <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />}
          <div className="field">
            <div className="field__top"><label htmlFor="pack-commentary">Commentary</label></div>
            <textarea id="pack-commentary" className="field__input" rows={4} maxLength={4000} value={commentary} onChange={(e) => setCommentary(e.target.value)} />
          </div>
          <Button icon={Printer} onClick={() => window.print()}>Print or save as PDF</Button>
        </div>
        <h2 className="print-only">{layout.title}</h2>
        <p className="print-only">Synthetic demonstration data. The commentary is the preparer’s own words.</p>
        {commentary.trim() && <Card><h2>Commentary</h2><p className="pre-wrap">{commentary}</p></Card>}
        {pages.map((page, i) => (
          <section key={layout.dashboards[i]}>
            {page.isError && <Banner kind="warning" title={`The ${layout.dashboards[i]} pages are not available to you`}><p>They are left out of this pack.</p></Banner>}
            {page.data && (
              <>
                <h2>{page.data.data.title}</h2>
                <WidgetBoard cells={page.data.data.widgets.map((w) => ({ id: `${layout.dashboards[i]}:${w.key}`, widget: w, asOfUtc: page.data.meta.asOfUtc, now }))} />
              </>
            )}
          </section>
        ))}
      </div>
    </>
  )
}
