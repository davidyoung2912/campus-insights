# Campus Ecosystem: Constituent Audience Expansion Proposal
## A Multi-Audience Product Strategy for Campus Insights, Campus Living and the Extended Campus Platform

**Prepared for:** Campus Apartments  
**Planning basis:** December 2026  
**Scope:** U.S. operations, users, integrations and deployment  
**Status:** Strategic proposal for discovery and validation; not an approved Campus Apartments architecture or implementation commitment  
**Related products:** Campus Insights, Campus Living, Mycroft, InsightCharts, Winston and Hudson

---

# 1. Executive Summary

## 1.1 The opportunity: move from two applications to a connected constituent platform

Campus Insights and Campus Living already represent two important sides of a broader operating model:

- **Campus Insights** serves Campus Apartments employees and leadership. It provides cross-system analytics, intelligence, decision support and action coordination.
- **Campus Living** serves student residents. It provides a mobile-first experience for daily living, service requests, communications, move-in, amenities and community.

The next strategic opportunity is to extend the ecosystem to the other people who participate in, support, influence or depend on the student-housing experience. These audiences are currently likely to interact through disconnected channels—calls, email, vendor portals, university systems, leasing pages and manual processes.

Five additional constituent audiences stand out:

1. **Parents and guarantors** — financial co-pilots and supporters of the student, with carefully limited visibility.
2. **Vendors, contractors and turn crews** — the field execution layer for maintenance, make-readies and seasonal turns.
3. **University and campus partners** — institutional stakeholders involved in P3 governance, housing coordination and approved campus services.
4. **Prospects and touring families** — the pre-lease funnel, from discovery and availability through tour and application handoff.
5. **Campus ambassadors and community assistants (CAs/RAs)** — student workers who are also residents and need a controlled staff workspace.

These audiences should not all be given access to Campus Insights or Campus Living in the same way. They have different identities, relationships, responsibilities, data entitlements and risk profiles.

The strategic recommendation is to create a **Campus Constituent Platform**: a shared technical foundation and design system that supports several distinct, audience-specific UX entry points.

## 1.2 Recommended product and entry-point model

The recommended model is a shared monorepo or closely integrated set of frontends, shared APIs and domain services, but with independently configured and secured application experiences.

| Product / entry point | Primary audience | Recommended role | Relationship to existing products |
|---|---|---|---|
| **Campus Insights** | Corporate, regional and property employees; leadership | Internal operating intelligence, analytics and workflows | Existing employee platform; remains the internal system for Mycroft, InsightCharts and Winston experiences |
| **Campus Living** | Student residents | Daily living, services, communications and community | Existing resident PWA |
| **Campus Living — Family View** | Parents, guarantors and approved supporters | Financial, compliance and move-in visibility within explicit permissions | A role-specific extension of Campus Living, not a separate app by default |
| **Campus Living — Staff Mode** | CAs, RAs, student ambassadors and other authorized student workers | Shift tasks, event operations, inspections and staff communications | A role-specific workspace within Campus Living, with separate staff authorization and strong context separation |
| **Campus Leasing** | Prospects, applicants and touring families | Availability, pricing, tours, lead capture and application handoff | Public/pre-lease experience, using shared Campus Living design and services where appropriate |
| **Campus Crew** | Vendors, contractors and turn crews | Work dispatch, field execution, access windows, evidence and invoice submission | Separate external field-work application; integrates with Campus Insights and authoritative work-order/AP systems |
| **Campus Connect** | University housing, Residence Life and other approved institutional partners | P3 governance, reporting, milestone and coordination workspace | Separate external partner portal, powered by curated Campus Insights data products—not broad Campus Insights access |

This creates seven recognizable UX modes, but only five distinct application surfaces if the two Campus Living extensions are treated as role-specific workspaces:

1. Campus Insights
2. Campus Living (Resident, Family and Student Staff modes)
3. Campus Leasing
4. Campus Crew
5. Campus Connect

The public names and URLs are illustrative and should be validated before branding or domain registration.

## 1.3 The most important architecture decision

**Share the codebase and platform services; separate the audience boundaries.**

It is reasonable to use one monorepo, shared React/TypeScript component libraries, common API/domain services and a common identity federation strategy. It is not advisable to build one monolithic interface that simply hides menu items based on a role flag.

Each application surface should have:
- its own route and audience entry point;
- an explicit identity/client configuration;
- audience-specific authentication and session policy;
- server-enforced authorization;
- a purpose-built UX and navigation model;
- a defined data contract and set of permitted actions;
- a clear source-of-truth boundary;
- its own release and feature-flag controls; and
- audit and monitoring appropriate to its risk.

A user may hold multiple relationships—for example, a resident who is also a CA, a parent who is also a guarantor, or a contractor who works for multiple properties. The platform should represent those relationships explicitly and allow a user to switch workspaces without conflating their permissions.

## 1.4 A key refinement to the proposed audience mapping

The initial idea to place prospects, residents, guarantors and student staff inside Campus Living is directionally sound because they all relate to the resident lifecycle. However, the experiences are sufficiently different that the platform should not force them into one undifferentiated authenticated application.

- **Residents, Family and Student Staff** can share the Campus Living product and much of its codebase, but need separate role contexts and permissions.
- **Prospects** should enter through Campus Leasing. It may share components, content services and even a monorepo with Campus Living, but it should have a public-first funnel and different identity assumptions.
- **Vendors** should use Campus Crew, not Campus Insights. They need a focused field execution portal and must not receive broad access to internal analytics, resident records or property workspaces.
- **Universities** should use Campus Connect, not a general Campus Insights login. They need a curated, agreement-governed data and reporting environment with a dedicated partner identity and access model.

This is the cleanest balance between code reuse, UX coherence, security and long-term product flexibility.

## 1.5 What to build first

Do not attempt to launch all five extensions simultaneously. The strongest sequence is:

1. **Identity, relationship and entitlement foundation** — users, roles, scopes, invitations, delegated access, consent and audit.
2. **Campus Family** — a contained expansion of Campus Living, initially focused on guarantor-specific financial and move-in tasks.
3. **Campus Crew** — a high-value operational workflow around maintenance dispatch and turn execution, beginning with a narrowly defined vendor cohort.
4. **Campus Staff Mode** — shift-based CA/RA workflows that reuse Campus Living, once staff authorization and incident protocols are clear.
5. **Campus Leasing** — prospect experience and tour/application handoff, integrated with approved availability and leasing sources.
6. **Campus Connect** — university/P3 partner reporting, after data-sharing agreements and aggregation controls are defined.

The exact order of Campus Crew and Campus Staff may change based on operational sponsorship and integration readiness. Campus Connect should not be rushed because the data-sharing and governance implications are materially greater.

## 1.6 Strategic proposition

> **Campus is more than a resident app and an employee analytics platform. It can become the digital operating ecosystem connecting everyone involved in the student-housing relationship—from the first tour to the final move-out, and from the parent paying the bill to the field crew preparing the next home.**

---

# 2. Strategic Design Principles

## 2.1 Audience-specific experiences over generic role toggles

Different audiences have different jobs to do. A parent should not see a resident's social feed, a contractor should not see a property manager's dashboard, and a university partner should not have access to internal operating commentary.

Build for the tasks and context of each audience. Role selection should change the experience, but never act as the security mechanism itself.

## 2.2 One person can have multiple relationships

The platform should distinguish a human identity from the relationships that person holds.

Examples:
- A student is a resident and may also be a paid community assistant.
- A parent may be an emergency contact, a financial guarantor, or both—but those roles are not interchangeable.
- A contractor employee may work for one vendor company and be assigned to multiple property work orders.
- A university employee may represent a housing office and have specific access to one P3 property, but not other university relationships.
- A prospective student may later become an applicant, leaseholder and resident.

Do not encode these as one permanent `UserType` field. Use a principal identity plus one or more time-bound relationship/role assignments, each with scope, permitted actions, provenance and expiry/revocation behavior.

## 2.3 Permission is a relationship, not a label

A safe authorization decision should consider at least:

- **Who:** authenticated person or service principal.
- **Relationship:** resident, guarantor, authorized payer, vendor worker, CA/RA, university partner, prospect, employee, etc.
- **What resource:** resident, lease, payment account, unit, work order, property, project or agreement.
- **Scope:** which properties, units, work orders, organizations or agreement portfolios.
- **Action:** view, submit, edit, approve, sign, dispatch, export, pay or administer.
- **Conditions:** assignment, date/time window, consent, legal capacity, policy or approval status.
- **Expiry:** whether the relationship or access window remains active.

A parent login is not automatically entitled to a student's resident information. A person who pays rent is not automatically entitled to see all leaseholder communications. A vendor's company relationship is not enough to grant every employee access to every work order.

## 2.4 Preserve the existing systems of record

The constituent platform should orchestrate the experience and exchange data with authoritative systems; it should not duplicate mature transaction engines.

Default boundaries:
- Entrata or the approved PMS remains authoritative for lease, resident, ledger and formal property records where currently used.
- Approved payment processors remain authoritative for payment credentials and transaction processing.
- The designated work-order/PMS platform remains authoritative for formal work orders and maintenance status unless a future decision deliberately changes this.
- The AP/accounting system remains authoritative for vendor invoice approval, payment and financial posting.
- University systems remain authoritative for university-owned student records, conduct processes and campus alert origination.
- Access-control vendors remain authoritative for physical credentials and door-control events.
- Campus platforms own the audience-specific experience, context, integration workflow, notifications, and curated intelligence.

## 2.5 Shared UX does not require shared session or token boundaries

The platform may reuse a design system and components, but the authentication clients, token audiences, cookie scope and API authorization must be deliberate. A user's Family View session should not silently inherit Staff Mode privileges. A vendor session should not be capable of calling Campus Insights employee endpoints simply because the apps share the same API host.

## 2.6 Build to the minimum data required

Each extension should expose only the data required to complete its purpose. Avoid “just in case” replication of student records, payment data, incident details, vendor credentials or university information.

## 2.7 Human accountability for consequential actions

AI can explain, summarize, classify, prepare and recommend. Authorized humans or approved deterministic workflows remain responsible for consequential decisions involving:
- lease terms and execution;
- payment arrangements and refunds;
- resident eligibility and screening;
- deposits, fees and charges;
- safety, conduct and emergency response;
- vendor contract commitments and invoice approval;
- university disclosures; and
- access to physical spaces.

