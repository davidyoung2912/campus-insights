import { http } from '../auth/instance'
import type { LivingRenewalData, LivingRenewalGroupData, RenewalDecisionRequest, AnnouncementsData, BillsData, BoardData, ClubsData, EventsData, NewBillRequest, NewPostRequest, PackingData, ReportPostRequest, RsvpRequest, ChoresData, HouseholdAgreementData, HouseholdData, ProposeAgreementRequest, SaveSharingRequest, AmenitiesData, AmenityBookRequest, BalanceData, GuestsData, NewGuestRequest, NewRequestRequest, PackagesData, RateRequestRequest, RequestNoteRequest, StillNotFixedRequest, PackageIssueRequest, EventInterestsRequest, RequestsData, ConnectRelayShownData, ArrivalData, DeliveryLogData, InspectionData, InspectionSaveRequest, ReadinessActRequest, ReadinessData, Envelope, LivingMeData, NotificationPrefsData, NotificationPrefsRequest, TouchpointDetailData, TouchpointListData, TouchpointRespondRequest, TouchpointSummaryData, MoveOutData, MoveOutCheckRequest, MoveOutBookRequest, ForwardingRequest, MoveOutPulseRequest,
} from './types'

/** Campus Living reads and writes. None takes an identifier: "me" is whoever the token says, resolved on the server. */
export const getLivingMe = (signal?: AbortSignal) => http.get<Envelope<LivingMeData>>('/living/me', { signal })

/** Remembers that the resident has seen the current lease phase (the phase introduction calls it). */
export const markPhaseSeen = () => http.post<Envelope<LivingMeData>>('/living/me/phase-seen')

/** The resident's own record as a CSV the server builds. */
export const downloadMyData = () => http.getBlob('/living/my-data')

/** Demonstration only: moves the demonstration resident to the next lease phase. Answers 404 when the switch is off, 403 for a real resident, 409 in the last phase. */
export const advanceDemoPhase = () => http.post<Envelope<LivingMeData>>('/living/demo/next-phase')

/** The notices, status updates, requests, acknowledgements and pulses the resident has received. `view` is all, needs-you, open or done. */
export const listTouchpoints = (kind: string | undefined, view: string | undefined, signal?: AbortSignal) =>
  http.get<Envelope<TouchpointListData>>('/living/touchpoints', { query: { kind, view }, signal })

/** How many things wait on the resident and how many are unopened (the bell and Home). */
export const getTouchpointSummary = (signal?: AbortSignal) => http.get<Envelope<TouchpointSummaryData>>('/living/touchpoints/summary', { signal })

/** One touchpoint with its events and, for an acknowledgement, the exact wording and version. The id is the touchpoint's public id. */
export const getTouchpoint = (id: string, signal?: AbortSignal) => http.get<Envelope<TouchpointDetailData>>(`/living/touchpoints/${id}`, { signal })

/** One resident action on a touchpoint: SEE, ACKNOWLEDGE, DISPUTE, COMPLETE, DECLINE, EXTEND, ANSWER, SKIP or DISMISS. */
export const respondToTouchpoint = (id: string, body: TouchpointRespondRequest) => http.post<Envelope<TouchpointDetailData>>(`/living/touchpoints/${id}/respond`, body)

export const getNotificationPrefs = (signal?: AbortSignal) => http.get<Envelope<NotificationPrefsData>>('/living/notification-preferences', { signal })

export const saveNotificationPrefs = (body: NotificationPrefsRequest) => http.put<Envelope<NotificationPrefsData>>('/living/notification-preferences', body)

/** What would have been sent under the resident's current choices. Nothing is sent anywhere. */
export const getDeliveryLog = (signal?: AbortSignal) => http.get<Envelope<DeliveryLogData>>('/living/delivery-log', { signal })

/** The move-in checklist, with progress worked out by the server. */
export const getReadiness = (signal?: AbortSignal) => http.get<Envelope<ReadinessData>>('/living/readiness', { signal })

/** One action on a checklist item (START, COMPLETE, REFERENCE or RESET). The item is named by its catalogue code. */
export const actOnReadiness = (itemCode: string, body: ReadinessActRequest) => http.post<Envelope<ReadinessData>>(`/living/readiness/${encodeURIComponent(itemCode)}/act`, body)

