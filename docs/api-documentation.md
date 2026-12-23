# Online Event Management and Registration System — API Documentation (Swagger)

**Haramaya University**  
College of Computing and Informatics — Department of Software Engineering  
Course: Event-Driven Programming  
Submitted To: Gizachew B.

**Backend Stack:** ASP.NET Core 8 Web API · Entity Framework Core 8 · SQL Server · JWT Bearer Auth · BCrypt · QRCoder · Swashbuckle (Swagger/OpenAPI)

---

## 1. Base URL & Swagger UI

- **Base API URL:** `http://localhost:5121/api`
- **Swagger UI:** `http://localhost:5121/swagger`
- **OpenAPI JSON Spec:** `http://localhost:5121/swagger/v1/swagger.json`

## 2. How to Authenticate in Swagger

1. Open `http://localhost:5121/swagger`.
2. Expand **`POST /api/auth/login`** → click **Try it out** → enter one of the seed accounts below → click **Execute**.
3. Copy the `token` value from the response (`data.token`).
4. Click the green **Authorize** button at the top right of Swagger.
5. Paste the token and click **Authorize**, then **Close**.

### Development Seed Accounts

| Role | Email | Password |
| :--- | :--- | :--- |
| Administrator | `admin@event.com` | `Admin@123` |
| Organizer | `organizer@event.com` | `Organizer@123` |
| Participant | `participant@event.com` | `Participant@123` |

---

## 3. Standard Response Format

**Success:**
```json
{
  "success": true,
  "message": "Operation succeeded.",
  "data": {}
}
```

**Error (400 / 401 / 403 / 404 / 409 / 500):**
```json
{
  "success": false,
  "message": "Description of the error.",
  "errors": {
    "fieldName": ["Specific validation error."]
  }
}
```

---

## 4. Complete API Endpoints List

### Authentication (`/api/auth`)

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Anonymous | Register a new `Participant` or `Organizer` account. |
| `POST` | `/api/auth/login` | Anonymous | Log in and receive an 8-hour JWT token. |
| `GET` | `/api/auth/me` | Authenticated | Get the current logged-in user's profile. |

### Users (`/api/users`)

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `PUT` | `/api/users/me` | Authenticated | Update own full name and phone number. |
| `PUT` | `/api/users/me/password` | Authenticated | Change own password (min 8 characters). |
| `GET` | `/api/users?search&role&status&page&pageSize` | Administrator | List all users with filtering and paging. |
| `PUT` | `/api/users/{id}/status` | Administrator | Change user account status (`Active` / `Suspended`). |
| `PUT` | `/api/users/{id}/role` | Administrator | Change user role (`Administrator` / `Organizer` / `Participant`). |

### Categories (`/api/categories`)

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/categories` | Authenticated | List all event categories. |
| `POST` | `/api/categories` | Administrator | Create a new category (unique name). |
| `PUT` | `/api/categories/{id}` | Administrator | Update an existing category. |
| `DELETE` | `/api/categories/{id}` | Administrator | Delete an unused category (409 if used by events). |

### Events (`/api/events` & `/api/admin/events`)

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/events?title&categoryId&date&location&page&pageSize` | Authenticated | Browse, search, and filter `Published` events (`seatsLeft`, `isRegistrationOpen`). |
| `GET` | `/api/events/{id}` | Authenticated | View event details (Participants: Published only; Owner/Admin: any status). |
| `GET` | `/api/events/mine` | Organizer | List events created by the logged-in organizer. |
| `POST` | `/api/events` | Organizer | Create and submit a new event (`Pending`). |
| `PUT` | `/api/events/{id}` | Organizer (owner) | Update owned event (resubmits Rejected as Pending; Published notifies participants). |
| `POST` | `/api/events/{id}/publish` | Organizer (owner) | Publish an `Approved` event. |
| `POST` | `/api/events/{id}/cancel` | Organizer (owner) / Admin | Cancel a `Pending`, `Approved`, or `Published` event. |
| `GET` | `/api/admin/events?status&search&page&pageSize` | Administrator | List all events across all statuses. |
| `GET` | `/api/admin/events/pending` | Administrator | List `Pending` events awaiting review. |
| `POST` | `/api/admin/events/{id}/approve` | Administrator | Approve a `Pending` event (`Pending` → `Approved`). |
| `POST` | `/api/admin/events/{id}/reject` | Administrator | Reject a `Pending` event with a required reason (`Pending` → `Rejected`). |

### Registrations & QR Tickets

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/events/{id}/registrations` | Participant | Register for a published event (race-safe, enforces deadline & capacity). |
| `GET` | `/api/registrations/mine` | Participant | List own registrations and statuses. |
| `GET` | `/api/registrations/{id}/ticket` | Participant (owner) | Get digital ticket with unique `RegistrationCode` and base64 PNG QR code. |
| `POST` | `/api/registrations/{id}/cancel` | Participant (owner) | Cancel a confirmed registration before the event starts. |
| `GET` | `/api/events/{id}/registrations?search` | Organizer (owner) | List participants registered for an owned event. |

### Attendance

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/attendance/check-in` | Organizer (owner) | Verify scanned QR `registrationCode` for `eventId` and record attendance. |
| `GET` | `/api/events/{id}/attendance` | Organizer (owner) | List checked-in attendees for an owned event. |

### Notifications

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/notifications` | Authenticated | List own notifications. |
| `GET` | `/api/notifications/unread-count` | Authenticated | Get count of unread notifications. |
| `PUT` | `/api/notifications/{id}/read` | Authenticated (owner) | Mark one notification as read. |
| `PUT` | `/api/notifications/read-all` | Authenticated | Mark all own notifications as read. |

### Reports & Activity Logs

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/reports/dashboard` | Authenticated | Role-specific dashboard metrics. |
| `GET` | `/api/reports/system?from&to` | Administrator | System-wide totals, monthly registrations, events per category. |
| `GET` | `/api/reports/events/{id}` | Organizer (owner) | Event registration, attendance count, attendance rate, and participant list. |
| `GET` | `/api/activity-logs?search&from&to&page&pageSize` | Administrator | View system activity audit logs. |

---

## 5. Sample Request Bodies for Testing in Swagger

### Login (`POST /api/auth/login`)
```json
{
  "email": "admin@event.com",
  "password": "Admin@123"
}
```

### Register Participant (`POST /api/auth/register`)
```json
{
  "fullName": "Abebe Kebede",
  "email": "abebe@student.edu",
  "password": "Password@123",
  "phone": "+251911223344",
  "role": "Participant"
}
```

### Create Event (`POST /api/events` — Organizer)
```json
{
  "categoryId": 1,
  "title": "Software Testing Seminar",
  "description": "Introduction to unit testing, integration testing, and API automation.",
  "location": "CCI Auditorium",
  "startDateTime": "2027-02-15T09:00:00Z",
  "endDateTime": "2027-02-15T12:00:00Z",
  "capacity": 100,
  "registrationDeadline": "2027-02-10T23:59:00Z"
}
```

### Reject Event (`POST /api/admin/events/{id}/reject` — Administrator)
```json
{
  "reason": "Venue conflicts with another scheduled university event."
}
```

### Check-In Attendee (`POST /api/attendance/check-in` — Organizer)
```json
{
  "eventId": 1,
  "registrationCode": "EVT-2026-0001-SEED1"
}
```