---

# 3. Target Ecosystem and UX Entry-Point Architecture

## 3.1 Recommended product map

```text
                         CAMPUS CONSTITUENT PLATFORM
        Shared identity, relationship graph, canonical data, integration,
            notifications, audit, policy, workflow and design system
                                      |
        +-----------------------------+-------------------------------+
        |                             |                               |
  INTERNAL EXPERIENCE          RESIDENT EXPERIENCE              EXTERNAL WORKSPACES
        |                             |                               |
  Campus Insights               Campus Living                     Campus Leasing
  Employees / Leadership        - Resident                         Prospects / Applicants
  Mycroft / InsightCharts       - Family / Guarantor
  Winston                       - Student Staff                    Campus Crew
                                                                      Vendors / Crews
                                                                      
                                                                  Campus Connect
                                                                  University / P3
```

Campus Insights remains the employee-facing operating intelligence product. The external portals use curated services and data products from the same platform; they do not become unrestricted Campus Insights clients.

## 3.2 Recommended domains and URLs

Illustrative URL pattern:

| Experience | Example URL | Access pattern |
|---|---|---|
| Campus Insights | `insights.campusapartments.com` | Enterprise employee identity; employee role and scope required |
| Campus Living | `living.campusapartments.com` | Resident login; invited Family and approved Student Staff role contexts |
| Campus Leasing | `leasing.campusapartments.com` | Public browsing; lead/contact identity for saved or submitted activity |
| Campus Crew | `crew.campusapartments.com` | Vendor organization and individual worker identity; assignment-based access |
| Campus Connect | `connect.campusapartments.com` | University/partner identity; agreement- and property-scoped access |

The exact domain strategy is subject to branding, DNS, hosting and security review. The important point is a clearly recognizable entry point and a separate audience boundary.

## 3.3 One monorepo, multiple app shells

Recommended implementation pattern:
- one source repository or coordinated repositories with a common release discipline;
- shared design system, accessibility components and visual tokens;
- shared authentication and API client libraries where appropriate;
- shared domain types and validation schemas;
- independent frontend app shells/builds for Insights, Living, Leasing, Crew and Connect;
- separate app configuration, feature flags and environment settings;
- separate BFF/API audience policies; and
- independently releasable user experiences.

A monorepo can reduce duplication and keep branding consistent. It must not create an assumption that all frontends share the same trust level.

## 3.4 Why not one universal SPA?

A single universal SPA has apparent simplicity: one URL, one login and navigation hidden by role. But it creates several disadvantages:
- every audience loads and is coupled to features they do not need;
- release risk increases because external and internal workflows change together;
- security testing becomes harder to reason about;
- the user experience becomes a menu of modes rather than a purpose-built product;
- vendor and university sessions are harder to isolate;
- prospect traffic and public SEO needs differ from authenticated resident experiences; and
- it becomes tempting to treat UI visibility as authorization.

Use shared libraries and services, but separate the application shells.

## 3.5 Cross-application navigation

Allow intentional handoffs between apps without shared broad authorization:
- Campus Leasing → Campus Living onboarding after a lease/resident record is created and verified.
- Campus Living Family View → authoritative payment/lease portal for permitted tasks.
- Campus Living Staff Mode → Campus Insights task detail only if the employee role truly requires it; most student staff should remain inside a constrained staff workspace.
- Campus Crew → vendor invoice/AP confirmation only through approved external workflow.
- Campus Connect → approved partner reports and evidence packages.

Use signed, short-lived, audience-specific handoff tokens or a standard identity-provider flow. Never pass long-lived access tokens in URLs.

---

# 4. Identity, Relationship and Authorization Architecture

## 4.1 Identity model

Adopt a model with separate entities for:

- **Person/Principal:** the authenticated human identity.
- **Organization:** Campus Apartments, vendor company, university or other partner.
- **Relationship:** the person's connection to an organization, resident, lease, unit, property, work order or agreement.
- **Role:** the job or relationship function—resident, guarantor, authorized payer, CA, RA, vendor technician, crew supervisor, university housing partner, prospect, applicant, etc.
- **Scope:** the resources and organizational boundaries applicable to that role.
- **Entitlement:** the allowed operations and data fields.
- **Delegation/consent:** a resident's or organization owner's explicit grant where required.
- **Credential/session:** the authentication method and active session context.
- **Audit event:** a record of grants, access, changes, approvals and revocation.

A user's base identity does not itself grant access to a property, resident, lease, work order or partner dataset.

## 4.2 Relationship records should be explicit and time-bound

Examples:
- Guarantor A is associated with Lease L because the authoritative lease/guaranty record identifies A as a guarantor.
- Family member B is an emergency contact for Resident R, but has no financial or lease rights.
- Resident R is also a CA assigned to Property P for a defined academic term and shift role.
- Vendor worker C is employed by Vendor V and assigned to Work Orders W1 and W2 during approved windows.
- University user D represents Partner U with access to the agreed P3 property set and report package.
- Prospect E is attached to a lead/application, not yet a resident or leaseholder.

Each relationship should have:
- source/provenance;
- effective start and end dates;
- grantor and approval path;
- scope;
- permitted actions;
- consent or contractual reference where applicable;
- status; and
- a revocation path.

## 4.3 Multiple roles and workspace switching

A single person may have multiple roles. The UX should provide a clear workspace switcher when more than one active role exists. Switching workspace should:
- re-evaluate authorization server-side;
- update navigation and task context;
- avoid carrying sensitive data into the new workspace;
- preserve a clear visual indication of current mode; and
- create an audit event for meaningful context changes.

Do not make the user sign out and create a second account merely because they are both a resident and a CA. Equally, do not simply add staff privileges to the resident role. Use separate role assignments and scoped authorization.

## 4.4 Authentication strategy by audience

| Audience | Recommended authentication | Additional control |
|---|---|---|
| Employees / Campus Insights | Enterprise OIDC identity provider; MFA and enterprise lifecycle controls | Employee role, portfolio/property scope, conditional access as required |
| Residents | Passwordless email/SMS magic link or supported university SSO | Strong identity-to-resident matching; session protection; recovery path |
| Parents / guarantors | Separate invited identity; email verification and step-up authentication for financial/legal actions | Verify guarantor/authorized-payer relationship; never use resident credentials |
| Vendors | Vendor organization onboarding plus individual worker accounts | MFA for supervisors/admins; assignment and time-window authorization |
| Universities | Partner federation/SSO where feasible; otherwise verified partner accounts with MFA | Agreement and property-scoped entitlements; periodic access review |
| Prospects | Public browsing; email/phone verification for saved leads, tours and applications | Rate limits, bot/fraud controls and separate lead identity from resident identity |
| Student staff | Employee/student identity or managed student-worker account | Explicit staff role assignment, training/term dates and step-up for sensitive tasks |

## 4.5 Authorization must be enforced in APIs and data access

The frontend may adapt its menus, but the API must independently enforce:
- application audience;
- organization and role membership;
- property, unit, lease, work-order or agreement scope;
- permitted action;
- record-level and field-level access;
- assignment and time-window constraints;
- consent/delegation status; and
- approval state.

Never depend on hiding a button or route. Never assume a GUID is a security control. Resolve public GUIDs to internal identifiers within the API and apply authorization before reading or mutating the resource.

The existing Campus Insights technical convention should continue: SQL primary and foreign keys use BIGINT internally, but no database INT/BIGINT IDs are exposed in URLs, DTOs, browser state, AI tool results or exports. Use separate public GUIDs.

## 4.6 Session and application isolation

Recommended controls:
- distinct OIDC client registrations or audience configuration for materially different applications;
- short-lived access tokens and refresh-token controls appropriate to the audience;
- secure, HttpOnly, SameSite cookies where a BFF/session approach is used;
- no broad wildcard cookie scope across all application subdomains;
- CSRF protection for cookie-authenticated mutations;
- strict CORS allowlists;
- CSP and clickjacking protections;
- separate secret/configuration management per application;
- explicit token audience validation; and
- no sharing of vendor or partner session tokens with Campus Insights.

A shared identity provider can support single sign-on without making all products one security zone.

## 4.7 Invitation and account recovery

External access should be invitation-based when it relates to an existing property relationship:
- invitee receives a time-limited activation link;
- email/phone is verified;
- relationship is matched against an authoritative record or approved sponsor;
- user reviews the requested permissions;
- activation and grant are logged;
- expiry/review date is assigned; and
- revocation can occur independently of the account itself.

Recovery must not silently transfer a resident's account to a parent, guarantor, roommate or staff member. Support teams should use identity-verification procedures and audited override paths.

---

# 5. Audience Proposal One — Parents & Guarantors: Campus Family

## 5.1 Strategic positioning

**Campus Family should be a role-specific experience within Campus Living—not a separate application by default.**

Parents and guarantors are important stakeholders in student housing, but the category is not a single permission group. A parent may be:
- a named lease guarantor;
- an authorized payer;
- a lease co-signer;
- an emergency contact;
- a move-in support contact; or
- simply a family member with no formal access rights.

Those relationships should be modeled independently. “Parent” is not an entitlement.

## 5.2 Value proposition

> **Stay Informed. Support Easily.**

Give parents and guarantors confidence and a simpler way to complete the responsibilities they actually hold—without exposing the student's private day-to-day activity.

## 5.3 Primary needs

- Complete an assigned financial or guarantor task.
- Understand the status of a payment responsibility or required document.
- Upload proof of insurance where the lease or policy permits.
- Sign a document only when the individual is a legally designated signer.
- Receive move-in instructions and property logistics when authorized.
- Receive emergency building notices relevant to the relationship.
- Know how to contact the appropriate property team.

## 5.4 Recommended Family View capabilities

### A. Financial task center
- View the specific payment responsibility or balance information the user is authorized to see.
- Deep-link to the authoritative payment portal.
- Pay an authorized charge or contribution through the approved payment provider.
- Set up or manage autopay only when the payment account and mandate permit.
- View payment confirmation and status from the authoritative system.
- Explain common statement components in plain language without creating a shadow ledger.

### B. Guarantor and document center
- View outstanding guarantor obligations.
- Upload proof of insurance if the user is authorized to provide it.
- View document submission and verification status.
- Sign a guaranty, renewal addendum or other document only if the individual is a party to that document and the approved e-sign system identifies them as a signer.
- View deadlines and next steps.

