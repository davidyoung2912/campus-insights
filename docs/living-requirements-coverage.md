# Campus Living: coverage of the 100 features

What the demonstration does for each feature of `docs/campus-living-100-features-blueprint.md`, as of Phase CL13. **Built** means the resident side works end to end on synthetic data, with simulated hand-offs labelled as such. **Partly** means some of it works and the rest is named. **Not built** is a recorded decision. The blueprint's detection and automated-workflow columns are out of scope for Living (Mycroft and Winston wait for a follow-up request), so no feature here claims them.

Built: 17. Partly: 31. Not built: 52. `src/gates/living.test.ts` checks these counts and that each number appears once. Nothing in the .NET or SQL behind CL8 to CL13 has been compiled or run by Claude.

## Pre-arrival and move-in

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 1 | Move-in slot and fast-pass | Partly | Slot booking and a fast-pass code. No QR image and no lobby congestion indicator. |
| 2 | Guided room inspection | Partly | Room-by-room answers with sample photos. No real upload and no automatic defect routing to a repair. |
| 3 | Wi-Fi and door-lock onboarding | Partly | A first-48-hours guide and a keys page; access is simulated. No pairing, PIN or thermostat. |
| 4 | 48-hour settled-in pulse | Built | Move-in pulse page. |
| 5 | Roommate introductions and arrival sync | Partly | Opt-in introductions and a shared packing list. No chat. |
| 6 | Parking and loading-zone pass | Partly | Loading-zone window from the booked slot. No decal or plate entry. |
| 7 | Survival guide and local map | Partly | First 48 hours and building contacts. No map. |
| 8 | Readiness checklist | Built | Checklist with server-worked progress; documents and insurance are simulated hand-offs. |
| 9 | Moving cart and elevator queue | Not built | No cart or elevator record. |
| 10 | Welcome perk passport | Not built | Needs local partners. |

## Maintenance and facilities

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 11 | Visual maintenance triage | Partly | Report a problem with a category and a sample photo. No automatic classification. |
| 12 | Repair tracker and entry window | Built | Stages and an estimated window; progress is a demonstration control. |
| 13 | Quick-fix video guides | Not built | No video content. |
| 14 | Common-area issue reporter | Partly | A repair can be reported from the app. No QR stickers or amenity status. |
| 15 | Laundry availability and timer | Not built | Needs machine telemetry. |
| 16 | Outage broadcasts | Partly | A planned interruption notice staff send from Resident communications. No live restoration times. |
| 17 | Filter and safety visit scheduling | Partly | A filter change notice. No time picking. |
| 18 | Permission to enter and pets | Built | On every repair report. |
| 19 | Pest control opt-in | Partly | A pest visit notice and a pest repair category. No scheduling. |
| 20 | Appliance manual lookup | Not built | No appliance records on the resident side. |

## Smart home, energy and sustainability

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 21 | Thermostat and away mode | Not built | Device integration. |
| 22 | Utility usage nudges | Not built | No resident metering. |
| 23 | Leak and humidity alerts | Not built | Sensor hardware. |
| 24 | Eco-challenge leaderboard | Not built | Needs metering and rewards. |
| 25 | EV charger queue | Not built | Charger hardware. |
| 26 | Lighting and blind presets | Not built | Smart-home hardware. |
| 27 | Recycling and e-waste locator | Not built | Only the move-out drop-off points exist. |

## Mail, packages and access

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 28 | Parcel alert and pickup | Built | Parcel list with a pickup code and a collect-soon flag; push is simulated. |
| 29 | Priority delivery tag | Not built | No front-desk workflow. |
| 30 | Phone door unlock | Not built | Access hardware. |
| 31 | Guest pass | Partly | Time-bound pass with a text code. No QR or door integration. |
| 32 | Lockout recovery | Not built | Needs identity checks and on-call staff. |
| 33 | Delivery drop-off pin | Not built | Access hardware. |
| 34 | Break parcel hold and forwarding | Not built | Not in the data. |
| 35 | Bike and scooter registration | Not built | No rack or registry. |

## Roommates

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 36 | Roommate agreement | Built | Fixed topics and options, confirmed by each roommate. |
| 37 | Quiet-hours ping | Not built | Waits on the anonymity rule (decision D7). |
| 38 | Mediation request | Not built | Waits on the anonymity rule (decision D7). |
| 39 | Chores and shared expenses | Built | Worked-out rota and a bill split that collects nothing. |
| 40 | Compatibility quiz | Not built | No matching. |
| 41 | Guest and common-area calendar | Not built | Not built. |
| 42 | Room transfer request | Partly | Transfer is an answer on the renewal offer. No staff queue or step tracker. |