export const getArrival = (signal?: AbortSignal) => http.get<Envelope<ArrivalData>>('/living/arrival', { signal })

/** Books a move-in slot by its public id; a full or past slot answers 409. */
export const bookArrival = (slotId: string) => http.post<Envelope<ArrivalData>>('/living/arrival/booking', { slotId })

export const cancelArrival = () => http.delete<Envelope<ArrivalData>>('/living/arrival/booking')

export const getInspection = (signal?: AbortSignal) => http.get<Envelope<InspectionData>>('/living/inspection', { signal })

export const saveInspectionArea = (areaCode: string, body: InspectionSaveRequest) => http.put<Envelope<InspectionData>>(`/living/inspection/${encodeURIComponent(areaCode)}`, body)

export const submitInspection = () => http.post<Envelope<InspectionData>>('/living/inspection/submit')

/** Resource and calendar links and relayed emergency notices that Campus Connect shares for the resident's own property. No identifier: the property comes from the token. */
export const getLivingConnect = (signal?: AbortSignal) => http.get<Envelope<ConnectRelayShownData>>('/living/connect', { signal })

/** The daily routine (CL9). Rows are addressed by public id; "me" is the token. */
export const getBalance = (signal?: AbortSignal) => http.get<Envelope<BalanceData>>('/living/balance', { signal })
export const getRequests = (signal?: AbortSignal) => http.get<Envelope<RequestsData>>('/living/requests', { signal })
export const addRequest = (body: NewRequestRequest) => http.post<Envelope<RequestsData>>('/living/requests', body)
export const advanceRequest = (id: string) => http.post<Envelope<RequestsData>>(`/living/requests/${id}/advance`)
export const rateRequest = (id: string, body: RateRequestRequest) => http.post<Envelope<RequestsData>>(`/living/requests/${id}/rate`, body)
export const addRequestNote = (id: string, body: RequestNoteRequest) => http.post<Envelope<RequestsData>>(`/living/requests/${id}/notes`, body)
export const reportStillNotFixed = (id: string, body: StillNotFixedRequest) => http.post<Envelope<RequestsData>>(`/living/requests/${id}/still-not-fixed`, body)
export const reportPackageIssue = (id: string, body: PackageIssueRequest) => http.post<Envelope<PackagesData>>(`/living/packages/${id}/issue`, body)
export const joinAmenityWaitlist = (body: AmenityBookRequest) => http.post<Envelope<AmenitiesData>>('/living/amenities/waitlist', body)
export const leaveAmenityWaitlist = (id: string) => http.delete<Envelope<AmenitiesData>>(`/living/amenities/waitlist/${id}`)
export const setEventInterests = (body: EventInterestsRequest) => http.put<Envelope<EventsData>>('/living/community/interests', body)
export const getPackages = (signal?: AbortSignal) => http.get<Envelope<PackagesData>>('/living/packages', { signal })
export const collectPackage = (id: string) => http.post<Envelope<PackagesData>>(`/living/packages/${id}/collect`)
export const getGuests = (signal?: AbortSignal) => http.get<Envelope<GuestsData>>('/living/guests', { signal })
export const addGuest = (body: NewGuestRequest) => http.post<Envelope<GuestsData>>('/living/guests', body)
export const cancelGuest = (id: string) => http.delete<Envelope<GuestsData>>(`/living/guests/${id}`)
export const getAmenities = (signal?: AbortSignal) => http.get<Envelope<AmenitiesData>>('/living/amenities', { signal })
export const bookAmenity = (body: AmenityBookRequest) => http.post<Envelope<AmenitiesData>>('/living/amenities/bookings', body)
export const cancelAmenityBooking = (id: string) => http.delete<Envelope<AmenitiesData>>(`/living/amenities/bookings/${id}`)

/** The household (CL10): introductions, the agreement and chores. "Me" is the token; a chore is addressed by its fixed code. */
export const getHousehold = (signal?: AbortSignal) => http.get<Envelope<HouseholdData>>('/living/household', { signal })
export const saveSharing = (body: SaveSharingRequest) => http.put<Envelope<HouseholdData>>('/living/household/me', body)
export const getAgreement = (signal?: AbortSignal) => http.get<Envelope<HouseholdAgreementData>>('/living/household/agreement', { signal })
export const proposeAgreement = (body: ProposeAgreementRequest) => http.post<Envelope<HouseholdAgreementData>>('/living/household/agreement', body)
export const confirmAgreement = () => http.post<Envelope<HouseholdAgreementData>>('/living/household/agreement/confirm')
export const demoConfirmAgreement = () => http.post<Envelope<HouseholdAgreementData>>('/living/household/agreement/demo-confirm')