### C. Move-in support
- Property arrival instructions.
- Parking/loading information.
- Move-in appointment details where sharing is permitted.
- Checklist items the guarantor is responsible for.
- Contact and escalation details.
- Emergency building notices relevant to the property.

### D. Limited resident-support information
- Optional resident-shared move-in status or selected logistics.
- No default access to maintenance details, roommate interactions, private messages, community activity, academic resources, individual wellness-resource usage or resident account settings.
- No ability to impersonate the resident.

### E. Communication preferences
- Separate notifications for financial, document, move-in and emergency categories.
- Resident-approved sharing of selected updates where appropriate.
- Parent/guarantor ability to manage their own contact preferences without altering the student's.

## 5.5 Permission model: relationship-specific, not parent-wide

Recommended grants:

| Relationship | Possible access | Not implied |
|---|---|---|
| Named guarantor | Guaranty status, assigned documents, guarantor obligations, permitted payment tasks | Resident's full ledger, service history, messages or community activity |
| Authorized payer | Specific payment account/charges and payment status | Lease signing, resident details or maintenance records |
| Lease co-signer | Documents and obligations for which they are a party | All resident information |
| Emergency contact | Emergency communication when policy and resident authorization allow | Financial or lease information |
| Parent/family supporter | Only information explicitly shared or granted | Any account access based only on family relationship |

The resident's privacy should be the default. Where the guarantor has a direct contractual right or obligation, that access should be derived from the authoritative record—not from a broad parent invitation.

## 5.6 Critical workflow: invitation and activation

1. A guarantor relationship is created or confirmed through the authoritative lease/guaranty process.
2. Campus Living sends a separate invitation to the designated email/phone.
3. The recipient verifies identity and establishes their own account.
4. The app displays the exact relationship and permissions available.
5. The user completes only the tasks assigned to that relationship.
6. Access is reviewed or revoked when the lease/guaranty relationship ends or changes.

A resident may separately choose to share selected non-contractual information with a family member, but that sharing must be explicit, granular and revocable. It should not expose the resident's entire Campus Living session.

## 5.7 Integrations

- Entrata/PMS: guarantor relationship, lease/document status, approved charge/payment references and resident/property association.
- E-signature provider: signer identity, document envelope, status and completion evidence.
- Payment processor: hosted payment or tokenized checkout, transaction reference and result; do not store card/bank credentials in Campus Living.
- Insurance compliance provider or approved document workflow: upload, review and expiry status.
- Notifications: email/SMS/push according to user preference and permitted notice type.

## 5.8 Campus Insights value

- Mycroft can detect outstanding guarantor tasks approaching deadlines, payment integration exceptions and repeated confusion about billing instructions.
- InsightCharts can show task completion, document compliance and payment workflow exceptions at an aggregate level.
- Winston can prepare staff follow-up and explain where a guarantor journey is blocked.

Campus Insights should not expose family contact details or individual payment status to broad employee audiences. Access belongs to authorized finance/leasing roles and is logged.

## 5.9 Success measures

- Guarantor activation rate among eligible accounts.
- Completion time for assigned guarantor tasks.
- Payment/document task completion before deadline.
- Reduction in parent/guarantor calls for status clarification.
- Failed invitation and identity-match rate.
- Permission-related support incidents.
- Resident privacy complaints and unauthorized access events (target: zero).

## 5.10 Risks and controls

- **Over-sharing:** separate grants by legal/operational relationship; granular resident-controlled sharing.
- **Credential sharing:** separate accounts and identity; never encourage a parent to use the student's login.
- **Unauthorized signing:** rely on the authoritative signer list and e-sign provider.
- **Payment data exposure:** use hosted payment/tokenization and least privilege.
- **Outdated guarantor association:** reconcile against the authoritative lease record and revoke stale grants.
- **Family conflict:** provide privacy-safe support and a controlled escalation procedure.

## 5.11 Delivery sequence

1. Guarantor invitation and independent account activation.
2. Assigned document/status center and payment deep links.
3. Authorized insurance upload and document tracking.
4. Move-in logistics and property emergency notices.
5. More advanced delegated sharing only after resident research and privacy review.

**Assessment:** High-value, comparatively bounded extension to Campus Living. A strong candidate for the first external audience pilot, provided the guarantor and payer data can be authoritatively matched.

---

# 6. Audience Proposal Two — Vendors, Contractors & Turn Crews: Campus Crew

## 6.1 Strategic positioning

**Campus Crew should be a separate mobile-first external field execution portal—not a vendor persona inside the full Campus Insights application.**

Vendors need to know what work is assigned, where to go, how to access the work area, what standard is expected, what evidence to submit and how to get an invoice approved. They do not need property financial analytics, resident rosters, portfolio dashboards or internal employee discussions.

## 6.2 Value proposition

> **Arrive. Complete. Verify.**

Give approved vendors and turn crews a simple field workflow that reduces dispatch friction, improves proof of completion and accelerates review of authorized work.

## 6.3 Vendor categories and operating models

The vendor model should distinguish:
- reactive maintenance contractors (plumbing, HVAC, electrical, locksmiths, pest control);
- recurring service vendors;
- make-ready vendors (cleaning, painting, flooring, carpet, furniture, trash removal);
- project/renovation contractors; and
- vendor company supervisors who dispatch their own employees.

A vendor company may have a master relationship with Campus Apartments, while each individual worker receives access only to specific assignments and time windows.

## 6.4 Recommended Campus Crew capabilities

### A. Vendor onboarding and compliance
- Vendor organization profile.
- Individual worker roster and supervisor roles.
- Contract/service category and approved property coverage.
- Insurance/COI, W-9 and required compliance document tracking where appropriate.
- Safety acknowledgements and property-specific access rules.
- Vendor agreement and rate-card references.
- Suspended/expired vendor state that blocks new assignments.

### B. Dispatch and work-order intake
- Assigned work queue.
- Work order scope, priority, location and resident-impact context minimized to need-to-know.
- Service window and arrival instructions.
- Required skills, certifications and materials.
- SLA or completion target.
- Accept/decline with reason.
- Request clarification and controlled communication with the property team.

### C. Field execution
- Mobile-first job detail and checklist.
- Start/arrival and completion timestamps.
- Before/after photos and evidence.
- Materials and labor entries.
- Exception reasons (no access, resident unavailable, wrong scope, parts delay, unsafe condition).
- Reassignment or supervisor review.
- Resident privacy and safety instructions relevant to the job.

### D. Controlled property access
- Request a work-specific access credential after assignment and authorization.
- Generate time-bound, unit/door-specific PIN or mobile credential through the approved access-control platform.
- Revoke or expire access automatically after the work window.
- Record issuance, use, expiry and revocation events.
- Escalate failed entry through the designated property process.

### E. Completion verification
- Vendor submits completion checklist and photo evidence.
- Property employee reviews and accepts, rejects or requests rework.
- Resident confirmation can be collected separately where appropriate.
- Formal work-order status is updated only through the authoritative integration and approved workflow.

### F. Invoice and payment workflow
- Submit invoice against an approved work order, PO or contract authorization.
- Line-item labor, materials, taxes and attachments.
- Validate submitted amounts against approved scope/rates.
- Route discrepancies to the responsible approver.
- Track invoice received, exception, approved, submitted to AP and paid status where the AP system provides it.
- Do not let vendor submission itself authorize an accounting posting or payment.

### G. Turn crew operations
- Batch assignments by property, building, floor or turn phase.
- Crew lead assignment and roster.
- Day-by-day schedule and completion checklist.
- Unit readiness and rework queue.
- Before/after evidence and sign-off.
- Safety and access briefing.
- Capacity and progress reporting.

## 6.5 Recommended vendor roles

| Role | Scope | Typical actions |
|---|---|---|
| Vendor Organization Admin | Vendor company profile and authorized properties | Manage workers, compliance documents, service categories |
| Vendor Dispatcher | Company's assigned jobs | Accept, allocate and monitor work orders |
| Crew Supervisor | Assigned property/turn batch | Assign workers, review evidence, request clarification |
| Field Technician | Individual assigned work | View assigned job, check in, perform task, upload evidence |
| Invoice Submitter | Approved vendor work and billing | Submit invoice lines and supporting documents |

Vendor roles should not grant access to Campus Insights employee dashboards. They should see only the vendor workspace and the assigned records.

## 6.6 Critical workflow: dispatch to approved invoice

1. The authoritative work-order system creates or authorizes a job.
2. Campus integration publishes the minimum job envelope to Campus Crew.
3. Vendor dispatcher accepts and assigns an eligible worker.
4. The system validates training/compliance and job scope.
5. If access is needed, Campus Crew requests a time-limited credential from the access provider.
6. The technician checks in and records work progress.
7. The technician uploads required evidence and materials/labor entries.
8. The property employee reviews the work and accepts or requests rework.
9. The vendor submits an invoice linked to the work authorization.
10. Approved invoice data is handed to the AP/accounting system; invoice status is returned where supported.

## 6.7 Integration requirements

- Entrata or designated work-order system: assignment, scope, status, property/unit references.
- Procurement/contract system: vendor approval, rate card, contract and purchase order.
- Vendor onboarding/compliance provider: insurance and tax documents.
- Access-control platform: credential issuance, expiry, revocation and door event references.
- AP/accounting system: invoice intake, approval and payment status.
- Campus Insights: performance analytics, SLA monitoring, rework, cost, vendor reliability and turn readiness.

## 6.8 Campus Insights value

Mycroft can monitor:
- accepted versus unaccepted dispatches;
- late arrival or completion;
- SLA breaches;
- repeat work and rework;
- invoice variance;
- turn milestone slippage;
- vendor compliance expiry; and
- access credential exceptions.

InsightCharts can show:
- vendor scorecards;
- work-order cycle time;
- first-time fix rate;
- rework rate;
- cost by job category/property;
- invoice exception funnel; and
- turn productivity by crew and phase.

Winston can summarize vendor performance, prepare exception reviews and draft follow-up requests. Vendor-visible information should be limited to that vendor's own jobs, metrics and corrective actions.

## 6.9 Security and operational controls

- No permanent/master unit PINs issued to vendors.
- Credentials must be scoped to a door/resource, time window and assigned worker.
- Vendor must not see resident names, phone numbers or personal details unless operationally necessary and authorized.
- Access event logging and rapid revocation are mandatory.
- Before/after photos must be purpose-limited and avoid unnecessary capture of residents or personal possessions.
- Invoice submission is not invoice approval.
- Vendor administrators cannot give themselves property access without a valid job assignment.
- Suspended/expired vendor status must immediately block new access grants.
- A manual property access procedure remains available when the digital system fails.

