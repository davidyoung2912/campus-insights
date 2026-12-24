import { Button } from '../../../shared/ui/Button'
import { Compass, ExternalLink, FolderOpen, MessageCircleQuestion } from '../../../shared/ui/icons'
import { EXPLORE } from '../domain/sample'
import { Section } from './parts'

const thousands = (n: number) => `$${n.toLocaleString('en-US')}K`

export function ExploreMock() {
  const max = Math.max(...EXPLORE.buildings.map((b) => b.over))
  return (
    <>
      <article className="wb-card wb-card--lead">
        <table className="wb-table">
          <caption>Accounts driving the gap, year to date</caption>
          <thead><tr><th scope="col">Account</th><th scope="col">Budget</th><th scope="col">Actual</th><th scope="col">Over</th></tr></thead>
          <tbody>
            {EXPLORE.accounts.map((a) => <tr key={a.label}><th scope="row">{a.label}</th><td>{thousands(a.budget)}</td><td>{thousands(a.actual)}</td><td>+{thousands(a.over)}</td></tr>)}
          </tbody>
          <tfoot><tr><th scope="row">Total</th><td>{thousands(EXPLORE.total.budget)}</td><td>{thousands(EXPLORE.total.actual)}</td><td>+{thousands(EXPLORE.total.over)}</td></tr></tfoot>
        </table>
      </article>

      <Section title="Utilities over budget by building">
        <ul className="wb-bars">
          {EXPLORE.buildings.map((b) => (
            <li key={b.label}>
              <span>{b.label}</span>
              <span className="wb-bar" aria-hidden="true"><span style={{ width: `${(b.over / max) * 100}%` }} /></span>
              <span>{thousands(b.over)}</span>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="Try asking">
        <div className="wb-asks">
          {EXPLORE.questions.map((q) => <Button key={q} icon={MessageCircleQuestion} variant="secondary" className="btn--small">{q}</Button>)}
        </div>
      </Section>

      <Section title="Saved explorations" count={EXPLORE.saved.length}>
        <ul className="wb-list">
          {EXPLORE.saved.map((s) => (
            <li key={s.name} className="wb-row">
              <FolderOpen aria-hidden="true" />
              <span><strong>{s.name}</strong><span className="wb-meta">{s.note}</span></span>
            </li>
          ))}
        </ul>
      </Section>

      <Button icon={ExternalLink} block>Open in DataScope</Button>
      <Button icon={Compass} variant="secondary" block>Ask Winston about these figures</Button>
    </>
  )
}
