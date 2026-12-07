import { Card } from '../../../shared/ui/Card'
import { Info } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'

/** About: an executive summary of the app. Reachable from the logo, signed in or not, so it holds no data from the API. */
export default function AboutScreen() {
  return (
    <>
      <PageHeader title="About Campus Insights" subtext="An executive summary" icon={Info} back />
      <div className="page">
        <Card info>
          <h2>What it is</h2>
          <p>
            Campus Insights is student-housing operating intelligence in one place. It shows how a portfolio is leasing, filling and performing,
            tells each role what needs attention, and shows where every figure came from.
          </p>
        </Card>
        <Card>
          <h2>Who it is for</h2>
          <p>
            Sixteen roles each get their own workspace: from analysts and property and regional managers to finance, operations, marketing,
            asset and executive leaders. What you can see follows your role and the properties you are granted, and the server enforces it.
          </p>
        </Card>
        <Card>
          <h2>What it gives you</h2>
          <ul>
            <li><strong>One set of definitions.</strong> Occupancy, leasing pace, funnel and cancellation figures are calculated once, on the server, from a documented metric dictionary.</li>
            <li><strong>Honest numbers.</strong> A figure that cannot be worked out says so. It is never shown as zero.</li>
            <li><strong>Trust at a glance.</strong> Every figure carries its freshness and certification: Current, Stale, Partial, Not certified or Illustrative.</li>
            <li><strong>Works where you do.</strong> Built phone first, scaling to tablet and desktop, with three themes, adjustable text size and keyboard and screen-reader support.</li>
          </ul>
        </Card>
        <Card>
          <h2>The data</h2>
          <p>
            This is a standalone demonstration. The portfolio of 16 properties, 11,000 beds, 9 campuses and 4 regions, and every university,
            person and figure in it, is fictional and synthetic. Nothing here describes a real company.
          </p>
        </Card>
      </div>
    </>
  )
}