## 6.10 Success measures

- Time from work-order authorization to vendor acceptance.
- Time from acceptance to arrival.
- First-time completion rate.
- Rework and repeat dispatch rate.
- Turn units completed per crew/day.
- Percentage of jobs with complete evidence.
- Invoice exception and approval cycle time.
- Vendor compliance completion.
- Access credential failure, overrun and revocation rate.

## 6.11 Delivery sequence

1. Vendor directory, organization onboarding and individual user identity.
2. Assigned work queue and accept/decline.
3. Field status, checklist and evidence capture.
4. Access-control integration with time-bound credentials.
5. Turn crew batch operations.
6. Invoice submission and AP status integration.
7. Vendor scorecards and Winston-assisted exception reviews.

**Assessment:** Potentially one of the highest operating-leverage extensions, especially for August turn. It has greater security and integration complexity than Family View, so begin with one work category, a small approved vendor group and no automated payment authority.

---

# 7. Audience Proposal Three — University & Campus Partners: Campus Connect

## 7.1 Strategic positioning

**Campus Connect should be a distinct university/P3 partner workspace powered by curated Campus Insights data products.**

Do not give university users ordinary Campus Insights access and rely on a university persona filter. Partner users should receive a dedicated external workspace whose reports, datasets and actions are explicitly permitted by the relevant agreement.

## 7.2 Value proposition

> **Connect the Community. Demonstrate the Partnership.**

Provide authorized university stakeholders with clearer coordination, agreed performance reporting and a controlled view of partnership commitments—without exposing internal Campus Apartments data or unrestricted resident-level records.

## 7.3 Partner categories

Different university roles may include:
- university housing leadership;
- Residence Life and student affairs;
- P3 partnership managers;
- campus facilities and capital-project staff;
- university safety/emergency communications teams; and
- authorized finance or institutional reporting representatives.

Each has a different need. Campus Connect should support agreement-specific workspaces, not a universal university dashboard.

## 7.4 Recommended capabilities

### A. Partnership overview
- Property/project summary.
- Agreed occupancy or availability metrics at permitted aggregation level.
- Maintenance/service performance summaries.
- Move-in readiness and turn milestones.
- Approved resident experience measures.
- Open partnership actions and decisions.

### B. P3 obligations and governance
- Agreement and milestone register.
- Reporting calendar.
- Responsible Campus and university owners.
- Evidence and deliverable submission.
- Meeting agenda, minutes and decisions.
- Remediation plans and action tracking.

### C. Development and capital projects
- Milestone schedule.
- Approved project status.
- Change/decision log at an agreed level.
- Handover and stabilization checklist.
- Document and evidence access.

### D. Campus resource coordination
- Official university resource links presented in Campus Living.
- Academic calendar and event feed coordination.
- Approved service notices.
- Shuttle or transit information where integrated.
- Joint communications planning.

### E. Emergency communication alignment
- Mirror or relay approved emergency notices from the university or property source.
- Show source, issue time and freshness.
- Distinguish an official alert from a Campus Apartments service notice.
- Track technical delivery/acknowledgement only where the underlying system genuinely supports it.
- Maintain the university's or property's designated alert system as the authoritative originator.

### F. Reporting and evidence room
- Scheduled reports and partner scorecards.
- Source notes, definitions and refresh dates.
- Downloadable approved evidence packs.
- Access and publication audit trail.
- Partner comments and response tracking.

## 7.5 Explicit exclusions from default Campus Connect scope

The following should not be included by default:
- identifiable resident conduct logs;
- individual wellness/counseling records or resource usage;
- academic performance, enrollment or disciplinary records;
- general resident rosters with unnecessary personal data;
- internal Campus Apartments financial details not covered by the agreement;
- internal employee commentary or Winston conversations; and
- unrestricted work-order notes or resident communications.

A university may have a legitimate contractual or operational need for limited resident-level coordination in a specific scenario. That should be handled as a separately approved data-sharing workflow, with purpose, scope, roles, retention and audit—not as a general dashboard feature.

The term “FERPA-compliant conduct logs” should not be used as a blanket product promise. Applicability and permitted disclosure depend on the institution, record, relationship, agreement and legal analysis. The safer product design is to keep education records in university-controlled systems and provide the minimum approved operational coordination data needed by the parties.

## 7.6 Partner access model

A university user should be tied to:
- a verified university organization;
- a specific partnership agreement or authorization;
- defined properties/projects;
- defined report/data products;
- specific permitted actions; and
- an access review/expiry date.

Different university roles should have different entitlements. For example, a facilities representative may see project milestones and building condition issues, while a housing director may see agreed aggregate occupancy and service measures. Neither should automatically see resident-level personal data.

## 7.7 Integration requirements

- Campus Insights: curated metrics, findings and approved reporting datasets.
- University identity provider: SSO/federation where available.
- University systems: academic calendar, transit, approved resource directory and emergency alert feed where agreed.
- Agreement/document repository: obligations, deliverables and evidence.
- Campus Apartments source systems: occupancy, readiness, project and maintenance data subject to contract and aggregation controls.

## 7.8 Campus Insights value

Campus Connect becomes the external publication and collaboration layer for Campus Insights, not a direct view into its data warehouse.

Mycroft can detect late commitments, missing evidence and service exceptions. InsightCharts powers agreed partner scorecards. Winston prepares partner meeting packs and follow-up summaries for human approval. All external reports should be generated from approved data products with consistent definitions and publication controls.

## 7.9 Success measures

- Partner report preparation time.
- On-time reporting and milestone completion.
- Partner satisfaction and response time.
- Number of manual reconciliations removed.
- Remediation completion and issue recurrence.
- Access review completion and unauthorized disclosure incidents.

## 7.10 Delivery sequence

1. Partner, agreement and entitlement model.
2. Secure partner sign-in and read-only property summary.
3. Agreed P3 scorecards and reporting packages.
4. Obligation and milestone tracking.
5. Selected university resource/calendar integrations.
6. Controlled emergency notice integration after operational validation.
7. Additional workflows only when a specific agreement and owner justify them.

**Assessment:** High strategic potential for P3 differentiation, but the highest governance sensitivity of the five audience extensions. Do not start with resident conduct or wellness data. Start with aggregate operating information, obligations, milestones and reporting.

---

# 8. Audience Proposal Four — Prospects & Touring Families: Campus Leasing

## 8.1 Strategic positioning

**Campus Leasing should be a public-first pre-lease experience that shares Campus Living components and platform services, but has its own funnel, URL and lead identity model.**

A prospect is not a resident. Their data, permissions, expectations and legal relationship are different. They should not enter the resident application and then have menus hidden.

## 8.2 Value proposition

> **Explore. Match. Tour. Apply.**

Give prospects a responsive 24/7 way to understand availability, pricing and property fit, book or complete a self-guided tour, and hand off smoothly into the authorized application and lease process.

## 8.3 Core capabilities

### A. Property and bed discovery
- Search by university, neighborhood, property and move-in date.
- Browse floor plans, room types, amenities and property details.
- Availability by bed/unit and lease term where source data supports it.
- Clear “as of” timestamps and availability confidence.
- Waitlist or inquiry option when live availability is not available.

### B. Transparent pricing
- Display approved rent and known recurring charges.
- Explain what is included and excluded.
- Distinguish estimates from final lease charges.
- Show pricing effective date and lease-term assumptions.
- Avoid presenting an incomplete price as “all-in.”
- Link to formal fee schedule and application terms.

### C. 24/7 AI leasing Q&A
- Approved answers about floor plans, amenities, location, policies and tour logistics.
- Lead qualification and follow-up preferences.
- Booking assistance.
- Clear transfer to a leasing employee.
- No hallucinated availability, discounts or lease terms.

### D. Self-guided tour
- QR check-in at a designated tour point.
- Verified tour appointment and identity check.
- Property-specific route and instructions.
- One-time access credential for approved doors and time windows only where the access system supports it.
- Safety check-in and emergency contact instructions.
- Automatic credential expiry and audit.
- Fallback to staffed tour or rescheduling.

### E. Roommate exploration
- Optional lifestyle/preference questionnaire.
- Opt-in roommate interest connection.
- Clear disclosure of what is shared.
- No sensitive or protected-trait matching.
- No guarantee of compatibility.
- Formal roommate assignments remain in the approved leasing/property process.

### F. Application handoff
- Save preferred property and floor plan.
- Capture lead source and follow-up preference.
- Transfer into Entrata or approved leasing CRM/application.
- Preserve campaign/lead attribution.
- Show application status only when the authoritative system provides it.
- Convert to resident onboarding once a lease/resident record is created and identity is matched.

## 8.4 Critical workflow: tour to resident onboarding

1. Prospect discovers a property or floor plan.
2. Availability and pricing are retrieved from the approved leasing source and shown with freshness information.
3. Prospect books a staffed or eligible self-guided tour.
4. Campus Leasing provides route and time-bound access instructions if authorized.
5. Prospect applies through the approved application process.
6. Screening, approval, lease generation, signing and payment remain with designated systems and policy owners.
7. Once a valid resident/lease record exists, the integration creates or links the resident identity and issues a Campus Living onboarding invitation.
8. The prospect experience transitions into resident onboarding without duplicating profile entry.

## 8.5 Integrations

- Entrata or leasing CRM: property, floor plan, availability, prospect/lead, application and lease handoff.
- Pricing/revenue tools: authorized offer and price information.
- Tour scheduling: appointment inventory and host availability.
- Access control: temporary tour credentials and revocation.
- Identity/communication: prospect verification and follow-up permissions.
- Campus Living: conversion/onboarding and property content reuse.

## 8.6 Campus Insights value

Mycroft can identify slow lead response, tour no-shows, stale availability, application drop-off and pricing/availability exceptions. InsightCharts can show the prospect funnel, tour-to-application conversion and response time. Winston can summarize leads requiring human attention and prepare follow-up tasks.

The platform should not allow the prospect-facing AI to expose internal pricing strategy, revenue assumptions or other commercially sensitive Campus Insights information.

## 8.7 Success measures

