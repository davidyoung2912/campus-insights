import { Button } from '../../../shared/ui/Button'
import { ArrowLeftRight, Compass, TriangleAlert } from '../../../shared/ui/icons'
import { COMPARE } from '../domain/sample'
import { Section } from './parts'

export function CompareMock() {
  return (
    <>
      <article className="wb-card wb-card--warn">
        <p className="wb-pill wb-pill--warning"><TriangleAlert aria-hidden="true" />Unusual</p>
        <h4>The cost gap stands out; occupancy does not</h4>
        <p className="wb-meta">{COMPARE.peers}</p>
      </article>

      {COMPARE.measures.map((m) => {
        const max = Math.max(...m.rows.map((r) => r.value))
        return (
          <Section key={m.name} title={m.name}>
            <p className="wb-meta">{m.note}</p>
            <ul className="wb-bars wb-bars--compare">
              {m.rows.map((r, i) => (
                <li key={r.label}>
                  <span>{r.label}</span>
                  <span className={i === 0 ? 'wb-bar wb-bar--own' : 'wb-bar'} aria-hidden="true"><span style={{ width: `${(r.value / max) * 100}%` }} /></span>
                  <span>{r.shown}</span>
                </li>
              ))}
            </ul>
          </Section>
        )
      })}

      <table className="wb-table">
        <caption>Where Union Yard sits among the five</caption>
        <thead><tr><th scope="col">Figure</th><th scope="col">Rank</th><th scope="col">Lowest</th><th scope="col">Highest</th></tr></thead>
        <tbody>
          {COMPARE.ranks.map((r) => <tr key={r.measure}><th scope="row">{r.measure}</th><td>{r.rank}</td><td>{r.lowest}</td><td>{r.highest}</td></tr>)}
        </tbody>
      </table>
      <p className="wb-meta">Rank 1st is the best of the five.</p>

      <Button icon={ArrowLeftRight} block>Change what it is compared with</Button>
      <Button icon={Compass} variant="secondary" block>Ask Winston about the difference</Button>
    </>
  )
}
