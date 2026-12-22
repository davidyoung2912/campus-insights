# C9: shared work with vendors, universities and owners

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C9; requirements 4.22 EXT-01 to EXT-05 and CNV-12). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C9a | Schema (`app.Publication`, `app.PublicationNote`), pure rules and tests | built; builds and runs |
| C9b | Store, service, staff and owner endpoints; vendor and partner views read publications; vendor waiting limit | built; builds and runs |
| C9c | Seed 108, OpenAPI, API reference, generated types | built; builds and runs |
| C9d | Screens (Work, Shared outside; owner section), Winston entries, About, data classification, code map | built; builds and runs |

## Summary

Staff write outward on purpose: choose who, write, look at it as they will see it, publish. A publication can be withdrawn and both acts are recorded. Vendors and university partners read it where they already read that job or package, and can take more than one turn. Owners get a covering note with a frozen copy of an approved snapshot, acknowledge it and ask questions.

## What the code does today

- Vendor questions: `app.CrewJobMessage` (`db/01-schema.sql:2398`), `Data/CrewJobStore.cs` `AskAsync`, `POST /crew/jobs/{id}/questions`. No staff reply endpoint exists (the one reply is seeded) and no waiting limit.
- Partner comments: `app.ConnectComment` (`db/01-schema.sql:4074`), one staff reply per comment, three waiting per package (`Domain/ConnectRoomRules.cs`).
- Staff see both exchanges read only in the thread panel (`Data/ThreadShared.cs`); `Data/ThreadStore.cs:117` decides which staff see each job or package.
- Owners (`demo.investor`, domain `INVESTOR`) hold a vehicle grant and `INVESTOR.READ`. Snapshots are frozen tables (`Services/FollowThroughService.cs:118`).

## Proposals

- **One outward path.** `app.Publication` holds what staff published: kind (`CREW_JOB`, `CONNECT_PACKAGE`, `OWNER`), target, text, optional reply-by date, who and when, withdrawal, acknowledgement. Nothing is published by default. The existing partner reply stays as it is.
- **Preview** is a server call returning exactly what the audience will read; publish takes the same request.
- **Withdrawn** shows as withdrawn, without the text.
- **More than one turn** (CNV-12): staff publish as often as needed; the vendor may have three questions waiting, as the partner already may.
- **Closed** (EXT-04): no publishing once a job is declined or expired or an agreement's access is not in force. What was said stays readable to whoever can still reach the record.
- **Targets both ways** (EXT-05): Campus replies are due two working days after their message, and they see it when late; a publication may ask for a reply by a date.
- **Owners**: publications to a vehicle, with an approved snapshot the publisher can read copied into the publication, so the owner needs no dashboard permission. Questions and answers are `app.PublicationNote`.
- **Access**: a job or package is asked of `IThreadStore.SubjectAsync`; a vehicle of the publisher's vehicle grant. Owner routes need `INVESTOR.READ` and the `INVESTOR` domain.

## Phases

C9a to C9d, back to back; then stop for the database scripts, `dotnet` and the access review.

## Risks

- This is the step that can leak internal work outward: publications are separate text, never a copy of an internal message, and each audience read is filtered by its own relationship.
- A frozen snapshot can hold more than an owner should see; the preview shows every row before publishing.

## Open decisions

None blocking.

## Starting values (untuned)

Text 1000 characters; title 160; vendor questions waiting 3; Campus reply due after 2 working days; 50 publications listed per target.

## Changed from the plan

- Owners get snapshots only; reports are rerun per reader and already have recipients.
- Removal per retention (EXT-04) is not built: there is no retention job.
- Residents and households keep their request notes (C2); this phase adds nothing for them.
- The staff screen is one page, Work, Shared outside; the thread panel only shows publications, it does not write them.
- Publishing sends no notice to the other side or to staff: waiting replies are listed on the screen.
- A later publication on a package counts as the Campus reply to the partner comments before it.

## Run list

1. `db/reset-db.ps1` (or, on a kept database: `01-schema.sql`, then `seed/108-c9-shared.sql`, `02-verify.sql`, `03-roles.sql`).
2. In `server/`: `dotnet build`, then `dotnet test`.
3. Access review: as `demo.legal` or a property manager, Work, Shared outside; as a Crew and a Connect sign-in, the job and the evidence room; as `demo.investor`, the Ownership page.
