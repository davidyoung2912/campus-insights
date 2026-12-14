import { useState } from 'react'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { Info, Search } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useAssumptions, useGlossary } from '../hooks/useGovernance'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'

/** The business glossary with its approved synonyms, and the assumption register, for everyone who can read the portfolio. Read-only: administrators change the register on the Governance screen. */
export default function ReferenceScreen() {
  const [text, setText] = useState('')
  const [search, setSearch] = useState('')
  const glossary = useGlossary(search)
  const assumptions = useAssumptions()
  return (
    <>
      <PageHeader title="Glossary and assumptions" subtext="What the terms mean and what is assumed" icon={Info} back />
      <div className="page">
        <section aria-labelledby="gl-heading" className="page__section">
          <h2 id="gl-heading">Business glossary</h2>
          <form onSubmit={(e) => { e.preventDefault(); setSearch(text.trim()) }} role="search">
            <Field label="Search terms" hint="A term, a synonym or a word in a definition." value={text} maxLength={80} onChange={(e) => setText(e.target.value)} />
            <Button icon={Search} type="submit">Search</Button>
          </form>
          {glossary.isError && <p role="alert">The glossary could not be loaded.</p>}
          {glossary.data && glossary.data.data.items.length === 0 && <p>No term matches “{search}”.</p>}
          {glossary.data?.data.items.map((t) => (
            <Card key={t.term}>
              <h3>{t.term}</h3>
              <p>{t.definition}</p>
              {t.synonyms.length > 0 && <p className="muted">Also called: {t.synonyms.join(', ')}</p>}
              {t.metricCode && <p className="muted">Metric {t.metricCode}</p>}
            </Card>
          ))}
        </section>
        <section aria-labelledby="as-heading" className="page__section">
          <h2 id="as-heading">Assumption register</h2>
          <p className="muted">Every property, university, figure and user is synthetic. These are the rules and defaults that are assumed rather than verified.</p>
          {assumptions.isError && <p role="alert">The register could not be loaded.</p>}
          {assumptions.data && (
            <ManagedTable
              tableId="reference-assumptions"
              title="Assumptions"
              guideOnly
              columns={[
                { key: 'assumption', label: 'Assumption', dataType: 'TEXT' },
                { key: 'area', label: 'Area', dataType: 'TEXT' },
                { key: 'status', label: 'Status', dataType: 'TEXT' },
                { key: 'reviewed', label: 'Reviewed', dataType: 'TEXT' },
              ]}
              rows={assumptions.data.data.items.map((a) => ({ id: a.assumptionCode, statement: a.statement, assumption: a.assumptionCode, area: a.areaCode, status: a.statusCode.charAt(0) + a.statusCode.slice(1).toLowerCase(), reviewed: a.reviewedOn ?? 'Not reviewed' }))}
              rowKey={(r) => String(r.id)}
              renderCell={(c, r) => (c.key === 'assumption' ? <>{String(r.assumption)}<br /><span className="muted">{String(r.statement)}</span></> : undefined)}
            />
          )}
        </section>
      </div>
    </>
  )
}