## Community and amenities

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 43 | Events and RSVP | Built | With dietary needs seen only by their owner. No push. |
| 44 | Study room and amenity booking | Built | Capacity and release after a missed start. |
| 45 | Gym and pool crowd meter | Not built | Sensor data. |
| 46 | Marketplace and furniture swap | Partly | Swap and free posts on the moderated board. No marketplace. |
| 47 | Clubs and study groups | Built | Join and leave, up to a limit. No chat. |
| 48 | Pet registry and map | Not built | Not built. |
| 49 | Perks and discounts wallet | Not built | Needs partners. |
| 50 | Lost and found | Partly | Board categories with a filter; text only. |
| 51 | Photo wall | Not built | No photo upload. |

## Study and wellness

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 52 | Finals quiet mode | Not built | Not built. |
| 53 | Wellness and crisis hub | Not built | Deferred; duty of care (no monitoring claim is made). |
| 54 | Peer tutoring directory | Not built | Not built. |
| 55 | Print queue | Not built | Printer integration. |
| 56 | Career event sign-ups | Partly | Served only by the general events list. |
| 57 | Fitness and therapy-dog bookings | Partly | Served only by the general events list. |
| 58 | Academic calendar reminders | Not built | No university calendar feed. |

## Transit and safety

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 59 | Shuttle tracker | Not built | Location feed. |
| 60 | Safety escort request | Not built | Duty of care; the demonstration has nobody to respond. |
| 61 | Emergency notices | Partly | An emergency notice staff send, and relayed university notices with their source. No web push. |
| 62 | Freeze prep checklist | Built | A freeze-warning acknowledgement with its exact wording. |
| 63 | Safe-walk timer | Not built | Duty of care. |
| 64 | Garage and gate reporter | Not built | Only the general repair report exists. |
| 65 | Visitor parking pay | Not built | No payments. |

## Feedback and reputation

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 66 | Rating after a repair | Partly | Rating with a private follow-up note for low scores. No staff follow-up queue; no public-review prompt (D6). |
| 67 | Mid-semester pulse | Not built | The pulse mechanism exists; this survey does not. |
| 68 | Parent and guarantor pulse | Not built | Not built. |
| 69 | You said, we did feed | Not built | Announcements exist; there is no feed tied to feedback. |
| 70 | Escalate to the manager | Not built | Contacts are listed; there is no escalation channel. |
| 71 | Staff kudos wall | Not built | Not built. |
| 72 | Amenity and Wi-Fi micro-survey | Not built | Not built. |
| 73 | Move-in and event micro-poll | Partly | The settled-in pulse only. |

## Billing

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 74 | Statement explainer | Built | A plain sentence per charge and a simulated payment hand-off. |
| 75 | Rent reminders | Partly | A rent reminder notice. No autopay health; push is simulated. |
| 76 | Financial aid dates | Not built | Not in the data. |
| 77 | Renter insurance | Partly | A reference code only; no upload. |
| 78 | Guarantor ledger view | Partly | Campus Family shows a guarantor's own simulated charges. A resident cannot share their ledger. |
| 79 | Credit-building opt-in | Not built | Needs a reporting partner. |
| 80 | Late-fee waiver check | Not built | Money policy; not built. |

## Renewal and growth

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 81 | Stay or upgrade offer | Built | Offer, early rate, stay, transfer, upgrade or leave. Offers are seeded, untuned. |
| 82 | Household renewal progress | Partly | Shows who has answered. No invitation of a replacement roommate. |
| 83 | Referral rewards | Not built | Needs rewards and money movement. |
| 84 | Lease takeover board | Not built | Needs a legal process. |
| 85 | Early-rate countdown | Built | Countdown and rate dates. No remaining-spots count. |
| 86 | Summer storage and holdover | Not built | Not in the data. |
| 87 | Unit upgrade add-ons | Not built | Not in the data. |
| 88 | Relocation to another property | Not built | Needs a transfer process across properties. |
| 89 | Exit reason pulse | Built | An optional coded reason when leaving. |
| 90 | Ambassador task board | Not built | Needs rewards. |

## Move-out

| # | Feature | Status | What is there |
| --- | --- | --- | --- |
| 91 | Move-out checklist and fees | Built | Self-audit with a price sheet. |
| 92 | Key return and forwarding address | Partly | Booking and a demonstration key return. No photo proof. |
| 93 | Maintenance amnesty window | Not built | Not built. |
| 94 | Move-out slot booking | Partly | Inspection and key-return times. No elevator booking. |
| 95 | Donation and bulk-trash drop-off | Partly | Drop-off points. No tracking. |
| 96 | Itemised deposit with photos | Partly | Each deduction beside the move-in record, confirmed or disputed. No move-out photos. |
| 97 | Turn board handshake | Partly | The turn board lists move-outs and returned keys. No stage changes by itself. |
| 98 | Final utility bill reminders | Built | A final-bill list the resident ticks. |
| 99 | Farewell card | Partly | A farewell page with a check-in. No alumni discount. |
| 100 | Alumni pulse and referral | Partly | The check-in only. No referral invitation. |
