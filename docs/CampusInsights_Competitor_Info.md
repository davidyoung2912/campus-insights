Core Spaces



• Business model. Vertically integrated real estate developer, owner, operator, and investment manager specializing in purpose-built student housing (PBSH) and build-to-rent (BTR) communities.

• Portfolio scale. Manages over 71,700–74,400 student housing beds and $14.1 billion+ in assets under management (AUM), supported by a massive development pipeline exceeding 53,800–54,400 beds as of late 2026.

• Strategic focus. Targets Tier 1, Power 4 university markets with high-density, urban infill "Main and Main" locations (such as its Hub and ōLiv brands). Core differentiates through progressive architectural design, resort-style amenities, and hospitality-driven property management.



Cardinal Group Companies



• Business model. Fully integrated real estate management, investment, construction, consulting, and marketing firm operating across student, conventional multifamily, affordable, and build-to-rent housing.

• Portfolio scale. Oversees over 105,000 student housing beds nationwide (alongside 13,000+ conventional and affordable units) across a mix of owned assets and third-party management contracts.

• Strategic focus. Known for operational centralization and tech-forward leasing. Its CX3 centralized service model pairs AI-driven leasing workflows and self-guided tours with specialized central teams. It also actively develops signature student housing communities under its Heyday brand alongside institutional capital partners.



Greystar Student



• Business model. The specialized collegiate division of Greystar, the world's largest rental housing operator. It acts as a single-source partner offering third-party management, on-campus public-private partnerships (P3), development, construction, and financing.

• Portfolio scale. Manages roughly 104,000 student beds globally across 112+ universities, backed by approximately $19 billion in student housing AUM. Its footprint spans the US, Europe (under the Canvas brand), and Australia (under the Accolade platform).

• Strategic focus. Leverages global institutional capital and deep university relationships to execute complex on-campus P3 developments and large-scale international PBSA expansions.



PeakMade Real Estate



• Business model. Diversified real estate development and property management firm (formerly Peak Campus) focused heavily on third-party management, consulting, and boutique brand creation for student housing, multifamily, and build-to-rent.

• Portfolio scale. Tracks over 140,000 cumulative beds and 286–290+ properties managed across 159 university markets in the US and Canada (including Kingston and Toronto, Ontario).

• Strategic focus. Excels at tailored, property-level branding and rapid lease-ups for third-party developers and institutional owners, emphasizing customized local market execution rather than a single monolithic consumer brand.





Core Spaces



• Core PMS \& BI stack. Runs property operations on Entrata and uses Sisense, Tableau, and Power BI for portfolio-level business intelligence.

• Resident app \& UX. Operates a proprietary Lifestyle mobile app (including branded deployments like Hub on Campus) that integrates directly with Entrata for lease management, rent payments, and maintenance tickets.

• Digital differentiators. Rather than heavy AI automation, Core focuses on sensory and lifestyle tech—embedding SendBird for in-app community chat, curated music streaming, smart-home controls, and proprietary building-wide managed Wi-Fi.



Cardinal Group Companies



• Core PMS \& CX3 ecosystem. Anchored by its proprietary CX3 centralized operations platform, which pulls leasing, marketing, and resident support away from on-site staff into specialized central teams.

• AI \& self-service stack. Partners deeply with EliseAI (LeasingAI and VoiceAI) for 24/7 omnichannel prospect/resident messaging and Aigentless (co-developing a custom student-housing self-guided tour platform). It also utilizes RentDynamics for its custom contact center.

• Resident app \& workflows. Uses standard Entrata/PMS resident portals paired with AI-triaged maintenance systems—allowing residents to upload photos/videos that automatically categorize, prioritize, and dispatch technicians with real-time status updates.



Greystar Student



• Core PMS \& regional split. Uses Entrata across its US portfolio, while relying on StarRez (the dominant university housing platform) for international portfolios like Accolade in Australia and on-campus P3 partnerships.

• Resident apps.

&#x09;• US (Greystar Resident App). Built atop Entrata's ResidentPortal and ResidentPay, offering one-tap payments, Cash App integration, photo-based work orders, digital move-in/out inspections, and automated after-hours call routing.

&#x09;• Europe (Canvas). Pairs a Virtual Resident Experience Platform (for virtual events and on-demand content) with the My Healthy Advantage app for 24/7 student mental health and counseling support.

&#x09;• Property-level white-labeling. Select flagship properties also deploy third-party engagement layers like Flamingo to boost resident app adoption and event participation.



PeakMade Real Estate



• Core PMS \& back-office stack. Standardizes heavily on Entrata Student across its third-party managed portfolio, leveraging Entrata Bill Pay to automate high-volume student security deposit refunds and accounting workflows.

