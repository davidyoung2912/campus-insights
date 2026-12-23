import { useEffect, useState, type CSSProperties, type ReactNode } from 'react'
import { Link } from 'react-router'
import { LinkButton } from '../../../shared/ui/Button'
import { BookOpen, ChevronDown, ChevronUp } from '../../../shared/ui/icons'
import { PRODUCTS } from '../../../shared/product/product'
import { Logo } from '../../../shared/ui/Logo'
import { DataScopePromo } from '../../../shared/datascope/DataScopePromo'
import { loadCollapsedSections, saveCollapsedSections } from '../domain/collapsedSections'
import { LAUNCHER_HIDDEN_HEADING, LAUNCHER_PROMPT, LAUNCHER_SECTIONS } from '../domain/launcher'
import '../../../styles/launcher.css'

/**
 * The first page a signed-out person sees: a card for each app, grouped by who uses it. The whole card is the target of one link on its name (stretched over the card); Learn More is a second link above it.
 * Choosing a product never signs anyone in.
 */
export default function Launcher({ top }: { /** The suite header and its page links, drawn above the cards (composed by the app, so this feature imports nothing from About). */ top?: ReactNode }) {
  const [closed, setClosed] = useState(loadCollapsedSections)
  const toggle = (id: string) => {
    const next = new Set(closed)
    if (!next.delete(id)) next.add(id)
    setClosed(next)
    saveCollapsedSections(next)
  }
  useEffect(() => {
    document.title = 'Choose your Campus app'
  }, [])
  return (
    <main className="page launcher" id="main" tabIndex={-1}>
      {top ?? <h1 className="visually-hidden">{LAUNCHER_HIDDEN_HEADING}</h1>}
      <p className="launcher__prompt">{LAUNCHER_PROMPT}</p>
      <DataScopePromo to="/one/datascope" title="New across Campus One: DataScope" text="See the figure, then take it apart: ask a question, turn the answer, explain it and act on it." />
      {LAUNCHER_SECTIONS.map((section) => {
        const open = !closed.has(section.id)
        const Chevron = open ? ChevronUp : ChevronDown
        return (
          <section key={section.id} className="launcher__section" aria-labelledby={`launch-section-${section.id}`}>
            <h2 className="launcher__heading" id={`launch-section-${section.id}`}>
              <button type="button" className="launcher__toggle" aria-expanded={open} aria-controls={`launch-cards-${section.id}`} onClick={() => toggle(section.id)}>
                <Chevron className="btn__icon" aria-hidden="true" />{section.title}
              </button>
            </h2>
            <ul className="launcher__cards" id={`launch-cards-${section.id}`} hidden={!open}>
              {section.cards.map((card) => (
                <li key={card.id}>
                  <div className={`launch-card launch-card--${card.id}`} style={{ '--card-accent': card.accent } as CSSProperties}>
                    <span className="launch-card__audience">{card.audience}</span>
                    <Logo className="launch-card__logo" size={176} decorative product={card.id} />
                    <Link to={card.to} className="launch-card__name launch-card__link" id={`launch-${card.id}-name`} aria-describedby={`launch-${card.id}-slogan`}>{card.name}</Link>
                    <span className="launch-card__tagline">{card.tagline}</span>
                    <span className="launch-card__slogan" id={`launch-${card.id}-slogan`}>{card.slogan}</span>
                    <LinkButton icon={BookOpen} to={PRODUCTS[card.id].aboutPath} variant="secondary" className="launch-card__learn">Learn More</LinkButton>
                    <span className="launch-card__closing">{card.closing}</span>
                  </div>
                </li>
              ))}
            </ul>
          </section>
        )
      })}
    </main>
  )
}