- Lead response time.
- Prospect-to-tour conversion.
- Tour attendance and self-tour completion.
- Tour-to-application conversion.
- Application completion and handoff success.
- Availability and pricing data accuracy.
- Lead duplicate rate.
- Time from lease completion to Campus Living activation.

## 8.8 Risks and controls

- Stale bed availability and pricing.
- Misleading “all-in” cost presentation.
- Unsafe self-guided tour access.
- Prospect identity and fraud.
- Unauthorized discounts or AI-generated promises.
- Roommate matching bias or sensitive profiling.
- Lead duplication across CRM/PMS.

## 8.9 Delivery sequence

1. Public property content and lead capture.
2. Approved availability/pricing display with freshness indicators.
3. AI Q&A with controlled knowledge and human handoff.
4. Tour scheduling and staffed-tour workflows.
5. Self-guided tours at selected properties with suitable access-control infrastructure.
6. Application handoff and resident onboarding bridge.
7. Optional roommate discovery after legal, privacy and user research.

**Assessment:** High strategic value because it extends the experience before the lease. It should be built as a separate public funnel rather than a Campus Living resident mode. Self-guided access should be a later property-specific capability, not a prerequisite for launching Campus Leasing.

---

# 9. Audience Proposal Five — Campus Ambassadors & Community Assistants: Campus Living Staff Mode

## 9.1 Strategic positioning

**Staff Mode should be a protected workspace inside Campus Living for student workers who are also residents.**

CAs/RAs occupy a hybrid position. They may use Campus Living as residents, but also perform assigned shifts, event operations, inspections, community communication and selected incident reporting. They should not need a personal phone number or personal messaging account to do that work.

## 9.2 Value proposition

> **Support the Community. Stay Connected. Work Securely.**

Give student staff the tools to complete assigned work, communicate through approved channels and document activities—without turning their resident account into an unrestricted employee account.

## 9.3 Core capabilities

### A. Shift and task center
- Shift schedule and assignment.
- Duty checklist and handoff notes.
- Building/area-specific tasks.
- Escalation directory.
- Acknowledgement and completion status.
- Supervisor review.

### B. Event operations
- Event setup checklist.
- QR event check-in scanner.
- Attendance count and eligibility rules.
- Post-event report and incident flag.
- Equipment/room booking status.
- No unnecessary student data export.

### C. Inspection workflows
- Assigned common-area or checklist inspections.
- QR scan at designated locations.
- Time-stamped condition capture.
- Issue escalation to facilities.
- No broad access to private unit interiors unless the role, policy and resident notice explicitly authorize the task.

### D. Resident communications
- Masked/in-app messaging or approved relay.
- Role-based announcement templates.
- Group communication to assigned building/floor populations.
- No disclosure of personal phone number by default.
- Work/resident context indicator.
- Archived, auditable messages for official tasks where required.

### E. Incident and concern routing
- Structured incident intake with minimum necessary detail.
- Immediate route to professional staff or designated emergency channel for serious matters.
- Clear limits on what CAs should assess or decide.
- Supervisor escalation and handoff.
- Restricted access to sensitive reports.

### F. Resident-to-staff context separation
- Resident view remains available when off duty.
- Staff mode is visibly activated and scoped to current assignment.
- Staff-only resident information is not visible in the ordinary resident experience.
- Staff cannot access their own resident case or private records through staff privileges.
- Staff assignments expire at term/role end.

## 9.4 Recommended roles

| Role | Scope | Typical permissions |
|---|---|---|
| Community Assistant | Assigned building/floor and shifts | View assigned tasks, run event check-in, send approved messages, report common-area issues |
| Resident Assistant | Assigned residence area and approved duties | Similar to CA, plus specific approved resident support/inspection workflows |
| Ambassador | Approved marketing/event tasks | Event support, approved content tasks, referral activity; no incident or resident case access by default |
| Student Staff Supervisor | Assigned team/property | Assign and review tasks, view team completion and approved incident queue |

## 9.5 Critical workflow: after-hours issue handoff

A resident reports a concern through Campus Living. If it is within the CA's authorized responsibilities, Staff Mode routes a limited task to the on-duty CA. The CA acknowledges and records the action taken. If the issue indicates a safety, medical, conduct or other serious concern, the app routes it to the professional/on-call pathway rather than asking the CA to independently investigate. The system records the escalation and handoff without exposing the report to unauthorized peers.

## 9.6 Integration with Campus Insights

Mycroft can monitor task acknowledgement, overdue shifts, event/inspection patterns and escalation volume at an aggregate operational level. InsightCharts can report event participation, task completion and common-area issues. Winston can prepare supervisor summaries and handoff reports.

Student workers should not be treated as corporate analysts or given general Campus Insights access. Any operational overview provided to a student supervisor should be purpose-limited and scoped to their assigned team/property.

## 9.7 Data and technical requirements

- Student worker identity and employment/appointment record.
- Role, training and term dates.
- Shift schedule and property assignments.
- Message relay and notification service.
- Event and inspection APIs.
- Restricted incident store and escalation workflow.
- Supervisor and professional staff directory.
- Audit log and retention policy.

## 9.8 Risks and controls

- Resident/staff privilege confusion.
- Overexposure to sensitive resident reports.
- Student staff being asked to make professional decisions.
- Personal contact information leakage.
- Staff access surviving after term end.
- Misuse of staff role for personal disputes or curiosity.

Use explicit role activation, least privilege, training gates, term-based expiration, case assignment, access logging and supervisor review. Keep the staff role distinct from the resident relationship.

## 9.9 Success measures

- Shift task completion and handoff quality.
- Event check-in time and reporting completeness.
- Common-area issue response time.
- Time to professional escalation.
- Use of approved masked communications.
- Staff onboarding/offboarding completion.
- Unauthorized access attempts and privacy incidents.

## 9.10 Delivery sequence

1. Staff identity, role assignment and term expiry.
2. Shift checklist and task queue.
3. Event QR check-in and common-area issue reporting.
4. Masked resident communications.
5. Restricted incident intake and professional handoff.
6. Supervisor analytics and Winston summaries.

**Assessment:** A useful extension of Campus Living, but it requires careful training, incident governance and a hard separation between student and staff entitlements.

---

# 10. How the Experiences Fit Together Across the Resident Lifecycle

## 10.1 Lifecycle model

| Lifecycle stage | Audience | Primary experience | Key system connections |
|---|---|---|---|
| Discover | Prospect, touring family | Campus Leasing | Website/content, availability, pricing, CRM, tour scheduling |
| Tour | Prospect, family, leasing staff | Campus Leasing | Scheduling, access control, staff assignment |
| Apply | Prospect/applicant | Campus Leasing handoff | Entrata/CRM/application/screening |
| Commit | Applicant, guarantor | Campus Family + leasing handoff | Lease/guaranty/e-sign/payment |
| Prepare | Resident, guarantor | Campus Living / Family View | Move-in checklist, documents, insurance, notices |
| Move in | Resident, family, student staff, turn crews | Campus Living, Staff Mode, Campus Crew | Unit readiness, access, inspection, work orders |
| Live | Resident, CA/RA, property staff | Campus Living and Staff Mode | Maintenance, package, access, amenity, events |
| Maintain | Resident, vendor, property staff | Campus Living + Campus Crew | Work order, dispatch, access credential, proof, invoice |
| Partner | University stakeholders | Campus Connect | Agreement, aggregate occupancy/service/project reporting |
| Renew | Resident, guarantor where authorized, leasing | Campus Living / Family View / Campus Leasing handoff | Renewal offer, lease, pricing, resident intent |
| Move out | Resident, turn crew, property staff | Campus Living + Campus Crew | Inspection, key return, deposit process, turn readiness |
| Stay connected | Graduate/former resident, prospect/referrer | Campus Leasing / approved alumni journey | Referral, contact preferences, portfolio discovery |

## 10.2 Example: one property, several audiences

A unit has a leaking sink before move-in:
- The turn crew sees an assigned repair in Campus Crew.
- The property manager sees the work-order and readiness exception in Campus Insights.
- Mycroft flags the unit as at risk of missing readiness.
- Winston prepares the issue summary and escalation.
- The resident sees the approved readiness status in Campus Living when relevant.
- A parent/guarantor sees only the move-in logistics they are entitled to see, not technician notes or internal work-order commentary.
- The university partner sees the aggregate readiness KPI or project exception only if the agreement permits it.

The same operational fact can support different experiences, but the data exposed to each audience differs.

---

# 11. Shared Platform Services and Domain Architecture

## 11.1 Shared platform capabilities

| Shared service | Responsibility | Consumers |
|---|---|---|
| Identity and federation | Authentication, account lifecycle and MFA | All apps |
| Relationship/entitlement service | Role assignment, scope, delegation, expiry and revocation | All apps and APIs |
| Resident/constituent directory | Person and relationship resolution | Living, Family, Leasing, Insights |
| Property capability registry | Buildings, units, amenities, devices and supported features | All experiences |
| Content and knowledge service | Approved property, university and service content | Living, Leasing, Connect, Hudson |
| Notification service | Email/SMS/push/in-app with preferences and urgency | All experiences |
| Workflow/task service | Assignment, status, approval, escalation and SLA | Insights, Crew, Living, Staff Mode |
| Document/media service | Secure upload, review, access and retention | Family, Crew, Living, Connect |
| Event backbone | Versioned event delivery, retries and correlation | All domain services, Mycroft |
| Integration framework | Entrata, AP, access, vendor, CRM, university and smart-device adapters | All apps |
| Audit and policy service | Access, changes, consent, publication and action history | All apps |
| Analytics/semantic services | Certified measures and curated external data products | Insights, Connect, internal analytics |

## 11.2 Domain services

A modular service architecture could begin with cohesive domains rather than a large number of microservices:

1. **Identity & Relationship:** principal, organization, membership, grant, consent and scope.
2. **Resident Experience:** resident profile context, preferences, help and lifecycle interactions.
3. **Family & Guarantor:** payer/guarantor relationship, assigned tasks and delegated sharing.
4. **Leasing Funnel:** prospect, lead, tour, availability and application handoff.
5. **Work Execution:** work order assignment, vendor job, crew, evidence, completion and rework.
6. **Property Operations:** move-in, turn readiness, inspections, amenity and building service status.
7. **Partner & Agreement:** university partner, agreement, report package, obligation and milestone.
8. **Student Staff Operations:** student-worker assignment, shift, event and restricted incident workflow.
9. **Communications:** message, notification, template, preference and delivery.
10. **Insights Integration:** normalized events, findings, measures and action links.

