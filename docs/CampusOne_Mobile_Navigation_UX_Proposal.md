# Campus One — Mobile Navigation UX Proposal
## Reworking Dense Desktop Navigation for Phone Experiences

**Product family:** Campus One  
**Application shown:** Campus Insights  
**Scope:** Mobile navigation patterns for the Campus One application suite  
**Purpose:** Define practical approaches for adapting dense desktop navigation to phone-sized screens without sacrificing discoverability or access to the full application sitemap.

---

# 1. The Problem

The current navigation works well on desktop and iPad because there is enough horizontal room to show many page choices across multiple rows. On a phone, the same navigation becomes overwhelming.

The screenshot illustrates a desktop-oriented navigation grid in which almost every page has equal visual weight, its own icon and label. This works when users can scan a broad surface, but on a phone it:
- consumes a large amount of vertical space;
- overwhelms users with too many equally prominent choices;
- pushes actual page content further down;
- makes it difficult to understand which choices are primary and which are secondary; and
- will become harder to use as more pages are added.

The solution should not be to squeeze the desktop layout into a smaller space. **The mobile experience should use a different navigation model.**

The recommended direction is progressive disclosure: show a small number of meaningful choices initially, then reveal the detailed page choices when the user needs them.

---

# 2. Recommended Approach — Compact Header with Grouped Navigation

## 2.1 Recommendation

Replace the large phone navigation grid with a compact header. The header should retain the Campus Insights identity and sign-in action, while moving the full navigation behind one clear entry point such as **Explore Campus Insights** or a menu icon.

When tapped, the menu opens a full-height navigation sheet or slide-out panel containing grouped destinations.

This preserves access to every page without requiring every page link to remain permanently visible.

## 2.2 Compact mobile header

An example structure:

```text
+--------------------------------------+
| [Campus logo] Campus Insights        |
|              The Insights Engine     |
|                         [Sign in]    |
+--------------------------------------+
| Explore Campus Insights         [☰] |
+--------------------------------------+
|                                      |
|             Page content             |
|                                      |
+--------------------------------------+
```

The header should be compact enough that the user reaches page content quickly. The current page title may appear below the header or as a subtle current-page indicator.

## 2.3 Grouped navigation sheet

When the user taps Explore or the menu icon, open a scrollable navigation panel.

A recommended grouping based on the current Campus Insights navigation is:

### Discover
- Overview
- Campus One
- Story
- What's Next

### Products
- Products
- Mycroft
- Charts
- Winston

### Platform & Capabilities
- Tools
- Teamwork
- Roles
- Ecosystem
- Value
- Try It

### Technical Resources
- Architecture
- Intelligence
- Entrata
- Trust
- Security
- Status

The exact grouping should reflect the actual information architecture and may be adjusted as the sitemap evolves. The key idea is that related pages are presented together rather than as a flat list of unrelated choices.

## 2.4 Navigation sheet design details

The panel should include:
- **A clear title:** for example, "Explore Campus Insights."
- **Search:** a field such as "Find a page or topic..." near the top.
- **Grouped sections:** headings with simple, recognizable icons.
- **Compact destination cards or rows:** clear text labels and optional supporting descriptions.
- **Current-page state:** a visible highlight on the active page.
- **Collapsible secondary groups:** Technical Resources should be collapsed by default for general visitors.
- **Independent scrolling:** the panel scrolls without moving the underlying page.
- **Automatic close:** selecting a destination closes the panel and navigates to the page.
- **Accessible interaction:** keyboard operation, screen-reader labels, focus management and a clear close button.

The navigation sheet should feel like an organized index, not another dashboard.

## 2.5 Benefits

- The page content is no longer competing with 18 or more navigation buttons.
- Users can understand the site's hierarchy.
- Technical content remains accessible but does not dominate the general visitor experience.
- New pages can be added without making the phone header increasingly crowded.
- Search provides a fast route for users who already know what they are looking for.
- The desktop navigation can remain largely unchanged.

---

# 3. Alternative Approach — Four Primary Navigation Categories

A second option is to retain a small navigation row directly beneath the header, but reduce it to four broad categories.

Suggested categories:
1. **Discover**
2. **Products**
3. **Platform**
4. **Technical**

Tapping a category changes the destinations shown below it.

For example:

