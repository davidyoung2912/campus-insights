# Campus Apartments Enterprise PWA — Business Information & Analytics Package

**Package ID:** CA-EIP-BIM-PACK-001  
**Version:** 1.0  
**Prepared:** December 6, 2026  
**Status:** Assumption-based product design; not authorized or validated by Campus Apartments.

## Purpose

This package is the next stage in the proposed Student Housing Enterprise Operating Intelligence Platform definition. It establishes the business vocabulary, entity relationships, KPI calculation standards and one coherent synthetic enterprise before physical SQL schema, API and UI architecture are designed.

All company-specific processes, source systems, accounting policies, job responsibilities and data definitions remain assumptions until validated through authorized discovery. All fictional properties, universities, financial figures, users and scenarios are synthetic and must not be represented as Campus Apartments facts.

## Documents

| Sequence | Document | ID | Purpose |
|---|---|---|---|
| 1 | [Business Information Model & Analytical Specification](01_Business_Information_Model_and_Analytical_Specification.md) | CA-EIP-BIM-001 | Enterprise entities, relationships, temporal concepts, fact grains, dimensions, data provenance and persona coverage |
| 2 | [Enterprise KPI & Financial Calculation Dictionary](02_KPI_and_Financial_Calculation_Dictionary.md) | CA-EIP-KPI-001 | Proposed metric definitions, formulas, aggregation rules, caveats, ownership and deterministic tests |
| 3 | [Canonical Synthetic Enterprise & Scenario Catalogue](03_Canonical_Synthetic_Enterprise_and_Scenario_Catalogue.md) | CA-EIP-SYN-001 | Fictional company, 16-property portfolio, 11,000-bed inventory, data-generation rules and engineered demo scenarios |

## Recommended reading order

1. Start with the business information model to understand the business concepts and relationships.
2. Use the KPI dictionary alongside it whenever a measure is discussed.
3. Read the synthetic enterprise document to understand the fictional dataset that will exercise the model.

## Relationship to prior product documents

This package is derived from the earlier product vision and master functional requirements documents:

- Full Product Vision & Enterprise Requirements.
- Master Functional Requirements & Traceability Specification.

The new documents do not replace those baselines. They deepen their business and analytical foundation.

## Important modeling choices

- Property, legal owner, ownership vehicle, management organization and university partner are separate concepts.
- Property/building/unit/room/bed are modeled with flexible inventory grain.
- Lease agreement count, leased-bed allocation, physical occupancy and future-term preleasing are separate measures.
- Contractual rent, scheduled rent, concessions, recognized revenue, receivables and cash collections are separate financial concepts.
- Actual, budget, forecast, underwriting and scenario versions are immutable and distinct.
- Academic, fiscal, calendar and operational event time are explicitly modeled.
- Metrics are calculated in a governed semantic layer and reused by dashboards, reports, exports and AI.
- Synthetic data is generated deterministically and must reconcile to documented control totals.

## What this package is not

It is not a production data dictionary, approved Campus Apartments accounting policy, legal entity register, source-system mapping, official NOI definition, confirmed security policy or physical SQL design. Such details require authorized discovery and owner approval.

## Next development stage

Proceed to **Technical Architecture & Implementation Specifications**, using this package as the business baseline. The next stage should produce:

1. Logical-to-physical SQL Server schema mapping and DDL.
2. Staging, warehouse, semantic, application, audit and operations schemas.
3. Synthetic data generator design and reproducible seed/load scripts.
4. ETL/ELT sequencing, history handling and data-quality controls.
5. SQL semantic views and certified KPI calculation implementations.
6. C#/.NET API service boundaries, endpoint contracts and authorization rules.
7. React/TypeScript PWA application architecture and persona workspace composition.
8. Identity, audit, security, privacy, PWA caching and deployment specifications.
9. Bounded AI tool contracts, cost controls and grounding/evaluation approach.
10. Release roadmap and requirement-linked engineering backlog.

The first implementation vertical slice should center on Property + Academic Term + Bed/Unit Inventory + Leasing + Occupancy + basic Finance, because those shared concepts support the analyst, property manager, regional manager, finance, asset management and executive experiences.
