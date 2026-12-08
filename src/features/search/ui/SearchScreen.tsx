import { useState } from 'react'
import { Link, useLocation } from 'react-router'
import { Card } from '../../../shared/ui/Card'
import { Button } from '../../../shared/ui/Button'
import { Field } from '../../../shared/ui/Field'
import { Search } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useSearch } from '../hooks/useSearch'
import { MAX_SEARCH, MIN_SEARCH, groupHits, normaliseQuery, safeRoute } from '../logic/searchModel'

/** Search across the properties, actions, metrics, projects and reports you can reach. Results are the server's: what you cannot see is not searched. */
export default function SearchScreen() {
  // Keyed on the visit, so a second hand-over from the command bar while already here is taken up.
  const location = useLocation()
  return <SearchPage key={location.key} handed={(location.state as { q?: unknown } | null)?.q} />
}

function SearchPage({ handed }: { handed: unknown }) {
  // The command bar hands over what was typed there.
  const first = typeof handed === 'string' ? handed : ''
  const [text, setText] = useState(first)
  const [query, setQuery] = useState<string | null>(() => normaliseQuery(first))
  const [problem, setProblem] = useState<string | null>(null)
  const result = useSearch(query)
  const data = result.data?.data
  const groups = data ? groupHits(data.hits) : []
  return (
    <>
      <PageHeader title="Search" subtext="Properties, actions, metrics, projects and reports" icon={Search} back />
      <div className="page">
        <form role="search" onSubmit={(e) => { e.preventDefault(); const q = normaliseQuery(text); setProblem(q ? null : `Search for ${MIN_SEARCH} to ${MAX_SEARCH} characters.`); setQuery(q) }} noValidate>
          <Field label="Search" maxLength={MAX_SEARCH} value={text} onChange={(e) => setText(e.target.value)} {...(problem ? { error: problem } : {})} />
          <Button icon={Search} type="submit">Search</Button>
        </form>
        {result.isFetching && <p role="status">Searching</p>}
        {result.isError && <p role="alert">The search did not work. Try again.</p>}
        {data && (
          <p className="muted" role="status">{data.hits.length === 0 ? `Nothing found for “${data.query}”.` : `${data.hits.length} result${data.hits.length === 1 ? '' : 's'} for “${data.query}”.`} Searched: {data.kindsSearched.join(', ').toLowerCase() || 'nothing you have access to'}.</p>
        )}
        {groups.map((g) => (
          <section key={g.kind} aria-label={g.label} className="page__section">
            <h2>{g.label}</h2>
            <Card>
              <ul className="plain">
                {g.hits.map((h, i) => <li key={`${h.kind}-${h.id ?? h.title}-${i}`}><Link to={safeRoute(h.route)}>{h.title}</Link>{h.subtitle ? <span className="muted"> {h.subtitle}</span> : null}</li>)}
              </ul>
            </Card>
          </section>
        ))}
      </div>
    </>
  )
}
