import { Card } from '../../../shared/ui/Card'
import { BookOpen } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { LIVING_WORDS } from '../domain/livingGlossary'

/** Words we use: the app's own terms in plain English. */
export default function LivingWords() {
  return (
    <>
      <PageHeader title="Words we use" subtext="What the words in Campus Living mean" icon={BookOpen} back />
      <div className="page">
        <Card>
          <dl className="living-facts">
            {[...LIVING_WORDS].sort((a, b) => a.term.localeCompare(b.term)).map((w) => <div key={w.term}><dt>{w.term}</dt><dd>{w.meaning}</dd></div>)}
          </dl>
        </Card>
      </div>
    </>
  )
}