/** Community life (CL10b). Events, posts, clubs and bills are addressed by public id; a packing item by its fixed code. */
export const getEvents = (signal?: AbortSignal) => http.get<Envelope<EventsData>>('/living/community/events', { signal })
export const rsvpEvent = (v: { id: string; body: RsvpRequest }) => http.post<Envelope<EventsData>>(`/living/community/events/${v.id}/rsvp`, v.body)
export const cancelRsvp = (id: string) => http.delete<Envelope<EventsData>>(`/living/community/events/${id}/rsvp`)
export const getAnnouncements = (signal?: AbortSignal) => http.get<Envelope<AnnouncementsData>>('/living/community/announcements', { signal })
export const getBoard = (signal?: AbortSignal) => http.get<Envelope<BoardData>>('/living/community/board', { signal })
export const addPost = (body: NewPostRequest) => http.post<Envelope<BoardData>>('/living/community/board', body)
export const resolvePost = (id: string) => http.post<Envelope<BoardData>>(`/living/community/board/${id}/resolve`)
export const reportPost = (v: { id: string; body: ReportPostRequest }) => http.post<Envelope<BoardData>>(`/living/community/board/${v.id}/report`, v.body)
export const demoApprovePost = (id: string) => http.post<Envelope<BoardData>>(`/living/community/board/${id}/demo-approve`)
export const getClubs = (signal?: AbortSignal) => http.get<Envelope<ClubsData>>('/living/community/clubs', { signal })
export const joinClub = (id: string) => http.post<Envelope<ClubsData>>(`/living/community/clubs/${id}/join`)
export const leaveClub = (id: string) => http.delete<Envelope<ClubsData>>(`/living/community/clubs/${id}/join`)
export const getPacking = (signal?: AbortSignal) => http.get<Envelope<PackingData>>('/living/household/packing', { signal })
export const claimPackingItem = (code: string) => http.post<Envelope<PackingData>>(`/living/household/packing/${code}/claim`)
export const releasePackingItem = (code: string) => http.delete<Envelope<PackingData>>(`/living/household/packing/${code}/claim`)
export const getBills = (signal?: AbortSignal) => http.get<Envelope<BillsData>>('/living/household/bills', { signal })
export const addBill = (body: NewBillRequest) => http.post<Envelope<BillsData>>('/living/household/bills', body)
export const deleteBill = (id: string) => http.delete<Envelope<BillsData>>(`/living/household/bills/${id}`)
export const getChores = (signal?: AbortSignal) => http.get<Envelope<ChoresData>>('/living/household/chores', { signal })
export const markChoreDone = (code: string) => http.post<Envelope<ChoresData>>(`/living/household/chores/${code}/done`)
export const getRenewalOffer = (signal?: AbortSignal) => http.get<Envelope<LivingRenewalData>>('/living/renewal/offer', { signal })
export const decideRenewal = (body: RenewalDecisionRequest) => http.post<Envelope<LivingRenewalData>>('/living/renewal/decision', body)
export const getRenewalGroup = (signal?: AbortSignal) => http.get<Envelope<LivingRenewalGroupData>>('/living/renewal/group', { signal })
export const getMoveOut = (signal?: AbortSignal) => http.get<Envelope<MoveOutData>>('/living/move-out', { signal })
export const setMoveOutCheck = (code: string, body: MoveOutCheckRequest) => http.put<Envelope<MoveOutData>>(`/living/move-out/checks/${code}`, body)
export const bookMoveOut = (kind: string, body: MoveOutBookRequest) => http.put<Envelope<MoveOutData>>(`/living/move-out/bookings/${kind}`, body)
export const setForwardingAddress = (body: ForwardingRequest) => http.put<Envelope<MoveOutData>>('/living/move-out/forwarding', body)
export const answerMoveOutPulse = (body: MoveOutPulseRequest) => http.post<Envelope<MoveOutData>>('/living/move-out/pulse', body)
export const advanceMoveOutDemo = () => http.post<Envelope<MoveOutData>>('/living/move-out/demo-advance')