```text
+--------------------------------------+
| Campus Insights                      |
+--------------------------------------+
| Discover | Products | Platform | Tech|
+--------------------------------------+
|                                      |
| Discover                             |
|                                      |
| Overview                         >  |
| Campus One                       >  |
| Story                            >  |
| What's Next                      >  |
|                                      |
+--------------------------------------+
|              Page content            |
+--------------------------------------+
```

## 3.1 Benefits

- Users can see that the site has several distinct areas.
- The detailed choices are revealed only after selecting a category.
- It is faster to browse than opening a full menu in some circumstances.
- The four categories provide a stable top-level structure even as pages are added.

## 3.2 Trade-offs

- The permanent category row still consumes vertical space.
- Four labels may be difficult to fit comfortably on smaller phones, depending on type size and localization.
- It is less suited to pages where users need to focus immediately on content rather than browse.

This approach is best for public-facing product or story pages where browsing is itself a primary activity. It is less attractive as a universal navigation pattern across all signed-in applications.

---

# 4. Alternative Approach — Bottom Navigation Bar

For a signed-in mobile application, consider a fixed bottom navigation bar with a small number of high-frequency destinations.

Example:

```text
+--------------------------------------+
|                                      |
|             Page content             |
|                                      |
+--------------------------------------+
|   Home     Insights    Products  More |
|    ⌂          ◉           ◈      ☰   |
+--------------------------------------+
```

Suggested destinations for Campus Insights:
- **Home:** role-specific overview and current priorities.
- **Insights:** Mycroft findings and important business information.
- **Products:** product areas and analytical tools.
- **More:** opens the grouped navigation sheet for less-frequent destinations.

## 4.1 Benefits

- Familiar mobile-app interaction pattern.
- Keeps frequent destinations readily available.
- Reduces the need to reopen a large navigation menu for common tasks.
- The More option preserves access to the full sitemap.

## 4.2 Trade-offs

- Bottom navigation permanently occupies screen space.
- It is most useful when the application has a small number of truly high-frequency areas.
- It should not be forced onto marketing/story pages where users are primarily reading and exploring.

This pattern is better suited to the operational, signed-in Campus Insights workspace than to the public product overview.

---

# 5. Recommended Navigation Strategy Across Campus One

The Campus One applications serve different audiences and different jobs. Their phone navigation should reflect those jobs, not expose the entire application sitemap to every user.

| Environment | Recommended phone navigation | Reason |
|---|---|---|
| Campus Insights public/product pages | Compact header + grouped navigation sheet | Many explanatory pages, but users should reach content quickly |
| Campus Insights signed-in workspace | Bottom navigation for frequent destinations + More menu | Operational users repeatedly move among a small number of key work areas |
| Campus Living | Resident-first navigation with a few primary destinations | Residents need common tasks, services and community features—not an enterprise sitemap |
| Campus Leasing | Journey-based navigation: Explore, Tours, Application, Account | Prospects need to progress through a leasing journey |
| Campus Family | Tasks, Financials, Move-In, Updates | Parents and guarantors need a small set of clearly scoped tasks |
| Campus Crew | Work Queue, Schedule, Messages, Account | Vendors and turn crews need rapid field execution |
| Campus Connect | Overview, Reports, Obligations, Partner Workspace | University/P3 partners need scoped reporting and collaboration |

The governing principle is:

> Navigation should reflect what the audience is trying to accomplish, not expose the entire application sitemap.

---

# 6. Additional UX Recommendations

## 6.1 Make the current location obvious

Users should always understand where they are.

Use:
- a highlighted current page in the navigation sheet;
- a clear page title in the content area;
- a subtle breadcrumb where page depth makes it useful; and
- consistent section naming between desktop and mobile.

Avoid showing the entire navigation hierarchy persistently just to communicate location.

## 6.2 Preserve the Technical Resources distinction

The existing "For technical readers" section is useful and should be preserved as a collapsible group.

It should be:
- collapsed by default;
- clearly labelled as technical/deeper material;
- searchable from the navigation search field; and
- directly accessible for users who know they need it.

This preserves the separation between general product storytelling and technical detail.

## 6.3 Add navigation search

As the number of pages increases, search becomes more valuable.

The search should:
- search page titles and short descriptions;
- support common terms and aliases;
- show the group or section for each result;
- navigate directly to the selected page; and
- remain usable with a phone keyboard and screen reader.

