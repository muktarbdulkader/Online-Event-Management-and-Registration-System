# API Test Checklist (US-01 to US-15)

Base URL: `http://localhost:5121/api`  
All responses use the envelope:
- Success: `{ "success": true, "message": "...", "data": ... }`
- Error: `{ "success": false, "message": "...", "errors": { "field": ["..."] } }`

Include `Authorization: Bearer <token>` on all protected requests.

---

## US-01: Administrator Login
- **Valid login**: `POST /api/auth/login` with `{ "email": "admin@event.com", "password": "Admin@123" }` → **200 OK**, returns JWT with `role: "Administrator"`.
- **Invalid credentials**: `POST /api/auth/login` with wrong password → **401 Unauthorized** (activity log records `"Login failed"`).
- **Suspended account**: Suspend a user as Admin, then `POST /api/auth/login` → **403 Forbidden**, message `"Your account is suspended."`.
- **Non-admin blocked**: Call `GET /api/users` or `GET /api/reports/system` using a Participant or Organizer token → **403 Forbidden**.

## US-02: View and Manage User Accounts (Administrator)
- **List users**: `GET /api/users?search=&role=&status=&page=1&pageSize=20` → **200 OK**, returns `{ items, page, pageSize, totalCount }`.
- **Change status**: `PUT /api/users/{id}/status` with `{ "accountStatus": "Suspended" }` → **200 OK**.
- **Change role**: `PUT /api/users/{id}/role` with `{ "role": "Organizer" }` → **200 OK**.
- **Self-protection**: Admin tries `PUT /api/users/{adminId}/status` with `"Suspended"` or `PUT /api/users/{adminId}/role` → **400 Bad Request**.
- **Unauthorized user**: Participant calls `GET /api/users` → **403 Forbidden**.

## US-03: Review, Approve, or Reject Events (Administrator)
- **Pending list**: `GET /api/admin/events/pending` → **200 OK**.
- **All events list**: `GET /api/admin/events?status=Pending&search=&page=1` → **200 OK**.
- **Approve**: `POST /api/admin/events/{id}/approve` → **200 OK**, status becomes `Approved`, sets `reviewedBy` & `reviewedAt`, notifies organizer (`EventApproved`).
- **Reject**: `POST /api/admin/events/{id}/reject` with `{ "reason": "Venue unavailable." }` → **200 OK**, status becomes `Rejected`, notifies organizer (`EventRejected`).
- **Reject without reason**: `POST /api/admin/events/{id}/reject` with `{ "reason": "" }` → **400 Bad Request**.
- **Invalid transition**: Approve an already `Published` or `Cancelled` event → **409 Conflict**.

## US-04: Manage Event Categories (Administrator)
- **List categories**: `GET /api/categories` (any authenticated user) → **200 OK**.
- **Create category**: `POST /api/categories` with `{ "categoryName": "Hackathon", "description": "Coding competition." }` → **201 Created**.
- **Duplicate name**: `POST /api/categories` with `"Seminar"` → **409 Conflict**.
- **Update category**: `PUT /api/categories/{id}` → **200 OK**.
- **Delete unused category**: `DELETE /api/categories/{unusedId}` → **200 OK**.
- **Delete used category**: `DELETE /api/categories/{usedId}` → **409 Conflict**.

## US-05: System-Wide Reports (Administrator)
- **Full report**: `GET /api/reports/system` → **200 OK** with totals, `registrationsPerMonth`, `eventsPerCategory`.
- **Date range filter**: `GET /api/reports/system?from=2026-01-01&to=2026-12-31` → **200 OK**.
- **Empty period**: `GET /api/reports/system?from=2020-01-01&to=2020-01-31` → **200 OK**, zeros returned and empty-state message.
- **Activity logs**: `GET /api/activity-logs?search=&from=&to=&page=1` → **200 OK**.

## US-06: Organizer Account and Login
- **Register organizer**: `POST /api/auth/register` with `{ "fullName": "Test Organizer", "email": "org2@event.com", "password": "Password@123", "role": "Organizer" }` → **201 Created**.
- **Duplicate email**: Repeat same request → **409 Conflict**.
- **Public admin registration blocked**: `role: "Administrator"` → **400 Bad Request**.
- **Login**: `POST /api/auth/login` → **200 OK**.
- **Profile**: `GET /api/auth/me`, `PUT /api/users/me`, `PUT /api/users/me/password` → **200 OK**.

## US-07: Create and Submit Events for Approval (Organizer)
- **Create valid event**: `POST /api/events` with future `startDateTime`, `registrationDeadline < startDateTime`, `endDateTime > startDateTime`, `capacity > 0` → **201 Created**, status `Pending`.
- **Missing required field**: Omit `title` or `location` → **400 Bad Request**.
- **Past start date**: `startDateTime` in the past → **400 Bad Request** (BR-05).
- **Deadline after start**: `registrationDeadline >= startDateTime` → **400 Bad Request** (BR-06).
- **Non-positive capacity**: `capacity: 0` → **400 Bad Request** (BR-07).

