/**
 * What's Next: the six roadmap concepts as data, from docs/CampusInsights_Whats_Next_Strategic_Expansion_Roadmap.md, scrubbed for this site. Every capability and
 * delivery stage carries a Build label (Built, Partly built, Proposed) that says what the demonstration can actually do today; src/features/about/domain/next.test.ts keeps
 * the shape honest. Never name a real company or person here: the roadmap's competitor names, stakeholder names and market statistics were left out on purpose.
 */

export type Build = 'Built' | 'Partly built' | 'Proposed'

export interface Capability {
  key: string
  title: string
  status: Build
  lead: string
  items: readonly string[]
  /** What the demonstration does today for this capability (empty when nothing). */
  today: string
  /** What is still missing (empty when nothing). */
  missing: string
  /** A table instead of a list (the twelve agents). The last column is what exists today. */
  table?: { head: readonly string[]; rows: readonly (readonly string[])[] }
}

export interface Stage { stage: string; title: string; status: Build; text: string }
export interface Titled { title: string; text: string }

export interface Concept {
  slug: string
  name: string
  logo: 'market' | 'agentic' | 'asset' | 'development' | 'partnerships' | 'strategy'
  wave: string
  short: string
  tagline: string
  value: string
  /** Demonstration accounts that can look at the nearest built things. */
  tryAs: readonly string[]
  vision: readonly string[]
  disciplines: readonly Titled[]
  problem: string
  questions: readonly string[]
  principles: readonly Titled[]
  capabilities: readonly Capability[]
  /** Agentic Operations only: the autonomy levels, with the last column what exists today. */
  autonomy?: { head: readonly string[]; rows: readonly (readonly string[])[] }
  engine: { mycroft: readonly string[]; charts: readonly string[]; winston: readonly string[] }
  workflow: { title: string; steps: readonly string[]; takeaway: string }
  people: { roles: readonly string[]; sources: readonly string[]; needs: readonly string[] }
  measures: readonly string[]
  delivery: readonly Stage[]
  closing: string
}

export interface Foundation { title: string; text: string; status: Build; today: string }
export interface Wave { wave: string; focus: string; concepts: string; why: string; status: Build }

export const BUILD_LABELS: readonly Build[] = ['Built', 'Partly built', 'Proposed']

/** The three-way count of a concept's capabilities, for the card on the hub and the summary on its page. */
export function buildCounts(c: Concept): Record<Build, number> {
  const out: Record<Build, number> = { Built: 0, 'Partly built': 0, Proposed: 0 }
  for (const cap of c.capabilities) out[cap.status] += 1
  return out
}

export const conceptFor = (slug: string | undefined): Concept | undefined => CONCEPTS.find((c) => c.slug === slug)

export const nextConcept = (slug: string): Concept | undefined => {
  const i = CONCEPTS.findIndex((c) => c.slug === slug)
  return i < 0 ? undefined : CONCEPTS[i + 1]
}

export const previousConcept = (slug: string): Concept | undefined => {
  const i = CONCEPTS.findIndex((c) => c.slug === slug)
  return i > 0 ? CONCEPTS[i - 1] : undefined
}

