import { useEffect, type CSSProperties } from 'react'
import { Link } from 'react-router'
import { Logo } from '../../../shared/ui/Logo'
import { LAUNCHER_CARDS, LAUNCHER_HIDDEN_HEADING, LAUNCHER_PROMPT } from '../domain/launcher'
import '../../../styles/launcher.css'

/**
 * The first page a signed-out person sees: six cards, one for each product. Each card is one link (the whole card is the target), named by its heading.
 * Choosing a product never signs anyone in.
 */
export default function Launcher() {
  useEffect(() => {
    document.title = 'Choose your Campus app'
  }, [])
  return (
    <main className="page launcher" id="main" tabIndex={-1}>
      <h1 className="visually-hidden">{LAUNCHER_HIDDEN_HEADING}</h1>
      <p className="launcher__prompt">{LAUNCHER_PROMPT}</p>
      <ul className="launcher__cards">
        {LAUNCHER_CARDS.map((card) => (
          <li key={card.id}>
            <Link to={card.to} className={`launch-card launch-card--${card.id}`} aria-labelledby={`launch-${card.id}-name`} aria-describedby={`launch-${card.id}-slogan`} style={{ '--card-accent': card.accent } as CSSProperties}>
              <span className="launch-card__audience">{card.audience}</span>
              <Logo className="launch-card__logo" size={176} decorative product={card.id} />
              <span className="launch-card__name" id={`launch-${card.id}-name`}>{card.name}</span>
              <span className="launch-card__tagline">{card.tagline}</span>
              <span className="launch-card__slogan" id={`launch-${card.id}-slogan`}>{card.slogan}</span>
              <span className="launch-card__closing">{card.closing}</span>
            </Link>
          </li>
        ))}
      </ul>
    </main>
  )
}