## US-08: Update, Publish, and Cancel Own Events (Organizer)
- **My events**: `GET /api/events/mine` → **200 OK**.
- **Update Pending/Approved**: `PUT /api/events/{id}` → **200 OK**.
- **Resubmit Rejected**: `PUT /api/events/{rejectedId}` → **200 OK**, status resets to `Pending`, rejection fields cleared.
- **Update Published**: `PUT /api/events/{publishedId}` (change description/location/end time/capacity ≥ confirmed count) → **200 OK**, sends `EventUpdated` notification to confirmed participants.
- **Reduce capacity below confirmed**: **400 Bad Request**.
- **Publish Approved event**: `POST /api/events/{approvedId}/publish` → **200 OK**.
- **Publish non-approved event**: **409 Conflict**.
- **Cancel event**: `POST /api/events/{id}/cancel` (owner or admin) → **200 OK**, notifies confirmed participants (`EventCancelled`).
- **Wrong owner**: Organizer B updates/publishes/cancels Organizer A's event → **403 Forbidden** (BR-12).

## US-09: View Registered Participants (Organizer)
- **Event registrations**: `GET /api/events/{id}/registrations?search=` → **200 OK**.
- **Wrong owner**: Organizer B requests Organizer A's event registrations → **403 Forbidden**.

## US-10: Scan and Verify QR-Code Tickets (Organizer)
- **Valid check-in**: `POST /api/attendance/check-in` with `{ "eventId": 1, "registrationCode": "EVT-..." }` → **201 Created**.
- **Unknown code**: → **404 Not Found**.
- **Wrong event code**: → **400 Bad Request**.
- **Cancelled registration**: → **400 Bad Request**.
- **Cancelled event**: → **400 Bad Request**.
- **Duplicate check-in**: Repeat valid check-in → **409 Conflict** (includes first check-in time).
- **Attendance list**: `GET /api/events/{id}/attendance` → **200 OK**.
- **Wrong owner**: Organizer B checks in attendee for Organizer A's event → **403 Forbidden**.

## US-11: Organizer Event Reports
- **Event report**: `GET /api/reports/events/{id}` → **200 OK** with `registeredCount`, `attendedCount`, `cancelledCount`, `seatsLeft`, `attendanceRate`, `participants`.
- **Wrong owner**: → **403 Forbidden**.

## US-12: Participant Account and Login
- **Register participant**: `POST /api/auth/register` with `role: "Participant"` → **201 Created**.
- **Duplicate email**: → **409 Conflict**.
- **Login**: `POST /api/auth/login` → **200 OK**.

## US-13: Browse, Search, and Filter Events (Participant)
- **List published events**: `GET /api/events?title=&categoryId=&date=&location=&page=1&pageSize=12` → **200 OK**, includes `seatsLeft` and `isRegistrationOpen`.
- **View single published event**: `GET /api/events/{publishedId}` → **200 OK**.
- **View non-published event as participant**: `GET /api/events/{pendingId}` → **403 Forbidden**.
- **No matches**: `GET /api/events?title=nonexistent-xyz` → **200 OK** with empty `items` and empty-state message.

## US-14: Register for an Event and Get QR Ticket (Participant)
- **Register**: `POST /api/events/{publishedId}/registrations` → **201 Created**, returns `EVT-{yyyy}-{EventId:D4}-{5 random chars}` and sends `RegistrationConfirmed` notification.
- **Duplicate registration**: Repeat `POST /api/events/{publishedId}/registrations` → **409 Conflict** (BR-09).
- **Full event**: Register when `seatsLeft == 0` → **409 Conflict** (BR-10).
- **Passed deadline**: Register after `registrationDeadline` → **400 Bad Request** (BR-08/BR-10).
- **Cancelled/non-published event**: → **400 Bad Request** (BR-03/BR-15).
- **Get QR ticket**: `GET /api/registrations/{id}/ticket` → **200 OK**, includes `qrCodeBase64` (PNG).
- **Other participant's ticket**: → **403 Forbidden**.

## US-15: View and Cancel Own Registrations (Participant)
- **My registrations**: `GET /api/registrations/mine` → **200 OK**.
- **Cancel confirmed registration (before event start)**: `POST /api/registrations/{id}/cancel` → **200 OK**, frees seat (`seatsLeft` increments by 1, BR-14).
- **Re-register after cancel**: `POST /api/events/{publishedId}/registrations` → **201 Created** (allowed by filtered unique index).
- **Cancel after event started**: → **400 Bad Request**.
- **Cancel already cancelled**: → **409 Conflict**.
- **Cancel another participant's registration**: → **403 Forbidden**.

## Notifications (All Authenticated)
- `GET /api/notifications` → **200 OK**.
- `GET /api/notifications/unread-count` → **200 OK**.
- `PUT /api/notifications/{id}/read` → **200 OK** (403 if owned by another user).
- `PUT /api/notifications/read-all` → **200 OK**.
