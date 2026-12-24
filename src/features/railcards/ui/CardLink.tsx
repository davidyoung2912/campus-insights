import { ArrowRight } from '../../../shared/ui/icons'

/** A card only summarizes: its link opens the drawer that completes the job. */
export function CardLink({ label, onClick }: { label: string; onClick: () => void }) {
  return (
    <button type="button" className="rail-card__link rail-card__link--button" onClick={onClick}>
      <ArrowRight aria-hidden="true" className="btn__icon" />
      <span>{label}</span>
    </button>
  )
}