Start as a modular monolith or a small set of services with explicit boundaries. Split components for independent scaling or security only when justified by actual workload and operational needs.

## 11.3 Shared canonical model extensions

The existing Campus Insights model should be extended to represent external constituents explicitly.

**Identity and organizations**
- Principal / Person
- Organization
- OrganizationMembership
- IdentityProviderLink
- ContactMethod

**Relationship and authorization**
- RelationshipType
- RelationshipAssignment
- RoleDefinition
- RoleGrant
- ResourceScope
- DelegationGrant
- ConsentRecord
- EntitlementPolicy
- AccessReview

**Resident lifecycle**
- Prospect
- Lead
- Applicant
- Resident
- Lease / Guaranty / AuthorizedPayer
- Household / RoommateRelationship
- ResidentLifecycleEvent

**Work execution**
- VendorOrganization
- VendorWorker
- VendorComplianceRecord
- WorkAssignment
- Crew / CrewMember
- AccessCredentialGrant
- WorkEvidence
- CompletionReview
- VendorInvoiceSubmission

**University partnership**
- PartnerOrganization
- PartnershipAgreement
- PartnerUser
- PartnerScope
- Obligation
- Milestone
- ApprovedDataProduct
- ReportPublication

**Student staff**
- StudentWorkerAssignment
- StaffRole
- Shift
- DutyTask
- EventCheckIn
- RestrictedIncidentReference

Use internal BIGINT keys and separate public GUIDs. Avoid building identity relationships as loosely structured JSON claims that cannot be queried, expired or audited.

## 11.4 Data ownership and source map

| Data | Likely authoritative source | Campus platform responsibility |
|---|---|---|
| Resident/lease/guarantor relationship | Entrata or approved PMS/lease record | Resolve and map relationship; do not invent legal status |
| Payment and ledger | PMS/payment provider | Present authorized status/deep link; no duplicate ledger |
| Lead and application | Entrata/CRM/leasing platform | Capture approved prospect context and hand off |
| Availability and pricing | PMS/revenue system | Display with freshness and source context |
| Work order | PMS/work-order platform | Route field UX and synchronize approved status |
| Vendor contract/rates | Procurement/contract system | Enforce approved job/rate reference |
| Vendor invoice | AP/accounting system | Collect submission and status; AP remains authoritative |
| Physical access | Access-control vendor | Request scoped credential; record audit references |
| University record | University system | Link or share only approved data |
| Partnership obligations | Agreement repository/Campus-managed register | Track responsibility, milestone and evidence |
| Resident interaction/feedback | Campus Living | Capture with purpose, consent and retention |
| Mycroft finding/action | Campus Insights | Own evidence, rules, assignments and audit lifecycle |

---

# 12. API, Event and Integration Design

## 12.1 API principles

- Each app talks to an appropriate backend-for-frontend or API audience.
- APIs enforce authorization on every request and mutation.
- Internal source IDs remain server-side; client-facing resources use GUIDs.
- Use idempotency for payments, submissions, work updates and invitations.
- Distinguish authoritative source state from Campus workflow state.
- Include source updated time, ingestion time and display-as-of time.
- Define stale, partial, disconnected and unsupported states explicitly.
- Use least privilege and read-first integration posture.
- Write-back is separately approved, audited and compensatable.

## 12.2 Example API domains

Illustrative routes only; final route naming and schemas belong in the detailed API contract.

**Campus Family**
- `GET /family/relationships`
- `GET /family/obligations`
- `GET /family/documents`
- `POST /family/documents/{publicId}/upload`
- `GET /family/move-in-logistics`
- `POST /family/payment-handoff`

**Campus Crew**
- `GET /crew/assignments`
- `POST /crew/assignments/{publicId}/accept`
- `POST /crew/assignments/{publicId}/check-in`
- `POST /crew/assignments/{publicId}/evidence`
- `POST /crew/assignments/{publicId}/completion`
- `POST /crew/invoices`
- `POST /crew/access-grants/request`

**Campus Connect**
- `GET /connect/partnerships`
- `GET /connect/scorecards/{publicId}`
- `GET /connect/obligations`
- `POST /connect/obligations/{publicId}/evidence`
- `POST /connect/reports/{publicId}/acknowledge`

**Campus Leasing**
- `GET /leasing/properties`
- `GET /leasing/availability`
- `GET /leasing/pricing`
- `POST /leasing/leads`
- `POST /leasing/tours`
- `POST /leasing/applications/handoff`

**Campus Staff Mode**
- `GET /staff/shifts`
- `GET /staff/tasks`
- `POST /staff/tasks/{publicId}/complete`
- `POST /staff/events/{publicId}/check-in`
- `POST /staff/issues`
- `POST /staff/escalations`

These routes are examples to illustrate domain separation, not approved endpoints.

## 12.3 Event architecture

Use versioned domain events and a message broker/event bus to connect services. Candidate events include:

**Identity and relationship**
- `RelationshipGranted`
- `RelationshipRevoked`
- `ConsentGranted`
- `ConsentRevoked`
- `AccessReviewDue`

**Family**
- `GuarantorInvitationSent`
- `GuarantorActivated`
- `GuarantorTaskCompleted`
- `InsuranceDocumentSubmitted`
- `AuthorizedPaymentCompleted`

**Leasing**
- `ProspectLeadCreated`
- `TourScheduled`
- `TourCheckedIn`
- `ApplicationHandoffCompleted`
- `ProspectConvertedToResident`

**Vendor / Crew**
- `VendorAssignmentPublished`
- `VendorAssignmentAccepted`
- `VendorWorkStarted`
- `AccessCredentialGranted`
- `AccessCredentialExpired`
- `WorkEvidenceSubmitted`
- `WorkCompletionReviewed`
- `VendorInvoiceSubmitted`

**University**
- `PartnerReportPublished`
- `PartnerObligationDue`
- `PartnerMilestoneChanged`
- `PartnerEvidenceSubmitted`

**Student Staff**
- `StudentStaffRoleGranted`
- `StudentStaffShiftStarted`
- `DutyTaskCompleted`
- `EventCheckInRecorded`
- `IncidentEscalated`

Events should carry minimal data plus identifiers and policy classification. Do not publish full lease documents, resident messages, photos, medical/wellness information or confidential university content into general analytics topics.

## 12.4 Mycroft audience-aware routing

Mycroft should route findings by audience and authorization scope:
- internal operating finding → Campus Insights employee queue;
- vendor-specific assignment/status → Campus Crew;
- resident-visible service update → Campus Living;
- partner-reportable aggregate exception → Campus Connect after publication approval;
- student-staff duty task → Campus Living Staff Mode.

A finding should not be copied into every portal by default. It should have an internal owner, allowed external representation and publication policy. The internal finding may contain details that the external view must never disclose.

## 12.5 Winston and Hudson boundaries

- **Hudson** is resident-facing and should only use resident-authorized knowledge and tools.
- **Winston** is employee-facing and may investigate operating data under the employee's permissions.
- Vendor-facing assistance, if later added, should use a limited task assistant scoped to the vendor's assigned job, not Winston's internal capabilities.
- University partner explanations should be based on published partner reports and approved data, not unrestricted Winston access.
- Prospect leasing Q&A should use a curated public leasing knowledge base, not internal Campus Insights metrics or confidential pricing models.

The assistants may share underlying orchestration technology, but their tools, retrieval indexes, prompts, policy layers and audit context must be audience-specific.

---

# 13. Security, Privacy, Legal and Operational Governance

## 13.1 External audience threat model

Every added audience creates a new trust boundary. The principal risks are:
- account takeover;
- over-broad role grants;
- cross-property data leakage;
- unauthorized resident/guarantor access;
- vendor access beyond a valid work assignment;
- physical credential misuse;
- prospect fraud and tour access abuse;
- disclosure of university or student records;
- misuse of student-staff privileges; and
- AI retrieval across the wrong audience's data.

Threat modeling should be completed separately for each external app before production launch.

## 13.2 Data classification

Establish a common classification model, for example:

| Class | Example | Default access posture |
|---|---|---|
| Public | Approved property description, public tour information | Public read |
| Constituent-specific | A guarantor's own obligation, a resident's own request | Relationship-scoped access |
| Operational confidential | Work order notes, vendor rates, staff task details | Internal or assigned vendor only |
| Sensitive resident | Identity documents, detailed complaints, incident details | Restricted, purpose-specific access |
| Financial confidential | Ledger, payment status, invoice and contract pricing | Role and relationship-specific access |
| University/partner restricted | Agreement documents, partner reports, approved student-related data | Agreement-specific access |
| Security critical | Door credentials, device secrets, incident response details | Strongly restricted; never exposed to general AI context |

The classification must be applied at field/document level where a record contains mixed-sensitivity information.

## 13.3 Special attention areas

**Parents and guarantors:** distinguish contractual rights from family relationship and emergency contact. Do not treat payment as permission to access unrelated resident information.

**Vendors:** provide only work scope and access details required for the job. Hide resident contact information unless necessary and authorized.

**Universities:** do not assume the existence of a P3 relationship authorizes disclosure of identifiable student records. Keep university records under university control and share only what an agreement and legal review allow. Avoid marketing claims such as blanket “FERPA-compliant conduct logs” without a reviewed, specific legal and data-governance design.

**Prospects:** minimize lead data, define retention and consent, protect tour access and avoid disclosing other applicants or residents.

**Student staff:** limit exposure to sensitive incidents, use professional escalation and expire role assignments at the end of the appointment.

## 13.4 Physical access and smart credential controls

For Campus Crew and Campus Leasing self-guided tours:
- never issue a master or permanent property PIN;
- bind credentials to a verified individual and specific door/resource;
- restrict by property, unit, purpose and time window;
- generate through the approved access-control provider;
- log issue, use, denial, expiry and revocation;
- revoke immediately when a job/tour is cancelled or worker assignment changes;
- prohibit credentials from appearing in logs, analytics or AI transcripts in clear text; and
- preserve a manual fallback and incident procedure.

## 13.5 Payment, invoice and e-sign boundaries

- Use hosted or tokenized payment flows.
- Campus applications should not store raw card or bank credentials.
- Payment completion must be confirmed by the payment/PMS source.
- A guarantor can sign only documents for which the authoritative workflow identifies them as a signer.
- Vendor invoice submission is not approval.
- AP remains authoritative for payment and accounting status.
- All financial write-back requires idempotency, approval, audit and reconciliation.