• Resident app \& perks layer. Deploys Entrata's ResidentPortal and Homebody resident experience app. PeakMade differentiates by embedding Amenify directly inside the Homebody app—automatically triggering move-in/renewal gifts from Entrata lifecycle events and giving residents monthly credits for home services, grocery delivery, and local retail cashback.

• Branding flexibility. Because PeakMade manages for diverse third-party owners, its front-end portals are configured to support property-specific branding rather than forcing a single corporate consumer identity.









Even with Entrata, EliseAI, and StarRez connected via APIs, structural integration gaps and resident UX friction create a clear opening for an intelligent PWA layer that unifies cross-system signals without replacing the core system of record.



1\. Integration gaps across Entrata, EliseAI, and StarRez



While incumbent platforms advertise unified data models, operators running multi-vendor stacks encounter distinct operational and analytical blind spots:

• RPC API throttling \& batch latency. Entrata's API relies on RPC protocols with strict per-minute, per-hour, and per-day rate limits, and many third-party connectors (such as smart-access platforms) sync on scheduled, one-way intervals rather than real-time event streams. High-velocity operational spikes—like August turn week—can introduce sync delays between leasing status, unit readiness, and resident credentials.

• Conversational vs. asset-level blindness. AI leasing and maintenance layers like EliseAI excel at front-line SMS/email triage, and Entrata handles ledger transactions, yet conversational sentiment rarely flows back into asset-management underwriting. For example, recurring maintenance complaints on a specific HVAC stack or building wing stay trapped inside work-order text logs instead of automatically flagging capital expenditure (CapEx) risks or renewal churn probabilities.

• Multi-PMS \& P3 university fragmentation. Operators managing both off-campus assets (on Entrata) and on-campus P3 housing (on StarRez) face split schemas for roommate matching, academic-term leasing cycles, and university registrar feeds—requiring heavy custom data warehousing (e.g., Sisense or Power BI) just to get a single portfolio view.

• Strict AI/ML \& PII governance boundaries. Entrata's API security standards prohibit external partners from using derived PMS data for unauthorized AI/ML training and mandate strict data-minimization rules. An intelligence layer must sit cleanly as a read/action orchestration layer rather than ingesting raw ledger databases.



2\. Resident app friction points



White-labeled PMS apps—such as Entrata's ResidentPortal and Homebody—suffer from consistent usability and adoption hurdles documented across student reviews and EliseAI industry research:

• Low native app adoption. Industry data indicates only 11% of renters prefer using a building's native resident app or web portal for maintenance requests, compared to 27% who prefer SMS/text and 23% who prefer email. Students resist downloading yet another native app just to pay rent once a month.

• Authentication loops \& session timeouts. Residents frequently cite clunky login flows, broken redirect links from move-in letters, and constant forced sign-ins on web portals.

• Media upload \& offline failures. Users report frequent app crashes or stalled uploads when attaching photos/videos to maintenance tickets or move-in inspections, particularly when cellular or Wi-Fi signals drop inside concrete stairwells or basements.

• Billing \& third-party add-on confusion. Trustpilot and Better Business Bureau complaints around ResidentPortal and Homebody frequently stem from failed ACH/Plaid payment retries triggering NSF fees and opaque auto-renewing renters-insurance charges inside the portal that students struggle to cancel after move-out.



3\. Strategic positioning \& feature mapping for a complementary PWA



To outperform white-labeled portals and static BI dashboards, a dual-sided PWA ecosystem (Resident-Facing PWA + Enterprise Operating-Intelligence Layer) should map directly against these gaps:



Functional Domain	Incumbent Stack Limitation	Complementary PWA \& Intelligence Advantage

Access \& Onboarding	App Store friction; forced re-logins; broken portal invites.	Zero-install PWA launched via QR code or SMS magic link with persistent Web Push notifications and biometric passkey login.

Maintenance \& Turn	Photo uploads crash on weak basement Wi-Fi; tickets sit unlinked to CapEx.	Offline-first media capture (local queue + background sync) paired with AI vision triage that clusters recurring unit defects into asset-health alerts.

Resident Communication	Fragmented across SMS bots, portal notices, and email blasts.	Unified conversational thread bridging SMS, WhatsApp, and in-app chat—translating informal student messages into structured operational tasks.

Leasing \& Renewals	Static renewal offers sent via email regardless of resident sentiment.	Sentiment-aware renewal triggers—suppressing automated renewal blasts when a resident has an unresolved maintenance ticket or recent payment friction.

Cross-System Intelligence	Entrata/StarRez/EliseAI data sits in separate reporting silos.	Proactive anomaly detection (backend trigger engine) that correlates leasing velocity, work-order backlog, and online reputation signals into ranked daily actions for property and asset managers.