export const CONCEPTS: readonly Concept[] = [
  {
    "slug": "market",
    "name": "Market & Revenue Intelligence",
    "logo": "market",
    "wave": "Wave 1: current operating value",
    "short": "Understand university markets, competitors and demand, and turn that into leasing and pricing decisions.",
    "tagline": "Understand the market. Optimize every opportunity.",
    "value": "Better market selection, leasing decisions, revenue protection and pricing discipline.",
    "tryAs": [
      "demo.leasing",
      "demo.marketing",
      "demo.regional.east"
    ],
    "vision": [
      "Market & Revenue Intelligence combines the portfolio's own operating performance with approved outside information about universities, enrolment, student-housing supply, competitors, rents and leasing pace.",
      "It helps a company understand not only how its properties are performing, but why, what may happen next and what commercial response may be appropriate."
    ],
    "disciplines": [
      {
        "title": "Market intelligence",
        "text": "University markets, competing supply, enrolment, local demand and investment conditions."
      },
      {
        "title": "Revenue intelligence",
        "text": "Property demand, leasing velocity, inventory, rent realization, concessions and renewal performance."
      }
    ],
    "problem": "Student housing is seasonal and locally driven. A national average can hide large differences between universities: two similar properties can have very different prospects because one serves a supply-constrained campus with steady enrolment and the other faces new deliveries or falling enrolment.",
    "questions": [
      "Which university markets are becoming more attractive, or more exposed?",
      "Where is new competing supply likely to affect pricing and occupancy?",
      "Which properties are gaining or losing competitive position?",
      "Is a result changing because of demand, supply, pricing, conversion or execution?",
      "Which bed types, lease terms or amenities command a premium?",
      "Where are concessions rising, and do they produce enough conversion to justify the cost?",
      "Which marketing channels produce qualified demand and executed leases?",
      "Which properties have the strongest revenue opportunity for the next leasing cycle?"
    ],
    "principles": [
      {
        "title": "No opaque market score",
        "text": "Show the dimensions and the trade-offs. A market is never reduced to one number nobody can explain."
      },
      {
        "title": "Every outside figure keeps its provenance",
        "text": "Source, observation date, licence and confidence travel with the figure."
      },
      {
        "title": "Recommend and explain first",
        "text": "Pricing and concession support starts as explanation and recommendation. Nothing changes a price or concession automatically."
      }
    ],
    "capabilities": [
      {
        "key": "A",
        "title": "University and market intelligence",
        "status": "Partly built",
        "lead": "A profile for each university market, built from transparent dimensions.",
        "items": [
          "Enrolment history and published forecasts, by student segment where available",
          "On-campus housing capacity and announced expansion",
          "Purpose-built and shadow-market off-campus supply, deliveries and proposed development",
          "Campus geography and market boundaries",
          "Market rent history and leasing-season patterns",
          "Market-risk and data-confidence indicators"
        ],
        "today": "The Market and demand review shows enrolment change, new supply and beds per student. A person can watch a supply change and use a market reading as a forecast assumption, and exception rules flag new supply and falling enrolment. It runs on synthetic data.",
        "missing": "Licensed outside feeds, supply pipeline maps, campus geography and market-risk indicators."
      },
      {
        "key": "B",
        "title": "Competitive property intelligence",
        "status": "Partly built",
        "lead": "A configurable competitive set for each property, with sourced observations.",
        "items": [
          "Peers chosen by distance, quality, bed and unit configuration, furnishing and amenities",
          "Rent and concession positioning and lease-term structure",
          "Availability and preleasing where licensed",
          "New supply and renovations",
          "Where the property is above or below peers on price, product or leasing trajectory"
        ],
        "today": "Pricing compares each floor plan's rate with a surveyed competitor average and says whether it sits above, below or in line, alongside how fast it is leasing. The Market review lets a person log a rent survey.",
        "missing": "Configurable competitive sets, amenity and bed-type matching, and availability or preleasing feeds."
      },
      {
        "key": "C",
        "title": "Leasing and revenue performance",
        "status": "Built",
        "lead": "Market context joined to the property's own leasing numbers.",
        "items": [
          "Leasing pace against target and prior term",
          "Lead volume, source mix, stage conversion and aging",
          "Cancellations and fallout; renewal timing and conversion",
          "Asking rent against effective rent, and concessions",
          "Forecast occupancy and revenue"
        ],
        "today": "Pace curves against target and last year, the funnel with stage aging, cancellations, renewals, rent realization, concessions, occupancy forecasts with an accuracy report and a sell-out projection are all in the app.",
        "missing": ""
      },
      {
        "key": "D",
        "title": "Pricing and concession decision support",
        "status": "Partly built",
        "lead": "Recommendation and explanation, never an automatic change.",
        "items": [
          "Rent recommendations by property, bed type and lease term",
          "Concession guardrails by preleasing phase and inventory risk",
          "Renewal-offer segmentation and timing",
          "Amenity premiums where the data supports them",
          "Effective-rent comparisons and revenue sensitivity"
        ],
        "today": "The Pricing screen shows where each floor plan's rate sits against the market and demand, limits any proposed change to a set percentage, and the rate-check and renewal-price tools show the arithmetic. It describes what the numbers show and recommends no price.",
        "missing": "Model-based recommendations, concession guardrails by phase and attribute premiums."
      },
      {
        "key": "E",
        "title": "Marketing effectiveness",
        "status": "Partly built",
        "lead": "Campaign cost connected to leasing outcomes, not just lead volume.",
        "items": [
          "Cost per lead, qualified lead, tour, application and executed lease",
          "Source attribution, with its confidence stated",
          "Lead response timing",
          "Conversion by property and campaign cohort",
          "Campaign performance relative to available inventory"
        ],
        "today": "The Marketing dashboard follows spend, leads, applications and executed leases by channel using first-source attribution, and prints that attribution rule with every answer. Lead-performance measures are included.",
        "missing": "Multi-touch attribution and cohort lag against spend."
      }
    ],
    "engine": {
      "mycroft": [
        "Detects markets with rising supply exposure or weakening enrolment indicators",
        "Finds properties falling behind comparable leasing curves, and whether the gap is concentrated in specific bed types",
        "Spots unusual concession increases or rent-realization deterioration",
        "Finds channels producing more leads but fewer executed leases",
        "Monitors renewal cohorts below expected conversion",
        "Raises a finding only when materiality, persistence and data quality justify attention"
      ],
      "charts": [
        "University market comparison maps",
        "Preleasing and rent-growth time series",
        "Competitive rent and concession comparisons",
        "Leasing-pace curves, funnels and stage-aging charts",
        "Cohort conversion and renewal curves",
        "Cost-per-lease and channel-performance charts",
        "Market and property scatter plots and opportunity matrices"
      ],
      "winston": [
        "Explains why a market or property is flagged",
        "Compares properties with relevant competitors and cohorts",
        "Investigates where leasing pace is breaking down, and separates known facts from uncertain explanations",
        "Prepares leasing or marketing review briefs",
        "Evaluates approved pricing and concession scenarios",
        "Recommends which properties or channels to review first"
      ]
    },
    "workflow": {
      "title": "A market becomes more competitive",
      "steps": [
        "An approved market source reports a material increase in competing beds around a university.",
        "The engine ties the supply change to the portfolio properties exposed to that market.",
        "Charts show the supply alongside current leasing pace, rents, concessions and occupancy.",
        "Winston names the most exposed properties and compares them with appropriate peers.",
        "The leasing leader decides whether to look at pricing, marketing, product positioning or execution.",
        "The review is recorded, and leasing and rent realization are checked at later points."
      ],
      "takeaway": "Outside market information becomes a specific internal portfolio decision, with a record of what was decided and what happened next."
    },
    "people": {
      "roles": [
        "Leasing operations",
        "Business analyst",
        "Marketing",
        "Asset management",
        "Regional management"
      ],
      "sources": [
        "The property-management system: approved leasing, inventory, lead, lease, renewal and property data",
        "Market data providers: bed-level rents, supply, competitors and transactions",
        "University sources: enrolment, housing capacity and announced projects",
        "Marketing systems: campaign source, cost, lead and attribution",
        "Finance: approved rent, concessions, revenue and expense"
      ],
      "needs": [
        "Market-data licences",
        "Academic-term alignment across sources",
        "Governance of competitive sets",
        "Distinct definitions of asking, effective, executed and realized rent",
        "No unsupported causal conclusions"
      ]
    },
    "measures": [
      "Time to prepare market and competitive reviews",
      "Share of the portfolio with validated competitive sets",
      "Leasing and occupancy forecast accuracy",
      "Time from a market signal to a property review",
      "Lead-to-lease conversion by source and property",
      "Effective rent and concession outcomes",
      "Renewal conversion",
      "Share of market findings that end in a documented decision"
    ],
    "delivery": [
      {
        "stage": "Stage 1",
        "title": "Market context",
        "status": "Partly built",
        "text": "Pick pilot markets, build profiles and competitor sets, add market and leasing comparisons."
      },
      {
        "stage": "Stage 2",
        "title": "Revenue performance",
        "status": "Partly built",
        "text": "Connect funnel, renewals, rent realization and marketing; add findings and Winston investigations."
      },
      {
        "stage": "Stage 3",
        "title": "Revenue optimization",
        "status": "Proposed",
        "text": "Add approved pricing and concession scenario models with human-reviewed recommendations."
      },
      {
        "stage": "Stage 4",
        "title": "Portfolio market strategy",
        "status": "Proposed",
        "text": "Connect market opportunity screening with Asset & Investment Intelligence and the Strategy Studio."
      }
    ],
    "closing": "An intelligence advantage in understanding where to compete, how to price, where to invest and how to get the most from every bed."
  },
  {
    "slug": "agentic",
    "name": "Agentic Operations",
    "logo": "agentic",
    "wave": "Wave 1: current operating value",
    "short": "Move from detecting work to helping coordinate and complete approved work, with people in control.",
    "tagline": "From identifying work to helping get it done.",
    "value": "More operating leverage, faster response and less manual coordination.",
    "tryAs": [
      "demo.pm.e001",
      "demo.coo",
      "demo.facilities"
    ],
    "vision": [
      "Agentic Operations takes Mycroft and Winston from detection and decision help to coordinated, AI-supported operating workflows. Specialized agents help people investigate exceptions, gather information, prepare work, coordinate hand-offs and, where explicitly approved, carry out narrowly defined tasks.",
      "It does not replace people, and it does not rebuild the workflows of the system of record. Its strength is coordinating work across systems, departments, properties and processes that do not fit inside one application."
    ],
    "disciplines": [
      {
        "title": "Cross-system, not in-system",
        "text": "The system of record stays authoritative for its own transactions. The agents coordinate what spans systems."
      },
      {
        "title": "Enterprise workflow intelligence",
        "text": "Apply the company's own rules and escalation paths, prioritize across the whole portfolio, and measure outcomes across functions."
      }
    ],
    "problem": "Most operating issues are not one person's job in one tool. A move-in at risk involves inspection records, work orders, leasing dates and a manager who has to chase all three. People spend their time collecting information and coordinating hand-offs instead of deciding.",
    "questions": [
      "How long from detection to someone investigating and owning the issue?",
      "Which manual steps can safely be removed?",
      "Which findings should be looked at first across the whole portfolio?",
      "What evidence was gathered, and is it enough to act on?",
      "Who needs to approve this, and what happens if they do not?",
      "Did the action actually fix the condition?"
    ],
    "principles": [
      {
        "title": "Levels of autonomy, stated plainly",
        "text": "Observe, investigate, recommend, prepare. Narrow, reversible execution only after governance is proven. Anything material stays a human decision."
      },
      {
        "title": "Procedures are approved, not improvised",
        "text": "Agents use versioned procedures that business owners approve: what counts as critical, who owns it, how escalation works."
      },
      {
        "title": "One issue, one conversation",
        "text": "The person sees a single coordinated finding, not a set of disconnected agent chats."
      }
    ],
    "capabilities": [
      {
        "key": "A",
        "title": "Agent orchestration and governance",
        "status": "Partly built",
        "lead": "One place where authorized administrators control what the agents may do.",
        "items": [
          "Register agents and define their responsibilities",
          "Configure approved tools, data sources, scopes and allowed actions",
          "Set escalation and human-approval rules",
          "Monitor activity, outcomes, failures and cost",
          "Version prompts and instructions; evaluate against test cases",
          "Disable or roll back an agent"
        ],
        "today": "Winston already runs under these controls: a fixed list of read-only tools, use cases and prohibitions, per-person and system token budgets, a kill switch for features, a usage record that stores counts only, and an evaluation set that runs in the tests.",
        "missing": "An agent registry, per-agent configuration and versioned instructions, and rollback."
      },
      {
        "key": "B",
        "title": "Specialized agents",
        "status": "Partly built",
        "lead": "Twelve bounded agents that share services and authorization. They are not independent products.",
        "items": [],
        "table": {
          "head": [
            "Agent",
            "Responsibility",
            "Example",
            "Today"
          ],
          "rows": [
            [
              "Leasing Intelligence",
              "Investigate leasing pace and funnel issues",
              "Finds stalled cohorts and prepares a property review",
              "Proposed"
            ],
            [
              "Renewal",
              "Identify renewal risk and coordinate follow-up",
              "Builds expiring cohorts with unanswered offers",
              "Proposed"
            ],
            [
              "Make-Ready",
              "Coordinate readiness dependencies",
              "Finds units with imminent move-in dates and open blockers",
              "Proposed"
            ],
            [
              "Maintenance Intelligence",
              "Investigate backlog, repeat failures and service risk",
              "Groups recurring issues and prepares a remediation plan",
              "Proposed"
            ],
            [
              "Collections Intelligence",
              "Investigate aging and collection trends",
              "Prepares authorized follow-up queues; makes no credit decisions",
              "Proposed"
            ],
            [
              "Financial Investigation",
              "Investigate unexplained variance",
              "Gathers account and property evidence for the controller",
              "Proposed"
            ],
            [
              "Procurement Intelligence",
              "Review supplier, contract and spend issues",
              "Flags duplicate-invoice candidates and contract expiry",
              "Proposed"
            ],
            [
              "Reporting",
              "Prepare recurring reporting",
              "Builds an evidence-linked monthly operating pack",
              "Partly built: report builder, snapshots and meeting packs exist; no agent"
            ],
            [
              "Compliance and Obligation",
              "Track deadlines and evidence",
              "Finds overdue deliverables and routes reminders",
              "Proposed"
            ],
            [
              "Executive Briefing",
              "Consolidate portfolio intelligence",
              "Prepares a brief on material movements and open decisions",
              "Partly built: Winston's briefing is rule-based, not an agent"
            ],
            [
              "Development Project",
              "Coordinate project risks and milestones",
              "Finds critical-path slippage and prepares an escalation brief",
              "Proposed"
            ],
            [
              "University Partnership",
              "Track partnership issues and obligations",
              "Assembles a partner review brief and open commitments",
              "Proposed"
            ]
          ]
        },
        "today": "Winston is the one assistant today: fourteen read-only tools, a daily briefing built from rules over your own exceptions and actions, and proposals you review and confirm.",
        "missing": "The specialized agents themselves."
      },
      {
        "key": "C",
        "title": "Cross-agent coordination",
        "status": "Proposed",
        "lead": "Several agents on one issue, presented as one finding.",
        "items": [
          "Detection raises the issue; a make-ready agent gathers inspection and work-order context; a leasing agent confirms move-in timing",
          "Winston presents one consolidated finding with recommended next steps",
          "The person sees a business issue, not agent chatter"
        ],
        "today": "",
        "missing": "Needs the agent runtime and Mycroft's finding lifecycle first."
      },
      {
        "key": "D",
        "title": "Agent work queue",
        "status": "Partly built",
        "lead": "See everything the agents are doing, and everything waiting on a person.",
        "items": [
          "Work initiated by agents and the evidence gathered",
          "Draft actions and items awaiting approval",
          "Human escalations and failed or blocked tasks",
          "Completed activity and outcomes still to verify"
        ],
        "today": "The Work tab holds exceptions and owned actions with due dates and follow-through, an approvals inbox holds what is waiting for a second person, and Winston's proposals are reviewed before anything is saved.",
        "missing": "A queue of work started by agents."
      },
      {
        "key": "E",
        "title": "Approved operating procedures",
        "status": "Partly built",
        "lead": "Controlled knowledge the agents follow.",
        "items": [
          "What qualifies as a critical issue and which role owns it",
          "How escalation works and which approvals are required",
          "What evidence must be kept and what actions are prohibited",
          "When a human must take over"
        ],
        "today": "Exception rules are data with a threshold and severity; the help Winston gives is fixed, approved text; separation of duties is enforced in the server.",
        "missing": "Versioned procedure documents that agents can cite."
      }
    ],
    "autonomy": {
      "head": [
        "Level",
        "Behaviour",
        "Example",
        "Today"
      ],
      "rows": [
        [
          "0 Observe",
          "Monitor and summarize",
          "Detect a work-order backlog trend",
          "Built"
        ],
        [
          "1 Investigate",
          "Retrieve and correlate evidence",
          "Identify affected properties and tickets",
          "Built"
        ],
        [
          "2 Recommend",
          "Propose a next step",
          "Recommend a facilities review",
          "Built"
        ],
        [
          "3 Prepare",
          "Draft a task or work package",
          "Prepare an assignment for approval",
          "Built"
        ],
        [
          "4 Execute a bounded action",
          "Do pre-authorized, low-risk, reversible work",
          "Create an approved internal task",
          "Proposed"
        ],
        [
          "5 Material business action",
          "Affect leases, payments, accounting, pricing, contracts or investments",
          "Always an explicit human decision, never autonomous by default",
          "Not planned"
        ]
      ]
    },
    "engine": {
      "mycroft": [
        "Creates the durable finding and works out the authorized audience and owner",
        "Tracks whether a condition is new, recurring, persistent or recovered",
        "Monitors outcomes after the action"
      ],
      "charts": [
        "Evidence, operational status, workload, age and impact",
        "Actions, escalations and outcomes in one view"
      ],
      "winston": [
        "Coordinates the experience and explains what an agent proposes",
        "Requests approval and summarizes what was done",
        "Supports hand-offs between people and agents and explains blockers"
      ]
    },
    "workflow": {
      "title": "A move-in readiness issue",
      "steps": [
        "The engine detects an upcoming move-in with unresolved readiness.",
        "A make-ready agent gathers approved inspection, work-order and scheduling information.",
        "A maintenance agent identifies outstanding work and dependencies.",
        "A leasing agent checks move-in timing and any leasing exceptions.",
        "Winston presents one consolidated finding to the property manager.",
        "The manager approves an assignment or an escalation.",
        "The action is tracked; the system of record stays authoritative for its own workflow status.",
        "The engine watches whether readiness is complete by the required date."
      ],
      "takeaway": "Less time collecting information and coordinating hand-offs. Not an AI replacing operational judgment."
    },
    "people": {
      "roles": [
        "Property manager",
        "Regional manager",
        "Leasing",
        "Facilities",
        "Operations",
        "Data administration"
      ],
      "sources": [
        "Approved access to the property-management system",
        "Other sources the issue touches",
        "Agent registry and orchestration",
        "Durable action workflow and audit trail"
      ],
      "needs": [
        "Tool permissions and scoped access",
        "Model evaluation and AI cost monitoring",
        "Defined human escalation",
        "No re-entry of data the system of record already holds"
      ]
    },
    "measures": [
      "Time from detection to investigation and assignment",
      "Manual steps removed",
      "Agent task completion and rework",
      "Human escalation and override rate",
      "False-positive and unsupported-cause rates",
      "Time to resolve the targeted exception",
      "Cost per completed workflow",
      "User trust and measurable operating outcomes"
    ],
    "delivery": [
      {
        "stage": "Stage 1",
        "title": "Copilot investigations",
        "status": "Built",
        "text": "Retrieve and summarize evidence with no write-back. Winston does this today."
      },
      {
        "stage": "Stage 2",
        "title": "Prepared workflows",
        "status": "Partly built",
        "text": "Draft tasks and briefs for human approval. Winston proposals do this for a set of actions today."
      },
      {
        "stage": "Stage 3",
        "title": "Coordinated agents",
        "status": "Proposed",
        "text": "Several agents collaborate in a defined workflow, with audit and human decision points."
      },
      {
        "stage": "Stage 4",
        "title": "Narrow approved execution",
        "status": "Proposed",
        "text": "Specific reversible actions under explicit policy, monitoring and rollback."
      }
    ],
    "closing": "AI that does more than tell people what needs attention: it helps investigate, coordinate and complete the work, while people keep the decisions that matter."
  },
  {
    "slug": "asset",
    "name": "Asset & Investment Intelligence",
    "logo": "asset",
    "wave": "Wave 2: investment connection",
    "short": "Connect operating performance to investment returns, from the first underwriting assumption to the outcome.",
    "tagline": "Connect operating performance to investment returns.",
    "value": "Better asset returns, capital allocation and acquisition decisions.",
    "tryAs": [
      "demo.asset.east",
      "demo.cfo",
      "demo.ceo"
    ],
    "vision": [
      "Asset & Investment Intelligence follows the whole asset lifecycle: acquisition, underwriting, development, leasing, operations, asset management, reinvestment, refinancing and disposition.",
      "It gives one analytical place to see what was expected from an asset, what is happening, why performance is changing and which options might improve long-term value."
    ],
    "disciplines": [
      {
        "title": "The investment thesis stays alive",
        "text": "Underwriting is kept as a living reference, not a file that is forgotten after closing."
      },
      {
        "title": "Three versions, never blurred",
        "text": "Underwriting, approved budget and current forecast are separate versions. The original is never silently overwritten."
      }
    ],
    "problem": "Investment decisions rest on underwriting models, market research and due diligence. After acquisition, performance is managed through operating systems, budgets and financial reports, and the link back to the original thesis is lost. The opportunity is to keep that link.",
    "questions": [
      "How is each asset performing against its original underwriting?",
      "Which assumptions have changed?",
      "Are rent, occupancy, concessions or expenses driving the variance?",
      "Which operating interventions appear to improve returns?",
      "Where is capital producing the greatest benefit?",
      "Which assets merit more investment, repositioning, refinancing or a disposition review?",
      "Which assumptions should change for future acquisitions?"
    ],
    "principles": [
      {
        "title": "AI commentary is not an approval",
        "text": "Winston explains and compares. Investment approvals stay with authorized decision-makers."
      },
      {
        "title": "Certified calculations, exposed sensitivities",
        "text": "Financial calculations are certified and the sensitivity assumptions are shown, not hidden."
      },
      {
        "title": "Ownership scope is verified",
        "text": "Who may see which entity or vehicle is checked on the server before any figure appears."
      }
    ],
    "capabilities": [
      {
        "key": "A",
        "title": "Asset investment profile",
        "status": "Partly built",
        "lead": "Everything about the investment case in one record, with version history.",
        "items": [
          "Acquisition date and basis, transaction costs and ownership structure",
          "Original underwriting assumptions: stabilized occupancy and rent, revenue, expense and NOI",
          "Capital plan, financing data where approved, market context and asset strategy",
          "Version history so the original can never be overwritten"
        ],
        "today": "Underwriting NOI, plan milestones, property valuations and debt service are held for each asset, and the property structure page keeps lifecycle history, annual targets approved by a second person and document records.",
        "missing": "Acquisition basis and transaction costs, a full financing record and a market context section."
      },
      {
        "key": "B",
        "title": "Underwriting-to-actual performance",
        "status": "Built",
        "lead": "Compare what was assumed with what is happening, and say which component explains the gap.",
        "items": [
          "Rent and effective rent, occupancy and lease-up, concessions",
          "Renewal and retention, collections and bad debt",
          "Operating expenses, capex and project timing",
          "NOI and other approved measures",
          "Whether a variance looks temporary, timing-related or structural"
        ],
        "today": "The Asset screen compares underwriting with actual and forecast NOI, shows the variance by driver and carries debt-service cover, valuation and plan-milestone measures. The investment figures run on synthetic best-guess data and say so.",
        "missing": ""
      },
      {
        "key": "C",
        "title": "Asset business-plan management",
        "status": "Partly built",
        "lead": "Plans, reviews and the outcome of what was tried.",
        "items": [
          "Annual business plans and monthly asset reviews",
          "Forecast updates and operating initiatives",
          "Capital plans and risk registers",
          "Hold, renovate, reposition, refinance or sell alternatives",
          "Measurement after an intervention"
        ],
        "today": "An asset watchlist, owned actions with expected and actual outcomes, forecast versions with a second-person review, and a business-plan review page are in the app.",
        "missing": "A formal annual plan object and the hold-or-sell alternatives comparison."
      },
      {
        "key": "D",
        "title": "Capital allocation intelligence",
        "status": "Partly built",
        "lead": "Compare where the next dollar does the most good.",
        "items": [
          "Renovation, amenity, building-system, energy, deferred-maintenance and technology investments",
          "Scenario comparison, with approval left to authorized people"
        ],
        "today": "Project benefit tracking, a repair-or-replace tool and a refinance tool show the arithmetic for single decisions.",
        "missing": "A portfolio-wide comparison across competing uses of capital."
      },
      {
        "key": "E",
        "title": "Acquisition screening and diligence",
        "status": "Proposed",
        "lead": "Screen markets and assets before committing.",
        "items": [
          "University-market screening, supply and demand analysis",
          "Competitive property mapping, historical rent and preleasing",
          "Expense benchmarking and maintenance risk indicators",
          "Rent-roll validation where authorized",
          "Post-close integration baselines"
        ],
        "today": "",
        "missing": "Not built. It depends on market data that the demonstration does not hold."
      },
      {
        "key": "F",
        "title": "Asset lifecycle learning",
        "status": "Partly built",
        "lead": "Feed outcomes back into the next decision.",
        "items": [
          "Compare actual outcomes with expectations",
          "Update underwriting, market screening, acquisition criteria and renovation assumptions"
        ],
        "today": "The forecast accuracy report scores published forecasts against actuals, so the company can see how good its own forecasts have been.",
        "missing": "Carrying the learning back into underwriting assumptions."
      }
    ],
    "engine": {
      "mycroft": [
        "Detects deviations from the approved asset plan and changes in NOI drivers",
        "Flags forecast drift and capex exposure",
        "Finds recurring operating issues, and practices that appear to be improving results"
      ],
      "charts": [
        "Underwriting against actual trends and NOI waterfalls",
        "Rent, occupancy and expense sensitivity",
        "Asset rankings and peer comparisons",
        "Capex timelines, scenarios and risk maps"
      ],
      "winston": [
        "Explains variances and investigates the operating contributors",
        "Compares peers and prepares asset-review and investment briefs",
        "Explores approved scenarios"
      ]
    },
    "workflow": {
      "title": "An asset is underperforming its underwriting",
      "steps": [
        "The engine detects a sustained gap against the approved asset plan.",
        "Charts show the NOI bridge: rent, occupancy, concession and expense contributions.",
        "Winston investigates the properties, periods and operating measures behind the variance.",
        "The asset manager compares possible interventions.",
        "A recommendation is prepared for the right approval process.",
        "The decision and the performance that follows are tracked.",
        "The result joins the asset history and informs future underwriting."
      ],
      "takeaway": "Operating experience becomes investment knowledge instead of staying in people's heads."
    },
    "people": {
      "roles": [
        "Asset manager",
        "Finance",
        "Executive leadership",
        "Regional management"
      ],
      "sources": [
        "Operating data from the property-management system",
        "Accounting and financial planning",
        "Underwriting models and asset plans",
        "Project and procurement data",
        "Debt and financing data where approved",
        "Licensed market and transaction data; ownership and entity structures"
      ],
      "needs": [
        "Underwriting, budget and forecast held as separate versions",
        "Verified ownership and entity scope",
        "Certified financial calculations",
        "Sensitivity assumptions shown"
      ]
    },
    "measures": [
      "Time to prepare asset reviews",
      "Share of assets with an approved, current business plan",
      "Underwriting-to-actual variance visibility",
      "Forecast accuracy",
      "Time from a deviation to a review",
      "Capex schedule and budget performance",
      "Interventions with measured outcomes",
      "Acquisition diligence quality and cycle time"
    ],
    "delivery": [
      {
        "stage": "Stage 1",
        "title": "Underwriting-to-actual view",
        "status": "Built",
        "text": "Connect approved asset plans and current finance data."
      },
      {
        "stage": "Stage 2",
        "title": "Watchlists, actions and review packs",
        "status": "Partly built",
        "text": "Add watchlists, actions, forecasts, approvals and review packs."
      },
      {
        "stage": "Stage 3",
        "title": "Capital allocation and scenarios",
        "status": "Proposed",
        "text": "Add capital allocation and investment scenarios."
      },
      {
        "stage": "Stage 4",
        "title": "Acquisition and lifecycle learning",
        "status": "Proposed",
        "text": "Add acquisition screening, post-close integration and lifecycle learning."
      }
    ],
    "closing": "Turn accumulated operating experience into an investment advantage, from the first underwriting assumption to the final asset outcome."
  },
  {
    "slug": "development",
    "name": "Development & Capital Intelligence",
    "logo": "development",
    "wave": "Wave 3: business expansion",
    "short": "Manage projects from planning through delivery, hand-off and stabilization.",
    "tagline": "Manage projects from planning through stabilization.",
    "value": "Better cost and schedule control and a stronger move from development to operations.",
    "tryAs": [
      "demo.development",
      "demo.ceo",
      "demo.cfo"
    ],
    "vision": [
      "Development & Capital Intelligence extends the product into development, construction, capital projects and the hand-over from project delivery to property operations.",
      "It gives a portfolio view of projects, costs, schedules, commitments, risks, approvals and operational readiness, and connects project status to asset-level outcomes."
    ],
    "disciplines": [
      {
        "title": "Four numbers kept apart",
        "text": "Budget, commitment, actual and forecast are distinct, and never blended into one total."
      },
      {
        "title": "Delivery is not the finish line",
        "text": "The project is not done at completion. It is done when the property is ready, leased up and performing against its assumptions."
      }
    ],
    "problem": "Development and capital projects produce information across budgets, contracts, schedules, invoices, change orders, inspections, vendors and documents, often split across project tools, spreadsheets, accounting and document stores. The gap is the link between project status and what the operating team needs to be ready.",
    "questions": [
      "Which projects are on schedule and within budget?",
      "Which milestones are at risk, and what is the forecast at completion?",
      "Which change orders affect cost or schedule?",
      "Which dependencies are blocking delivery?",
      "Are approvals and evidence complete?",
      "Is the property team ready to take over, and is lease-up on plan?",
      "How did the delivered asset perform against its original assumptions?"
    ],
    "principles": [
      {
        "title": "A forecast is a floor, until proven otherwise",
        "text": "Forecast at completion is shown as a lower bound where the data cannot support more."
      },
      {
        "title": "Restricted by grant",
        "text": "A project is reached only through a grant of its own type, never through region or property access."
      },
      {
        "title": "Approval needs evidence and a second person",
        "text": "A stage gate is passed with a title and a document reference, approved by someone other than the requester."
      }
    ],
    "capabilities": [
      {
        "key": "A",
        "title": "Development pipeline",
        "status": "Partly built",
        "lead": "From opportunity to delivery on one list.",
        "items": [
          "Opportunities, university and partner relationships",
          "Feasibility, design, entitlements and stage gates",
          "Expected beds, capital requirements and delivery and stabilization assumptions"
        ],
        "today": "Capital projects are listed with their stage gates in order (feasibility, design approval, construction start, completion), each passed with evidence and a second approver.",
        "missing": "A pre-project opportunity pipeline and a pipeline map."
      },
      {
        "key": "B",
        "title": "Project cost and schedule control",
        "status": "Partly built",
        "lead": "Where the money and the calendar stand.",
        "items": [
          "Original and current approved budget",
          "Contracts and commitments, actual costs, invoices",
          "Change orders and contingency",
          "Forecast at completion",
          "Baseline and current schedule, and the critical path"
        ],
        "today": "The Development screen shows budget, cost to date, forecast at completion (a floor) and milestone slippage, and the underwriting comparison shows the delivered case against the plan.",
        "missing": "Commitments, invoices, change orders and a critical-path view."
      },
      {
        "key": "C",
        "title": "Risk and change management",
        "status": "Partly built",
        "lead": "Decisions recorded with their impact.",
        "items": [
          "Risk and issue registers",
          "Change requests and approval matrices",
          "Scope, schedule and cost impacts, and contingency approvals",
          "Contractor performance and decision history"
        ],
        "today": "Stage-gate evidence and approvals leave a decision history, and the capital review shows requests, change orders, contingency and loan covenants.",
        "missing": "A project risk register and change-request workflow."
      },
      {
        "key": "D",
        "title": "Commissioning and property hand-off",
        "status": "Proposed",
        "lead": "The bridge from builders to operators.",
        "items": [
          "Inspections and certificates, punch lists",
          "Equipment registers, warranties, manuals and training",
          "Vendor service arrangements and staffing readiness",
          "Unit and bed set-up, system onboarding and leasing-launch readiness"
        ],
        "today": "",
        "missing": "Not built."
      },
      {
        "key": "E",
        "title": "Lease-up and stabilization",
        "status": "Partly built",
        "lead": "Connect the new building to its first year.",
        "items": [
          "Available inventory, leasing pace and rent assumptions",
          "Marketing, operating expense ramp and staffing",
          "Occupancy and stabilized NOI"
        ],
        "today": "Leasing pace, occupancy and the underwriting comparison already apply to any property, including a recently delivered one.",
        "missing": "A lease-up plan view that links delivery dates to launch readiness."
      }
    ],
    "engine": {
      "mycroft": [
        "Detects milestone slippage and cost-to-complete movement",
        "Finds unexplained budget changes and missing approvals",
        "Flags unresolved dependencies, incomplete hand-off and lease-up deviation"
      ],
      "charts": [
        "Timeline and critical-path views",
        "Budget waterfall and change-order trends",
        "Risk and dependency matrix, contractor performance",
        "Delivery-to-lease-up and stabilization forecast"
      ],
      "winston": [
        "Explains schedule and forecast changes",
        "Summarizes affected dependencies",
        "Prepares escalation and decision briefs and hand-off checklists",
        "Compares outcomes with the approved assumptions"
      ]
    },
    "workflow": {
      "title": "A delay threatens lease-up",
      "steps": [
        "Project data shows a key delivery milestone has slipped.",
        "The engine finds the deviation and the commissioning, inventory and leasing milestones that follow it.",
        "Charts show the critical-path impact and the forecast delivery date.",
        "Winston gathers the supporting evidence and prepares an escalation brief.",
        "Project leadership reviews recovery options and routes any change request for approval.",
        "The property and leasing teams get updated readiness context.",
        "Delivery and stabilization are monitored to the end."
      ],
      "takeaway": "A slipping milestone becomes a leasing and staffing decision made early, with everyone looking at the same facts."
    },
    "people": {
      "roles": [
        "Development leader",
        "Asset management",
        "Finance",
        "Operations"
      ],
      "sources": [
        "Project scheduling and management",
        "Construction budget and cost; accounting and payables",
        "Procurement and vendors",
        "Contracts, change orders and documents",
        "Property, inventory and operating data",
        "Hand-off and action records"
      ],
      "needs": [
        "Project-level grants",
        "A baseline version history for milestones",
        "Validated cost statuses (actual, committed, pending)"
      ]
    },
    "measures": [
      "Milestone forecast accuracy",
      "Budget variance and cost-to-complete accuracy",
      "Change-order approval time",
      "Unresolved dependencies",
      "Hand-off completeness",
      "Time to operational readiness",
      "Lease-up trajectory"
    ],
    "delivery": [
      {
        "stage": "Stage 1",
        "title": "Register, milestones and snapshots",
        "status": "Partly built",
        "text": "Project register, milestone view, budget and forecast snapshots (built); the risk register is not."
      },
      {
        "stage": "Stage 2",
        "title": "Commitments and change control",
        "status": "Proposed",
        "text": "Commitments, invoices, change requests, approvals and cost to complete."
      },
      {
        "stage": "Stage 3",
        "title": "Commissioning and lease-up",
        "status": "Proposed",
        "text": "Commissioning, property readiness, system onboarding and lease-up monitoring."
      },
      {
        "stage": "Stage 4",
        "title": "Outcomes against underwriting",
        "status": "Partly built",
        "text": "Compare delivered outcomes with underwriting; the comparison exists, the feedback into future assumptions does not."
      }
    ],
    "closing": "Connect development decisions to operating outcomes, with visibility, accountability and financial intelligence across the life of every project."
  },
  {
    "slug": "partnerships",
    "name": "Partnerships & P3 Intelligence",
    "logo": "partnerships",
    "wave": "Wave 3: business expansion",
    "short": "A connected, transparent and measurable way to manage university relationships, obligations and reporting.",
    "tagline": "A connected, transparent and intelligent university-partner experience.",
    "value": "More transparent relationships and a differentiated partnership proposition.",
    "tryAs": [
      "demo.partner",
      "demo.legal",
      "demo.investor"
    ],
    "vision": [
      "This capability manages university relationships, partnership obligations, project commitments, performance measures and approved reporting.",
      "It is potentially distinctive because university partnerships create requirements that general property-management and resident systems are not designed to address."
    ],
    "disciplines": [
      {
        "title": "Structured records, controlled links",
        "text": "Agreement metadata is structured; the agreements themselves are controlled links. A legal document is never casually reinterpreted as the authoritative record."
      },
      {
        "title": "Disclosure is its own permission",
        "text": "What a university may see is a separate decision from what staff may see, with approval before anything leaves."
      }
    ],
    "problem": "A partnership can involve several entities and ownership interests, long-term development and operating commitments, performance obligations, project milestones, service expectations, reporting, governance, renewal and hand-back conditions. The information sits across agreements, finance, project tools, operating reports and correspondence.",
    "questions": [
      "What has the company committed to under each agreement?",
      "Which obligations are due, and who owns them?",
      "Is the project meeting its delivery commitments?",
      "Are service and performance measures within what was agreed?",
      "Which data may be disclosed to the university?",
      "What must be presented at the next review?",
      "Which risks could affect the relationship, and what are the financial and operational outcomes?"
    ],
    "principles": [
      {
        "title": "Complete means with evidence",
        "text": "An obligation counts as complete only when its evidence is attached. Silence is never agreement."
      },
      {
        "title": "Counsel interprets the law",
        "text": "Winston searches and cites approved agreements. Legal interpretation stays with counsel."
      },
      {
        "title": "Never add across currencies",
        "text": "Delivered over committed is shown per currency, never summed across them."
      }
    ],
    "capabilities": [
      {
        "key": "A",
        "title": "Partnership and agreement registry",
        "status": "Built",
        "lead": "Every agreement, who owns it and when it matters.",
        "items": [
          "University and counterparties, agreement type and dates",
          "Properties and projects, ownership and operating structure",
          "Obligations, reporting, notice windows and responsible owners",
          "Controlled links to the agreements"
        ],
        "today": "The Partnerships screen lists agreements reached only through a grant for that agreement, with their obligations and owners.",
        "missing": ""
      },
      {
        "key": "B",
        "title": "Obligation and milestone management",
        "status": "Built",
        "lead": "Deliverables, dates and evidence in one calendar.",
        "items": [
          "Recurring and one-time deliverables and reporting dates",
          "Construction milestones and operating obligations",
          "Notice periods, evidence, owner and status"
        ],
        "today": "Obligations are tracked with owners and due dates and are complete only with evidence; partner issues and commitments are recorded against each agreement.",
        "missing": ""
      },
      {
        "key": "C",
        "title": "University performance scorecards",
        "status": "Partly built",
        "lead": "Agreement-specific measures, each on the definition agreed for that partnership.",
        "items": [
          "Occupancy and utilization, leasing, resident service and maintenance",
          "Project delivery, financial performance and capital investment",
          "Any other contractual measure"
        ],
        "today": "Partnership outcomes link the agreement to the property and project results it relies on.",
        "missing": "Scorecards for each agreement's own agreed measures; the link between partnership performance and project and asset results is still partial."
      },
      {
        "key": "D",
        "title": "Partnership economics",
        "status": "Partly built",
        "lead": "What each party put in and takes out, where permitted.",
        "items": [
          "Ownership interests, contributions and funding",
          "Operating and management fees, revenue and expense allocation",
          "Project economics and hand-back obligations"
        ],
        "today": "Ownership reporting shows capital contributed and distributions by vehicle, never added across currencies.",
        "missing": "Fee structures, allocations and hand-back obligations."
      },
      {
        "key": "E",
        "title": "Partner-facing experience",
        "status": "Partly built",
        "lead": "A separately permissioned view for the university.",
        "items": [
          "A university-specific dashboard and approved reports",
          "Milestones and obligation status, issue and action tracking",
          "Meeting materials and controlled document access"
        ],
        "today": "A partner access domain and a demonstration partner account exist, and a partner pack is approved by someone other than the person who generated it before it is delivered.",
        "missing": "A partner portal. Today the partner account uses the same app with restricted scope, which is not what this concept describes."
      },
      {
        "key": "F",
        "title": "Relationship and meeting intelligence",
        "status": "Partly built",
        "lead": "Review material prepared from the record.",
        "items": [
          "Scorecards, obligations and open issues",
          "Project changes, prior decisions and completed actions",
          "Evidence for each point"
        ],
        "today": "Meeting packs, a meeting mode with decisions and minutes, and partner packs that snapshot obligation counts with the agreement version are in the app.",
        "missing": "Drafted commentary for review and search across agreement text."
      }
    ],
    "engine": {
      "mycroft": [
        "Detects upcoming and overdue obligations and KPI deviations",
        "Flags milestone slippage, missing report evidence and notice windows",
        "Tracks unresolved partner issues"
      ],
      "charts": [
        "University scorecards and milestone charts",
        "Obligation calendars and financial waterfalls",
        "Service trends and evidence-completeness matrices",
        "Maps of how partners, properties and projects relate"
      ],
      "winston": [
        "Prepares meeting briefs and summarizes obligations and issues",
        "Explains scorecard changes and identifies missing evidence",
        "Drafts report commentary for review",
        "Searches approved agreements with citations"
      ]
    },
    "workflow": {
      "title": "A university partnership review",
      "steps": [
        "The engine notices an upcoming reporting deadline.",
        "It checks the required metrics, source freshness, obligations and open issues.",
        "Charts show the scorecard and what moved since the last review.",
        "Winston prepares an evidence-linked brief and flags incomplete or unauthorized disclosure data.",
        "Finance, operations and development supply their input.",
        "Authorized reviewers approve the report.",
        "The version, audience, date and evidence are recorded.",
        "Follow-up commitments become assigned actions and monitored obligations."
      ],
      "takeaway": "Reporting to a partner becomes a repeatable, evidenced and approved process rather than a scramble before each meeting."
    },
    "people": {
      "roles": [
        "University partnerships",
        "Investor and ownership reporting",
        "Development",
        "Operations",
        "Legal and risk"
      ],
      "sources": [
        "Agreement metadata and controlled documents",
        "Projects and finance; ownership and entity structures",
        "Operating data, maintenance and service records",
        "Identity and partner disclosure permissions"
      ],
      "needs": [
        "An agreed definition for every partner measure",
        "A disclosure and approval workflow",
        "Legal review of what may be shared"
      ]
    },
    "measures": [
      "Obligations with an owner and due date",
      "On-time completion",
      "Report preparation time and evidence completeness",
      "Open issue aging",
      "Milestone performance",
      "Time to identify an at-risk obligation"
    ],
    "delivery": [
      {
        "stage": "Stage 1",
        "title": "Internal register and calendar",
        "status": "Built",
        "text": "Internal partnership register, obligation calendar and ownership."
      },
      {
        "stage": "Stage 2",
        "title": "Performance scorecards",
        "status": "Partly built",
        "text": "Agreement-specific performance scorecards."
      },
      {
        "stage": "Stage 3",
        "title": "Controlled partner reporting",
        "status": "Partly built",
        "text": "A disclosure and approval workflow for partner reports. Packs and approvals exist."
      },
      {
        "stage": "Stage 4",
        "title": "University-facing experience",
        "status": "Proposed",
        "text": "A separately permissioned portal for selected partnerships."
      }
    ],
    "closing": "Extend the technology advantage beyond internal teams, giving universities a more transparent, measurable and intelligent partnership."
  },
  {
    "slug": "strategy",
    "name": "Portfolio Strategy Studio",
    "logo": "strategy",
    "wave": "Wave 4: strategic decision environment",
    "short": "Model the future, compare strategic alternatives and keep the reasoning behind every decision.",
    "tagline": "Model the future. Make better strategic decisions.",
    "value": "Better portfolio strategy, stress testing and executive decision quality.",
    "tryAs": [
      "demo.ceo",
      "demo.asset.east",
      "demo.cfo"
    ],
    "vision": [
      "The Studio is the long-term synthesis of the Insights Engine and the other five concepts. It gives executives and investment leaders an interactive place to explore future outcomes using approved operating data, market context, financial assumptions and scenario models.",
      "It is not a black-box AI that makes investments. It is a governed scenario and decision-support environment."
    ],
    "disciplines": [
      {
        "title": "Every scenario shows its basis",
        "text": "Assumptions, source basis, model version and limitations are on the face of every scenario."
      },
      {
        "title": "Decisions are remembered",
        "text": "The question, assumptions, alternatives, rationale and review date are kept, so a decision can be checked against what happened."
      }
    ],
    "problem": "Strategic decisions usually need separate spreadsheets, market reports, financial models and management assumptions. The Studio gives one consistent way to build, compare, review and preserve scenarios.",
    "questions": [
      "What if occupancy improves or declines, or rent growth stalls and concessions rise?",
      "What if a competitor delivers beds earlier than expected, or maintenance costs rise?",
      "What would renovating a property do?",
      "Which assets make the best use of additional capital?",
      "Which markets should be prioritized for acquisition or development?",
      "How would different enrolment and supply assumptions affect the portfolio?",
      "Which assumption matters most to the decision?"
    ],
    "principles": [
      {
        "title": "Hypothetical means labelled",
        "text": "A scenario is always marked as a what-if. It is never mistaken for a forecast or a plan."
      },
      {
        "title": "Authorized executives approve",
        "text": "The Studio compares assumptions and modeled outcomes. It never approves an investment."
      },
      {
        "title": "Reliable inputs first",
        "text": "It becomes compelling only once certified baselines and approved assumptions exist, which is why it comes last."
      }
    ],
    "capabilities": [
      {
        "key": "A",
        "title": "Portfolio scenario builder",
        "status": "Partly built",
        "lead": "Vary the drivers that move the portfolio and see what changes.",
        "items": [
          "Rent growth, occupancy, preleasing and renewal conversion",
          "Concessions, delinquency, operating-expense inflation and maintenance cost",
          "Project timing, development delivery, market supply, enrolment and financing"
        ],
        "today": "The Analysis screen holds hypothetical what-ifs on the leasing-pace baseline, saved as inputs only and recomputed under the owner's current access. The Budget and close review lets you vary rent growth, the occupancy target and expense, payroll and utility growth, and shows what each driver adds to net operating income. A what-if tool and a compare tool work on the figures of the page you are on.",
        "missing": "Financing, project-timing and market-supply drivers, and scenarios across the whole portfolio."
      },
      {
        "key": "B",
        "title": "Market and portfolio stress testing",
        "status": "Proposed",
        "lead": "Which properties and decisions are exposed when things go wrong together.",
        "items": [
          "Enrolment declines, new supply and rent or concession pressure",
          "Maintenance cost increases, project delays and stabilization misses",
          "Correlated asset stress and the exposure it creates"
        ],
        "today": "",
        "missing": "Not built."
      },
      {
        "key": "C",
        "title": "Capital allocation comparison",
        "status": "Partly built",
        "lead": "Compare uses of capital on a common footing.",
        "items": [
          "Renovation, maintenance, amenity, building-system, technology and repositioning",
          "Acquisition and development alternatives"
        ],
        "today": "The repair-or-replace and refinance tools compare two alternatives for one decision, with the arithmetic shown.",
        "missing": "A portfolio-level comparison across alternatives."
      },
      {
        "key": "D",
        "title": "Growth and market-entry scenarios",
        "status": "Proposed",
        "lead": "Compare where to grow.",
        "items": [
          "University markets, supply pipelines and competitive positions",
          "Product types, acquisition opportunities and concentration",
          "Portfolio effects of each choice"
        ],
        "today": "",
        "missing": "Not built. Market-entry scenarios need market data the demonstration does not hold."
      },
      {
        "key": "E",
        "title": "Strategic decision register",
        "status": "Partly built",
        "lead": "The decision, and why.",
        "items": [
          "The question and its owner",
          "Source data and assumptions",
          "Alternatives, approvals and rationale",
          "Expected outcome and review date"
        ],
        "today": "A decisions register and meeting minutes record what was decided and by whom, tied to the page or record concerned.",
        "missing": "Preserving the full set of assumptions and alternatives, and a review date that prompts a check."
      },
      {
        "key": "F",
        "title": "Scenario-to-actual learning",
        "status": "Partly built",
        "lead": "Did the decision produce the intended result?",
        "items": [
          "Compare modeled outcomes with actual performance",
          "Find the assumptions that were wrong",
          "Feed the learning into future planning"
        ],
        "today": "The forecast accuracy report scores published forecast versions against actuals.",
        "missing": "The same scoring for saved scenarios and decisions."
      }
    ],
    "engine": {
      "mycroft": [
        "Identifies changes that invalidate a scenario's assumptions",
        "Monitors forecast drift and stress indicators",
        "Flags actual conditions approaching a downside case and tracks decision outcomes"
      ],
      "charts": [
        "Scenario comparison and sensitivity charts, tornado diagrams",
        "Portfolio heat maps and forecast ranges",
        "Capital allocation and market-entry comparisons",
        "Actual-against-scenario trends"
      ],
      "winston": [
        "Helps frame the scenario question and retrieves approved baselines",
        "Explains assumptions and guides variable selection",
        "Compares alternatives and writes decision briefs",
        "Explains actual-against-scenario changes"
      ]
    },
    "workflow": {
      "title": "Evaluate a market expansion",
      "steps": [
        "Investment picks a university market.",
        "Market intelligence supplies enrolment, supply, competitor, rent and demand evidence.",
        "Asset intelligence supplies comparable underwriting and operating outcomes.",
        "The Studio builds base, upside and downside scenarios.",
        "Winston explains which assumptions matter most and what supports them.",
        "Leadership reviews the alternatives and records a decision.",
        "The engine watches market and portfolio conditions that could affect it.",
        "Actual results are compared with the original scenario."
      ],
      "takeaway": "A strategic choice that can be explained, defended and later checked against reality."
    },
    "people": {
      "roles": [
        "Executive leadership",
        "Asset management",
        "Finance",
        "Development",
        "Partnerships"
      ],
      "sources": [
        "Certified financial and operational metrics",
        "Market intelligence and underwriting",
        "Asset plans and development and capital data",
        "Debt and ownership data where authorized",
        "Scenario models and decision audit"
      ],
      "needs": [
        "Scenario-ready data and certified baselines",
        "Model governance: owner, version, tests and limitations",
        "A decision audit trail"
      ]
    },
    "measures": [
      "Scenario preparation time",
      "Decisions with preserved assumptions",
      "Forecast accuracy",
      "Time from a market signal to a scenario review",
      "Share of decisions revisited against outcomes",
      "Executive adoption and usefulness"
    ],
    "delivery": [
      {
        "stage": "Stage 1",
        "title": "Scenario-ready data",
        "status": "Built",
        "text": "Certified baselines. The metrics and forecasts the scenarios need are in place."
      },
      {
        "stage": "Stage 2",
        "title": "Operating and asset scenarios",
        "status": "Partly built",
        "text": "Occupancy, rent, expense and capex scenarios. Leasing-pace scenarios exist."
      },
      {
        "stage": "Stage 3",
        "title": "Market and investment scenarios",
        "status": "Proposed",
        "text": "Scenarios for markets and investments."
      },
      {
        "stage": "Stage 4",
        "title": "The executive Strategy Studio",
        "status": "Proposed",
        "text": "A portfolio-wide environment with decision and outcome learning."
      }
    ],
    "closing": "The ability to model the future, compare alternatives and decide with more confidence where to invest, operate and grow."
  }
]