A search field is particularly useful for infrequent destinations such as Entrata, Architecture or Security.

## 6.4 Use icons as supporting cues, not the primary navigation language

Keep familiar icons where they help recognition, but give text labels priority.

On phones:
- avoid icon-only navigation for secondary destinations;
- use consistent icon meaning across the suite;
- do not invent a unique icon for every page if the distinction is not meaningful; and
- use active-state color and weight sparingly.

Clear labels matter more than decorative icon variety.

## 6.5 Touch target sizing

Use generously sized rows or cards rather than tiny controls. A practical target is approximately **44–48 CSS pixels** for interactive touch targets, with adequate spacing to reduce accidental taps.

## 6.6 Avoid horizontal scrolling as the main solution

A horizontally scrollable row can reduce vertical space, but it does not fix the information-architecture problem:
- users may not realize more choices are hidden off-screen;
- less-visible destinations become harder to discover;
- labels may be truncated; and
- users must remember where an item is located in the row.

Horizontal scrolling can be useful for a small set of related filters or tabs, but it should not be the primary way to expose a large application sitemap.

## 6.7 Keep navigation consistent but audience-aware

The desktop and mobile experiences can share the same navigation definitions, route registry and authorization model. Each application should expose only the subset appropriate to its audience.

For example:
- a visitor exploring Campus Insights should see the product, story and technical pages;
- an employee signed into Campus Insights should see Mycroft, InsightCharts, Winston and their assigned workflows;
- a resident should see services, requests, community and resident account functions;
- a vendor should see assigned work, schedule, completion evidence and account details.

This is a shared navigation system with different audience-specific presentations—not one universal menu.

---

# 7. Implementation Recommendations

## 7.1 Responsive behavior

Keep the existing desktop navigation for large screens where it performs well.

For phone-sized screens:
- hide the dense multi-row navigation grid;
- render the compact header;
- expose the grouped navigation sheet;
- collapse Technical Resources by default;
- keep the active page visually identifiable; and
- make the navigation sheet independently scrollable.

For intermediate tablet widths, use a breakpoint-based layout. Do not assume that every tablet should use the desktop grid; evaluate available width and text wrapping.

## 7.2 Shared navigation metadata

Rather than maintain separate desktop and mobile navigation structures manually, define a common navigation model with fields such as:
- route and public page identifier;
- label;
- short description;
- icon;
- navigation group;
- display order;
- audience/application visibility;
- authentication requirement;
- required permission;
- desktop visibility;
- mobile visibility;
- technical/advanced classification; and
- active-route matching rules.

Desktop and mobile components can render the same model differently.

## 7.3 Authorization

Hiding a navigation item is not security. The backend must continue to enforce access to every page, API and data object.

The navigation model may use permission metadata to decide what to display, but:
- direct URL access must be checked server-side;
- API access must be authorized independently;
- a stale browser menu must not grant access; and
- public GUIDs remain identifiers, not authorization controls.

## 7.4 Accessibility and usability testing

Test on:
- narrow phone widths;
- larger phones;
- landscape orientation;
- tablets;
- keyboard navigation;
- screen readers;
- high text zoom;
- long translated labels; and
- users with limited familiarity with the product.

Measure:
- time to find a destination;
- menu open-to-selection time;
- wrong-page navigation;
- navigation abandonment;
- repeated menu opening;
- search usage and successful search rate; and
- usability feedback.

---

# 8. Final Recommendation

Keep the existing desktop navigation essentially as it is. On phones, replace the large navigation grid with the **compact header and grouped navigation sheet**.

Then introduce a bottom navigation pattern for the actual signed-in operational applications where users repeatedly return to a small number of high-frequency destinations.

The recommended combination is:

1. **Public Campus Insights pages:** compact header + grouped navigation sheet.
2. **Signed-in Campus Insights:** bottom navigation for Home, Insights and Products, with More opening the full grouped navigation.
3. **Other Campus One applications:** simple, audience-specific navigation focused on the tasks that audience performs most often.

This approach makes the phone experience feel intentionally designed for a phone rather than like a desktop website compressed into a smaller viewport.

The overarching design principle is:

> **Keep the full capability available, but do not make every capability compete for attention at the same time.**
