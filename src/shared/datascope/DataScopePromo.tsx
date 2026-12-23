import { useId } from 'react'
import logo from '../../assets/logos/datascope-logo.webp'
import { LinkButton } from '../ui/Button'
import { Telescope } from '../ui/icons'

/** DataScope introduced on a welcome or overview page: the badge, what it does, a few questions and the way to read more. */
export function DataScopePromo({ to, title, text, questions = [], action = 'Explore DataScope' }: { to: string; title: string; text: string; questions?: readonly string[]; action?: string }) {
  const id = useId()
  return (
    <section className="ds-promo" aria-labelledby={id}>
      <img className="ds-promo__logo" src={logo} alt="" width={120} height={120} />
      <div>
        <h2 id={id} className="ds-promo__title">{title}</h2>
        <p>{text}</p>
        {questions.length > 0 && <ul className="ds-promo__questions">{questions.map((q) => <li key={q}>{q}</li>)}</ul>}
        <LinkButton icon={Telescope} to={to}>{action}</LinkButton>
      </div>
    </section>
  )
}