## 13.6 AI governance

- Separate retrieval indexes and tools by audience.
- Apply server-side permissions before retrieving source records.
- Prevent cross-tenant and cross-property retrieval.
- Ground answers in approved sources and show timestamps where relevant.
- Require confirmation before consequential actions.
- Keep internal Winston context out of public prospect or external vendor assistants.
- Evaluate prompts and tool outputs for sensitive data leakage.
- Log model version, retrieval evidence, tool calls and human approvals.
- Never expose secrets, physical credentials or restricted incident data to general-purpose chat context.

## 13.7 Retention, revocation and offboarding

Every audience should have a lifecycle:
- prospect lead expires or converts;
- guarantor access ends when the underlying obligation and retention requirements permit;
- vendor worker access ends when assignments or employment end;
- university partner access ends when agreement or role ends;
- student staff role expires at the end of the term or assignment;
- employee access is deprovisioned through the enterprise identity lifecycle.

Retain audit and transaction evidence according to applicable contract, law and policy, but do not retain all user content indefinitely by default.

---

# 14. Recommended Delivery Roadmap

## 14.1 Foundation Wave — Constituent Identity and Permissioning

**Indicative horizon: first 0–3 months of the audience-expansion program**

Deliver:
- identity/principal model;
- organization and relationship model;
- role and scope grants;
- invitation and recovery framework;
- consent/delegation records;
- application audience and token policies;
- public GUID contract conventions;
- audit and access review;
- property capability registry baseline; and
- shared design system/app-shell structure.

**Exit criteria:** a person can hold multiple independent relationships, receive only scoped access, switch workspace safely and have grants revoked without deleting unrelated roles.

## 14.2 Wave 1 — Campus Family MVP

**Indicative horizon: months 3–5**

Deliver:
- guarantor relationship matching;
- invitation and activation;
- independent parent/guarantor account;
- obligation/document status;
- payment deep links or hosted payment handoff;
- selected move-in logistics;
- separate notification preferences; and
- support/audit views for authorized staff.

Start with a limited cohort and the most authoritative data sources. Do not launch broad resident-sharing features initially.

**Exit criteria:** verified access, correct per-relationship permissions, successful task completion and no unauthorized access incidents.

## 14.3 Wave 2 — Campus Crew MVP

**Indicative horizon: months 4–8**

Deliver:
- vendor onboarding and approved worker roster;
- assigned work queue;
- accept/decline and schedule;
- field status and checklist;
- photo/evidence capture;
- property review and rework;
- Mycroft SLA and completion monitoring; and
- Winston internal case summaries.

Initially keep invoice submission and physical access credential automation out of scope unless the systems and controls are ready.

**Exit criteria:** reduced dispatch friction, complete evidence, reliable job status, vendor scope isolation and acceptable field usability.

## 14.4 Wave 3 — Campus Living Staff Mode

**Indicative horizon: months 6–9**

Deliver:
- student staff role assignment and expiry;
- shift schedule and checklist;
- event QR check-in;
- common-area inspection/reporting;
- masked resident communications;
- professional incident escalation; and
- supervisor view.

**Exit criteria:** staff/resident context is clear, roles expire correctly, incident handling is safe and student staff cannot access unauthorized resident records.

## 14.5 Wave 4 — Campus Leasing

**Indicative horizon: months 8–12**

Deliver:
- public property discovery;
- availability and pricing with freshness labels;
- lead capture and CRM handoff;
- Hudson-derived but prospect-specific AI Q&A;
- tour scheduling;
- application handoff; and
- conversion to Campus Living onboarding.

Add self-guided tour access only for properties with appropriate access systems, safety procedures and staffing fallback.

**Exit criteria:** accurate listing data, reliable lead deduplication, controlled AI answers and successful lead-to-lease-to-resident handoff.

## 14.6 Wave 5 — Campus Connect Pilot

**Indicative horizon: months 10–15**

Deliver:
- partner organization and agreement model;
- partner federation or verified login;
- curated P3 scorecard;
- approved occupancy/readiness/service measures;
- obligations and milestone reporting;
- report publication/approval workflow; and
- audit/access review.

Do not include resident-level conduct, health or academic records in the pilot.

**Exit criteria:** university sponsor approval, data-sharing agreement, agreed definitions, partner access review and no sensitive-data leakage.

## 14.7 Wave 6 — Advanced workflow automation

**Indicative horizon: months 15–24**

Potential extensions:
- time-bound vendor access credentials;
- invoice submission and AP status;
- predictive turn staffing and crew capacity;
- property-specific family sharing controls;
- self-guided tour access at additional properties;
- broader university calendar/resource connections;
- partner action tracking; and
- audience-specific AI task assistance.

Only advance when operational performance and controls have been proven in earlier waves.

## 14.8 Roadmap sequencing rationale

Campus Family is a comparatively contained extension of Campus Living and can validate the relationship/entitlement foundation. Campus Crew has strong operating value but more complex vendor, access and AP dependencies. Staff Mode reuses the Campus Living context but requires sensitive incident controls. Campus Leasing expands the funnel and requires good availability/pricing/CRM integration. Campus Connect has significant strategic value but depends on agreement-specific governance and partner sponsorship.

The order should be adjusted based on which executive sponsor is available, which source systems can be integrated and which properties can support a controlled pilot.

---

# 15. Pilot Selection and Validation Plan

## 15.1 Pilot principles

- Choose one audience and one high-value workflow per pilot.
- Use properties with a clear business owner and operational capacity.
- Establish baseline performance before launch.
- Avoid launching a portal without a response team behind it.
- Test the complete journey, including exception and revocation paths.
- Measure security and privacy outcomes as rigorously as adoption.

## 15.2 Suggested pilot candidates

| Audience | Candidate pilot | Why it is useful |
|---|---|---|
| Family | Guarantor invitation, document checklist and payment handoff | Tests identity/relationship resolution and reduces repetitive family calls |
| Vendor | One maintenance trade at a small group of properties | Tests assignment, field evidence and vendor scope isolation before August turn scale |
| University | One P3 partner with a narrow aggregate scorecard | Tests agreement-based reporting without exposing resident records |
| Prospect | One property with reliable availability, pricing and tour scheduling data | Tests lead-to-tour-to-application handoff |
| Student staff | One property/term with CA event and shift checklist | Tests role separation and staff task utility |

## 15.3 Research before pilot

Conduct structured interviews with:
- residents and recent move-ins;
- parents/guarantors with different legal/financial roles;
- property managers and leasing staff;
- maintenance supervisors;
- vendor dispatchers and technicians;
- turn supervisors and crew leads;
- CAs/RAs and their supervisors;
- university housing/P3 stakeholders; and
- IT, Entrata integration, security, privacy and legal owners.

Validate whether each proposed workflow solves a real problem, how often it occurs, what current process exists, what system owns the record, who has authority and what failure looks like.

## 15.4 Pilot KPI framework

Every pilot should have five scorecard categories:

1. **Adoption:** invited, activated, weekly active, task starts/completions.
2. **Experience:** completion time, effort, satisfaction, abandonment and support contact.
3. **Operations:** cycle time, manual steps, rework, SLA and workload.
4. **Data/integration:** accuracy, freshness, failure, reconciliation and exception rate.
5. **Trust/control:** authorization errors, access revocation, privacy incidents, audit completeness and AI quality.

No pilot should be declared successful based on sign-ups or app opens alone.

---

# 16. Product and UX Requirements by Audience

## 16.1 Navigation and home-screen philosophy

Each app should answer the user's immediate question:

- **Campus Insights:** What changed, why does it matter, what should I decide or do?
- **Campus Living Resident:** What do I need today, and how do I get help?
- **Family View:** What am I responsible for, what is due, and what do I need to know?
- **Staff Mode:** What is my shift, what needs action, and who do I contact?
- **Campus Leasing:** Is this property right for me, is the information current, and how do I tour/apply?
- **Campus Crew:** What jobs are assigned, how do I complete them, and what evidence is required?
- **Campus Connect:** What is our partnership status, what is due and what evidence is available?

## 16.2 Notification taxonomy

Create shared notification infrastructure with categories:
- safety/emergency (strictly governed);
- service status and maintenance;
- financial/document obligations;
- move-in/move-out;
- staff shifts/tasks;
- vendor assignments/access;
- tours/application milestones;
- university partnership obligations; and
- optional community/promotional content.

Different audiences receive different categories. A parent should not receive resident social notifications. A vendor should not receive lease reminders. A university partner should not receive resident-level push notifications unless a separately approved use case exists.

## 16.3 Accessibility and device strategy

All experiences should be responsive and accessible. QR-first should not mean QR-only. Provide manual URLs, accessible navigation, support alternatives and low-bandwidth behavior. Vendor and student-staff interfaces should be optimized for field conditions: one-handed operation, clear buttons, camera upload, readable status, and offline-tolerant drafts where safe.

---

# 17. Organizational Ownership and Operating Model

## 17.1 Proposed ownership

| Capability | Accountable owner | Contributing roles |
|---|---|---|
| Campus Living resident experience | Product / Resident Experience | Operations, property teams, resident research, UX |
| Family/guarantor | Product + Finance/Leasing process owner | Legal, PMS integration, support |
| Campus Crew | Operations / Facilities | Procurement, AP, IT, vendors, property teams |
| Campus Staff Mode | Operations / Resident Life | HR/Legal, property managers, student staff supervisors |
| Campus Leasing | Leasing / Revenue | Marketing, IT, CRM/PMS owner, property teams |
| Campus Connect | University Partnerships / P3 | Legal, operations, analytics, IT, partner representatives |
| Identity and authorization | IT/Security | Product, HR, Legal, data owners |
| Integrations and canonical data | IT/Data | Entrata owner, vendor owners, product teams |
| Mycroft/InsightCharts/Winston | Campus Insights Product | Data, operations, AI governance, security |

The exact titles and formal reporting lines should be confirmed internally. The intent is to assign business ownership, not just technical ownership.

## 17.2 External user support

External audiences require distinct support playbooks:
- parent identity/permission problems;
- vendor onboarding, assignment and access issues;
- university login and report visibility;
- prospect availability, tour and application questions; and
- student staff role activation and incident handoff.

Support teams must be able to see enough context to resolve the issue without receiving unrestricted access to the underlying data.