export const NEXT_HUB = {
  "intro": "Campus Insights starts by making the business more intelligent. The six ideas here are where it could go next: from one analytics product to a connected operating and investment environment for a vertically integrated student-housing company. Each one is a proposal. Every capability on these pages is labelled Built, Partly built or Proposed, so you can see what you could open in the demonstration today and what is still an idea.",
  "principles": [
    {
      "title": "Not six modules, one cycle",
      "text": "The strongest story is a connected loop across the student-housing lifecycle, with the Insights Engine running through all of it."
    },
    {
      "title": "Read first, write later",
      "text": "The architecture stays read-first. Write-back and autonomous execution would be separately authorized, tested, scoped and audited."
    },
    {
      "title": "The system of record stays the system of record",
      "text": "These capabilities add cross-system intelligence, company-specific rules and decision history. They do not duplicate what the transaction system owns."
    }
  ],
  "foundation": [
    {
      "title": "Mycroft: Intelligence & Detection",
      "text": "Monitors data and conditions, creates evidence-backed findings and tracks them to recovery.",
      "status": "Partly built",
      "today": "A change-capture simulation feeds a small set of monitors. They raise findings that keep their evidence, say who was told and track recovery, and a data administrator can review and configure it. The monitors are starting values, and real change capture has not yet run against a live database."
    },
    {
      "title": "Insight Charts: Analytics & Decisions",
      "text": "Turns metrics and findings into investigations, comparisons and action surfaces.",
      "status": "Built",
      "today": "Fifty-five chart views, linked highlighting, drill-down and a present mode."
    },
    {
      "title": "Winston: Guidance & Assistance",
      "text": "Helps people interpret findings, ask questions, compare options and prepare actions.",
      "status": "Built",
      "today": "Fourteen read-only tools, page guidance, a briefing and proposals you confirm."
    }
  ],
  "shared": [
    [
      "Identity, roles and scope",
      "People and partners see only what they are authorized to see.",
      "Built",
      "Sixteen role workspaces, scope applied in SQL, access reviews and delegation."
    ],
    [
      "Canonical student-housing model",
      "Properties, beds, leases, terms, universities, entities, projects, vendors, agreements and assets connected consistently.",
      "Built",
      "One synthetic enterprise: 16 properties, 11,000 beds, 9 campuses, 4 regions."
    ],
    [
      "Metric and semantic layer",
      "Common definitions of pace, occupancy, effective rent, renewals, NOI, expense and project variance.",
      "Built",
      "A documented dictionary and a SQL semantic layer, with a hand-calculated fixture for every metric."
    ],
    [
      "Source integration framework",
      "Approved finance, marketing, procurement, project, market and document sources.",
      "Proposed",
      "Not part of the demonstration. It is standalone and connects to no company system."
    ],
    [
      "Finding framework",
      "Detection, severity, correlation, evidence, assignment, escalation and recovery.",
      "Partly built",
      "Exceptions, owned actions and follow-through exist; the always-on finding lifecycle is designed, not built."
    ],
    [
      "Chart framework",
      "Time series, comparison, funnel, cohort, waterfall, heat map, distribution, map and scenario charts.",
      "Built",
      "Our own SVG charts that offer only the views that read honestly for the data."
    ],
    [
      "Winston context and tools",
      "Persona-aware, evidence-grounded assistance across domains.",
      "Built",
      "Page context, a chart handoff and fixed scoped tools."
    ],
    [
      "Action and approval workflow",
      "Tasks, approvals, due dates, escalation and audit.",
      "Built",
      "Owned actions, an approvals inbox, separation of duties and an audit trail."
    ],
    [
      "Data trust and lineage",
      "Freshness, completeness, provenance, metric version and source status.",
      "Built",
      "Every figure carries an as-of time and a status; unavailable never shows as zero."
    ],
    [
      "AI governance",
      "Model, tool, prompt, data-use, cost, evaluation, autonomy and human-approval controls.",
      "Partly built",
      "Fixed tools, prohibitions, budgets, an evaluation set and kill switches; no agent registry yet."
    ]
  ],
  "lifecycle": [
    {
      "step": "Market discovery",
      "concept": "market"
    },
    {
      "step": "Market & Revenue Intelligence",
      "concept": "market"
    },
    {
      "step": "Acquisition and underwriting",
      "concept": "asset"
    },
    {
      "step": "Asset & Investment Intelligence",
      "concept": "asset"
    },
    {
      "step": "Development and capital delivery",
      "concept": "development"
    },
    {
      "step": "Development & Capital Intelligence",
      "concept": "development"
    },
    {
      "step": "Lease-up and operations",
      "concept": "agentic"
    },
    {
      "step": "Agentic Operations",
      "concept": "agentic"
    },
    {
      "step": "Reinvestment and asset management",
      "concept": "asset"
    },
    {
      "step": "University and P3 partnership management",
      "concept": "partnerships"
    },
    {
      "step": "Portfolio Strategy Studio",
      "concept": "strategy"
    }
  ],
  "questions": [
    [
      "Which university markets are attractive?",
      "market",
      "Asset; Strategy Studio"
    ],
    [
      "How should a property respond to changing demand?",
      "market",
      "Agentic Operations"
    ],
    [
      "How do we improve day-to-day execution?",
      "agentic",
      "Market & Revenue; Asset"
    ],
    [
      "Is an asset performing to its investment thesis?",
      "asset",
      "Market; Agentic Operations"
    ],
    [
      "Are projects on plan and ready to operate?",
      "development",
      "Asset; Agentic Operations"
    ],
    [
      "Are university commitments being met?",
      "partnerships",
      "Development; Agentic Operations; ownership reporting"
    ],
    [
      "Where should we invest or expand?",
      "strategy",
      "Market, Asset, Development and Partnerships"
    ],
    [
      "Did a decision produce the intended result?",
      "strategy",
      "The operating capabilities"
    ]
  ],
  "waves": [
    {
      "wave": "Foundation",
      "focus": "A trusted platform: shared metrics, findings, chart investigation, Winston evidence and UX foundations.",
      "concepts": "The existing product",
      "why": "Everything else depends on data people trust.",
      "status": "Built"
    },
    {
      "wave": "Wave 1",
      "focus": "Market and leasing context; first cross-system investigations.",
      "concepts": "Market & Revenue; Agentic Operations",
      "why": "Builds directly on leasing and property data and shows value soonest.",
      "status": "Partly built"
    },
    {
      "wave": "Wave 2",
      "focus": "Underwriting against actual, NOI drivers, asset plans, capital tracking.",
      "concepts": "Asset & Investment",
      "why": "Connects operating work to financial and investment outcomes.",
      "status": "Partly built"
    },
    {
      "wave": "Wave 3",
      "focus": "Project controls, hand-off, partnership obligations and reporting.",
      "concepts": "Development & Capital; Partnerships & P3",
      "why": "Extends into specialist domains with new data sources.",
      "status": "Partly built"
    },
    {
      "wave": "Wave 4",
      "focus": "Scenario modeling, capital allocation, growth and market entry.",
      "concepts": "Portfolio Strategy Studio",
      "why": "Compelling once reliable data, forecasts and approved assumptions exist.",
      "status": "Partly built"
    }
  ],
  "conditions": [
    "The business owner has validated the problem",
    "Access to the sources is confirmed",
    "The process is understood",
    "A success measure exists",
    "Security, legal and support requirements are approved"
  ],
  "humanAuthority": [
    "Lease terms and concessions",
    "Resident screening or eligibility",
    "Charges, payments and financial adjustments",
    "Vendor selection and commitments",
    "Contractual decisions",
    "Budgets and capital approvals",
    "Investment and disposition decisions",
    "University commitments and external disclosures"
  ],
  "governance": [
    {
      "title": "Data rights come first",
      "text": "Every source needs an approved basis for use: data-sharing terms, retention and derived-data rights, restrictions on AI processing, provider terms, third-party licences and disclosure rights."
    },
    {
      "title": "Metrics and models have owners",
      "text": "A business-critical metric or model has an owner, a definition and version, tests, lineage, refresh rules, validation, change approval and stated limitations."
    },
    {
      "title": "Reduce work, never add a reporting chore",
      "text": "Involve property and regional teams early, and never ask people to re-enter what a system of record already holds."
    }
  ]
} as const
