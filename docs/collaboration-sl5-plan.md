# SL5: simulated Slack Connect for one vendor and one university

Parent plan: `docs/collaboration-requirements-plan.md` (sections 6.3, 6.8; section 9, row SL5; SLK-040 to 043). Builds on `docs/collaboration-c9-plan.md` (publishing outward) and the SL plans. This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| SL5a | Pure rules and tests: a share and its approval, the shared-channel card, internal routing never picks a shared channel | built (C# not run) |
| SL5b | Schema and seed 109 | built (SQL not run); `db:check` passes |
| SL5c | Store, service, endpoints, publish and withdraw hooks, isolation guards | built (not compiled); `api:check` passes |
| SL5d | Screens, OpenAPI, API reference, data classification, About figures, Winston entry, code map | built; test, lint, tsc and build pass; not seen in a browser |

## Summary

One vendor company and one university partner each get a shared channel. It is off until a second person approves it, with a named organisation, owner, end date and data scope. Only what staff publish outward (C9) goes to it. The other organisation sees that channel and nothing else, and Campus Crew and Campus Connect work the same without it.

## What the code does today

- Bindings have an `AllowExternal` column that nothing reads (`db/01-schema.sql`, `comm.SlackChannelBinding`). Routing (`Domain/SlackRules.cs` `Choose`) and Share to Slack (`Data/SlackShareStore.cs`) look at every binding.
- Publications are the one outward path (`Services/PublicationService.cs`); publishing sends no notice to anyone.
- The pretend workspace has one organisation: members are staff accounts (`db/slack-sim.sql`).
- Only linked, active staff can act (`Services/Slack/SlackPeople.cs`), so an outside member can do nothing already.

## Proposals

- **A share is a record** (`comm.SlackExternalShare`): organisation, channel, outside workspace, data scope, end date, who asked, who decided, who revoked. A platform administrator proposes; a different person with `COMMS.EXTERNAL_APPROVE` (legal) approves. Nothing posts before that.
- **Data scope:** `NOTICE` (there is an update, a reference, a reply-by date and a link to their portal) or `TEXT` (also the published words). The default is `NOTICE`.
- **Only publications post.** The publish preview says whether and how it will also appear in the shared channel. Withdrawing rewrites the card without its text, or cancels it if not yet sent.
- **Shared channels are apart.** Internal routing, Share to Slack, daily summaries and announcements never pick one; it takes no actions, answers no `/campus` command and unfurls no link; the generic channel switch cannot turn one on.
- **Ending:** revoke (either the administrator or an approver), the end date, or the organisation no longer active. Waiting cards are cancelled and the channel is turned off.
- **Seen from outside:** a person with `COMMS.SIMULATE` can view the workspace as the other organisation, filtered by the server to its shared channel.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and the security review.

## Risks

- With `TEXT` scope, what a person types in a publication leaves for another organisation's Slack. The guards are the preview, the existing block on contacts and links, the length limit and the approval of the scope.
- Real Slack Connect behaves differently between organisations; this is untested against Slack.

## Open decisions

None blocking. Starting values (untuned): a share lasts at most 365 days.

## Changed from the plan

- Outside members have no Campus One account link: a shared channel takes no action, so none is needed.
- No second workspace was built in `slacksim`: the outside organisation is the one named on the share, and "See the workspace as" shows it only its channel. So `slack-sim.sql` is unchanged.
- Shares are managed on their own page, Me, Slack, Shared channels, so an approver who is not an administrator can reach it.
- A shared channel is visible in the pretend workspace to an administrator and to whoever asked for or approved it.
- A message shortcut still works on a message in a shared channel: it brings one message in, chosen by a staff member; nothing goes out.

## Security review (for you)

1. Publishing with a `TEXT` share sends the words to the outside organisation: is the preview line clear enough?
2. A card being sent at the very moment its publication is withdrawn could keep its words; withdraw again is not offered.
3. Anyone with `ADMIN.ACCESS` can ask and anyone with `COMMS.EXTERNAL_APPROVE` (Legal and Risk) can approve.

## Run list

1. `db/reset-db.ps1` (or, on a kept database: `01-schema.sql`, then `seed/109-sl5-connect.sql`, `02-verify.sql`, `slack-sim.sql`, `03-roles.sql`).
2. In `server/`: `dotnet build`, then `dotnet test`.
3. Look: as `demo.legal`, Me, Slack, Shared channels, approve the university one; publish to the crew job and the package from Work, Shared outside; as `demo.dataadmin`, Slack, "See the workspace as".