## 17.3 Access review cadence

Suggested default review cadence, subject to policy:
- employees: enterprise lifecycle and periodic role/scope review;
- guarantors: relationship and lease-status events plus periodic reconciliation;
- vendors: contract/compliance review and assignment-driven access expiry;
- university partners: agreement-based access review at least on a defined schedule and upon role changes;
- prospects: automated expiry/retention based on approved lead policy;
- student staff: start/end-of-term and supervisor-driven changes.

---

# 18. Business Value and Investment Case

## 18.1 Sources of value

**Resident experience**
- less confusion and fewer repeat contacts;
- more transparent service and move-in journeys;
- clearer financial/document responsibilities for guarantors;
- more useful daily community interactions.

**Operating leverage**
- less manual vendor dispatch and follow-up;
- stronger evidence and lower rework;
- better turn visibility and capacity planning;
- reduced duplicate communication and reconciliation.

**Revenue and occupancy**
- improved prospect response and tour conversion;
- more complete renewal journey;
- referral and cross-property mobility;
- retention through better service recovery.

**Asset and risk management**
- faster detection of property issues;
- better vendor performance data;
- improved access accountability;
- stronger evidence for capital and maintenance decisions.

**University relationships**
- more consistent partner reporting;
- clearer obligation ownership;
- improved P3 transparency;
- more compelling resident and operations experience.

## 18.2 Example value equations

**Reduced vendor coordination effort**

`Jobs per year × minutes saved per job ÷ 60 × fully loaded coordinator hourly cost`

**Reduced vendor rework**

`Avoided repeat jobs × average repeat-job cost`

**Turn productivity**

`Avoided overtime + avoided rework + measurable reduction in days vacant between leases`

**Leasing funnel improvement**

`Incremental qualified applications × conversion rate × expected contribution per signed lease`

**Renewal contribution**

`Incremental retained beds × expected contribution per occupied bed`, adjusted for concessions and attribution.

**Administrative time released**

`Avoided calls/emails/manual status checks × average handling time × fully loaded labor cost`

These are calculation structures, not ROI claims. Use actual property and vendor baselines, and avoid double-counting time savings and financial benefits.

## 18.3 Cost categories

Include:
- product/UX and frontend development;
- identity, consent and authorization services;
- backend/domain/API development;
- integration and vendor API fees;
- access-control hardware/vendor costs;
- document/media storage and retention;
- messaging and email/SMS fees;
- AI inference and evaluation;
- security testing and monitoring;
- vendor onboarding and support;
- university agreement and data-governance effort; and
- ongoing property training and change management.

A shared codebase reduces duplicated engineering, but it does not eliminate the cost of separate security policies, data contracts, support processes and audience-specific UX.

---

# 19. Key Decisions Required

Before committing to build, leadership and system owners should resolve:

1. Do we agree that Campus Living should host Family View and Student Staff Mode, while Campus Leasing, Campus Crew and Campus Connect use separate app shells?
2. Which identity provider and external-account lifecycle should be used?
3. Can Entrata supply the necessary guarantor, lease, resident, application, availability and work-order fields under the existing agreement?
4. Which payment, e-signature, insurance and AP providers are authoritative?
5. Which access-control systems support scoped, expiring credentials and reliable audit events?
6. Which vendor cohorts and properties are suitable for a field-work pilot?
7. Which CA/RA responsibilities are appropriate for a digital staff workflow, and which must remain with professional staff?
8. Which university agreements permit which aggregate data products and reporting workflows?
9. What is the approved policy for prospect self-guided tours and identity verification?
10. Which resident data may be shared with a parent/guarantor, and what source establishes that right?
11. What retention, consent, notice and deletion rules apply to each audience?
12. Who owns the business process and support queue for each extension?

---

# 20. Final Recommendation

The constituent expansion is a meaningful next step for the Campus ecosystem. It extends the value of the existing products without requiring Campus Apartments to replace the core systems that already manage leases, payments, work orders and university records.

The recommended direction is:

- Keep **Campus Insights** as the employee and leadership intelligence platform.
- Keep **Campus Living** as the resident product, and add **Family View** and **Staff Mode** as distinct, permissioned workspaces.
- Create **Campus Leasing** as a public-first prospect funnel with a clean handoff to resident onboarding.
- Create **Campus Crew** as a focused vendor field-execution portal, integrated to work orders, access control and AP.
- Create **Campus Connect** as a curated university/P3 partner workspace powered by approved Campus Insights data products.
- Build a shared codebase, design system, identity/relationship model, integration framework and event backbone—but maintain separate app shells, session audiences and authorization boundaries.

The biggest architectural investment is not the extra screens. It is the **constituent identity and relationship model** that makes every interaction safe, scoped and traceable. Once that foundation exists, the product team can add audience-specific workflows without creating a new application architecture for every constituent group.

The most compelling long-term story is a connected lifecycle:

**Campus Leasing attracts and converts. Campus Living supports the resident. Campus Family supports the financial and logistical relationship. Campus Crew executes the work. Campus Staff supports the community. Campus Connect strengthens university partnerships. Campus Insights learns from the entire operation and helps Campus Apartments improve it.**

> **One Campus ecosystem. Distinct experiences for every constituent. Shared intelligence, trusted data and accountable action across the entire student-housing lifecycle.**

---

# Appendix A — Proposed Product Naming and Positioning

| Name | Audience | Short positioning | Candidate hook |
|---|---|---|---|
| Campus Insights | Employees / Leadership | Analytics, workflows and portfolio control | See More. Understand More. Do More. |
| Campus Living | Residents | Daily convenience, service and community | Tap. Solve. Relax. |
| Campus Family | Parents / Guarantors | Financial tasks and move-in reassurance | Stay Informed. Support Easily. |
| Campus Living Staff Mode | CAs / RAs / Student Ambassadors | Shift tasks and community operations | Support the Community. Stay Connected. |
| Campus Leasing | Prospects / Applicants / Touring Families | Availability, tours and application handoff | Explore. Match. Tour. Apply. |
| Campus Crew | Vendors / Contractors / Turn Crews | Field dispatch, access and verification | Arrive. Complete. Verify. |
| Campus Connect | University / P3 Partners | Partnership coordination and reporting | Connect the Community. Demonstrate the Partnership. |

“Campus Partners” is not recommended as a product name because it could refer ambiguously to vendors, universities or other institutional partners. Campus Crew and Campus Connect are more distinct.

# Appendix B — Illustrative Permission Matrix

This is a conceptual starting point. Final permissions must be designed with data owners, Legal, IT/Security and operational process owners.

| Data / action | Resident | Family / Guarantor | Vendor / Crew | University Partner | Prospect | CA / RA | Employee |
|---|---|---|---|---|---|---|---|
| Own resident service request | Own | Only if explicitly shared/authorized | Assigned work scope only | No by default | No | Only assigned staff case/task | Role/scope dependent |
| Lease documents | Own/authorized signer | Only if party/authorized | No | No by default | No | No | Authorized leasing/legal/finance only |
| Payment status | Own | Authorized payer/guarantor scope only | No | Aggregate only if agreed | No | No | Authorized finance/leasing only |
| Resident roster | Own limited context | No by default | No | Aggregate by default | No | Assigned minimum roster if needed | Scope/role dependent |
| Work-order details | Own request/status | No by default | Assigned job only | Aggregate/approved report | No | Assigned task only | Role/scope dependent |
| Door/access credential | Own permitted credential | No by default | Time-bound assigned job | No | Time-bound tour credential if approved | Duty-related approved credential | Authorized property/security roles |
| Vendor rates/invoices | No | No | Own submissions/contract | No by default | No | No | Procurement/AP/authorized roles |
| Partnership agreement | No | No | No | Own agreement scope | No | No | Authorized partnership/legal roles |
| Sensitive incident details | Own submission/status only | No by default | No | No by default | No | Strictly assigned and limited | Need-to-know restricted |
| Internal Mycroft findings | No | No | No | Only approved published aggregate | No | No | Role/scope dependent |

# Appendix C — Minimum Acceptance Criteria for Any New Audience

Every new audience experience should not be approved for production until all of the following are true:

1. The audience and business purpose are explicitly defined.
2. The source of each displayed data field is documented.
3. The identity and relationship are verified through an authoritative source or approved sponsor.
4. Role, resource scope and permitted actions are enforced server-side.
5. Public API contracts use GUIDs; internal BIGINT IDs remain private.
6. The application has an appropriate authentication client/session audience.
7. Invitation, recovery, expiry and revocation are tested.
8. Sensitive fields and documents have access and retention rules.
9. Mutations are idempotent and auditable.
10. Failure, stale data and offline behavior are specified.
11. Human escalation and operational ownership are defined.
12. AI tools and retrieval are constrained to the audience's permissions.
13. The complete user journey is tested with negative/unauthorized cases.
14. Support and incident response playbooks exist.
15. Success measures and a rollback/disable strategy are approved.

# Appendix D — Source and Design Basis

This proposal builds on the following Campus project artefacts and user-provided constituent strategy:

- `CampusLiving_Whats_Next_Strategic_Expansion_Roadmap.md` — seven Campus Living expansion concepts and product boundaries.
- `campus-living-100-features-blueprint.md` — 100 feature concepts across 12 resident lifecycle domains, including the six-wave release proposal and Mycroft/Winston mapping.
- `campus-living-student-experience-strategy.md` — resident PWA strategy, system boundaries, closed-loop service model, pilot and adoption guardrails.
- `CampusInsights_Entrata_Integration_and_Long_Term_Platform_Strategy_US_Only.md` — Entrata system-of-record positioning, integration adapter strategy, local data architecture, AI/data-rights and long-term platform boundaries.
- `CampusInsights_16_Personas_12_Must_Have_Feature_Wins.md` — one shared business information model, role-specific workspaces, scoped permissions, evidence-grounded Mycroft/Winston and backlog traceability.
- `Campus_Apartments_Enterprise_PWA_Technical_Architecture_and_Implementation_Specification.md` — proposed React/TypeScript PWA, C# REST API, SQL Server, JWT/OIDC direction, internal BIGINT/public GUID convention and server-enforced authorization.

The recommendations are strategic design proposals. They do not assert that any particular Campus Apartments agreement, endpoint, access-control platform, university data-sharing arrangement or vendor integration is currently available. Those must be validated in discovery before implementation.
