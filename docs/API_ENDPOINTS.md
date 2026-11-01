# OWJIFY API Endpoints Inventory

Base URL: `http://localhost:5000/api/v1` (or configured port)  
Swagger UI: `http://localhost:5000/`

All endpoints return standard envelope response:
```json
{
  "success": true,
  "message": "Operation completed successfully",
  "data": { ... },
  "errors": null
}
```

---

## 1. Authentication & Account Management (`/api/v1/auth`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/v1/auth/register` | Public | Register customer or professional |
| POST | `/api/v1/auth/login` | Public | Authenticate with email/password; returns JWT + RefreshToken |
| POST | `/api/v1/auth/refresh-token` | Public | Rotate refresh token and issue new access token |
| POST | `/api/v1/auth/revoke-token` | Authorized | Revoke active refresh token |
| POST | `/api/v1/auth/change-password` | Authorized | Change authenticated user password |
| POST | `/api/v1/auth/forgot-password` | Public | Request password reset token |
| POST | `/api/v1/auth/reset-password` | Public | Reset password using email + token |
| POST | `/api/v1/auth/convert-to-professional` | Authorized (Customer) | Convert customer account to professional profile |
| GET | `/api/v1/auth/me` | Authorized | Get currently authenticated user details & profile |

---

## 2. Profiles (`/api/v1/profiles`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/profiles/me` | Authorized | Retrieve current user profile |
| PUT | `/api/v1/profiles/me` | Authorized | Update full name, phone, bio, location, avatar |
| POST | `/api/v1/profiles/avatar` | Authorized | Update user avatar URL |
| PUT | `/api/v1/profiles/professional` | Professional | Update professional headline, bio, rate, description |
| GET | `/api/v1/profiles/{userId}` | Public | Retrieve public user profile by User ID |
| GET | `/api/v1/profiles/professional/{id}/portfolio` | Public | List portfolio items for a professional profile |
| POST | `/api/v1/profiles/portfolio` | Professional | Add new portfolio item |
| PUT | `/api/v1/profiles/portfolio/{id}` | Professional | Update portfolio item (ownership verified) |
| DELETE | `/api/v1/profiles/portfolio/{id}` | Professional | Delete portfolio item (ownership verified) |

---

## 3. Professionals Marketplace (`/api/v1/professionals`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/professionals` | Public | Search & filter professionals (category, skill, city, rating, experience, sort) |
| GET | `/api/v1/professionals/{id}` | Public | Detailed professional profile by Profile ID |
| GET | `/api/v1/professionals/user/{userId}` | Public | Get professional profile by User ID |
| GET | `/api/v1/professionals/featured` | Public | List featured professionals |
| GET | `/api/v1/professionals/recently-joined` | Public | List recently joined professionals |
| POST | `/api/v1/professionals/verify` | Professional | Submit verification identity document |
| POST | `/api/v1/professionals/skills` | Professional | Assign skills with years of experience |
| DELETE | `/api/v1/professionals/skills/{skillId}` | Professional | Remove skill from professional profile |

---

## 4. Categories & Skills (`/api/v1/categories`, `/api/v1/skills`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/categories` | Public | List all categories with subcategories & skills |
| GET | `/api/v1/categories/{id}` | Public | Get category by ID |
| GET | `/api/v1/categories/slug/{slug}` | Public | Get category by slug |
| POST | `/api/v1/categories` | Admin | Create category |
| PUT | `/api/v1/categories/{id}` | Admin | Update category |
| DELETE | `/api/v1/categories/{id}` | Admin | Delete category |
| GET | `/api/v1/skills` | Public | List skills (optional `categoryId` query filter) |
| GET | `/api/v1/skills/{id}` | Public | Get skill by ID |
| GET | `/api/v1/skills/search?query=...` | Public | Search skills autocomplete |
| POST | `/api/v1/skills` | Admin | Create skill |
| PUT | `/api/v1/skills/{id}` | Admin | Update skill |
| DELETE | `/api/v1/skills/{id}` | Admin | Delete skill |

---

## 5. Advertisements & Services (`/api/v1/advertisements`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/advertisements` | Public | Search & filter ads (keyword, category, skill, price range, location, sort) |
| GET | `/api/v1/advertisements/{id}` | Public | Detailed advertisement info & images |
| GET | `/api/v1/advertisements/slug/{slug}` | Public | Detailed advertisement by slug |
| GET | `/api/v1/advertisements/my` | Professional | Professional's own advertisements |
| GET | `/api/v1/advertisements/professional/{proId}` | Public | Advertisements by professional profile ID |
| POST | `/api/v1/advertisements` | Professional | Create new advertisement |
| PUT | `/api/v1/advertisements/{id}` | Owner/Admin | Update advertisement |
| DELETE | `/api/v1/advertisements/{id}` | Owner/Admin | Delete advertisement |
| PATCH | `/api/v1/advertisements/{id}/status` | Owner/Admin | Change status (Draft, Published, Archived) |

---

## 6. Favorites (`/api/v1/favorites`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/v1/favorites/professionals/{id}` | Authorized | Toggle favorite status of a professional |
| GET | `/api/v1/favorites/professionals` | Authorized | Get user's favorited professionals |
| GET | `/api/v1/favorites/professionals/{id}/check`| Authorized | Check if professional is in favorites |
| POST | `/api/v1/favorites/advertisements/{id}` | Authorized | Toggle favorite status of an advertisement |
| GET | `/api/v1/favorites/advertisements` | Authorized | Get user's favorited advertisements |
| GET | `/api/v1/favorites/advertisements/{id}/check`| Authorized | Check if advertisement is in favorites |

---

## 7. Service Requests (`/api/v1/service-requests`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/v1/service-requests` | Customer/Admin | Create hiring request for professional/ad |
| GET | `/api/v1/service-requests/{id}` | Participant/Staff | Get service request details |
| GET | `/api/v1/service-requests/customer` | Customer | List customer's requests (with status filter) |
| GET | `/api/v1/service-requests/professional`| Professional | List incoming requests (with status filter) |
| PATCH | `/api/v1/service-requests/{id}/status` | Participant/Staff | Update status (Accepted, Rejected, InProgress, Completed, Cancelled) |

---

## 8. Messaging & Conversations (`/api/v1/conversations`, `/api/v1/messages`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/conversations` | Authorized | Get all conversations for current user |
| GET | `/api/v1/conversations/{id}` | Participant | Get conversation details |
| POST | `/api/v1/conversations` | Authorized | Find or create conversation with recipient |
| GET | `/api/v1/conversations/{id}/messages` | Participant | Paginated messages history |
| POST | `/api/v1/conversations/{id}/read` | Participant | Mark conversation messages as read |
| POST | `/api/v1/messages` | Participant | Send message with text and attachments |
| GET | `/api/v1/messages/unread-count` | Authorized | Total unread message badge count |

---

## 9. Reviews & Ratings (`/api/v1/reviews`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/v1/reviews` | Customer | Submit review for completed service request |
| PUT | `/api/v1/reviews/{id}` | Author | Update review rating & comment |
| DELETE | `/api/v1/reviews/{id}` | Author/Admin | Delete review |
| GET | `/api/v1/reviews/professional/{proId}` | Public | Paginated reviews for professional |
| GET | `/api/v1/reviews/professional/{proId}/statistics` | Public | Rating aggregation breakdown (1-5 stars, quality, timeliness, communication) |
| POST | `/api/v1/reviews/{id}/reply` | Professional | Reply to a review (owner professional only) |

---

## 10. Notifications (`/api/v1/notifications`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/notifications` | Authorized | Paginated notification list (supports `onlyUnread`) |
| GET | `/api/v1/notifications/unread-count` | Authorized | Unread notification count |
| PATCH | `/api/v1/notifications/{id}/read` | Authorized | Mark single notification as read |
| POST | `/api/v1/notifications/read-all` | Authorized | Mark all notifications as read |
| DELETE | `/api/v1/notifications/{id}` | Authorized | Delete notification |

---

## 11. Support & Helpdesk (`/api/v1/support`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/v1/support/tickets` | Authorized | Submit new support ticket |
| GET | `/api/v1/support/tickets/my` | Authorized | List user's support tickets |
| GET | `/api/v1/support/tickets` | Operator/Admin | List tickets with filter (status, priority, operator) |
| GET | `/api/v1/support/tickets/{id}` | Ticket Owner/Staff | Support ticket thread & messages |
| POST | `/api/v1/support/tickets/{id}/messages`| Ticket Owner/Staff | Add message to ticket |
| PATCH | `/api/v1/support/tickets/{id}/status` | Ticket Owner/Staff | Change status (Open, InProgress, WaitingForUser, Resolved, Closed) |
| PATCH | `/api/v1/support/tickets/{id}/assign` | Operator/Admin | Assign ticket to an operator |

---

## 12. Reports & Moderation (`/api/v1/reports`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/v1/reports` | Authorized | Report user, professional, ad, message, or review |
| GET | `/api/v1/reports/my` | Authorized | List reports filed by current user |
| GET | `/api/v1/reports` | Operator/Admin | List all reports with status & target filters |
| GET | `/api/v1/reports/{id}` | Operator/Admin | Detailed report information |
| PATCH | `/api/v1/reports/{id}/status` | Operator/Admin | Update moderation status (UnderReview, Resolved, Rejected) |

---

## 13. Dashboards (`/api/v1/dashboard`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/dashboard/customer` | Customer/Admin | Summary stats, recent requests, unread counts |
| GET | `/api/v1/dashboard/professional` | Professional/Admin| Profile completion %, requests, earnings/jobs, ratings |
| GET | `/api/v1/dashboard/operator` | Operator/Admin | Assigned tickets, pending reports, resolution rates |
| GET | `/api/v1/dashboard/admin` | Admin | Platform-wide user metrics, requests, revenue stats |

---

## 14. Administration (`/api/v1/admin`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/admin/users` | Admin | Paginated users list with search, role, active filter |
| PATCH | `/api/v1/admin/users/{id}/role` | Admin | Change account role |
| PATCH | `/api/v1/admin/users/{id}/status` | Admin | Activate or deactivate account |
| GET | `/api/v1/admin/verifications` | Admin | List professional verification submissions |
| PATCH | `/api/v1/admin/verifications/{id}` | Admin | Approve or reject professional verification |
| GET | `/api/v1/admin/audit-logs` | Admin | System audit trail logs |
| GET | `/api/v1/admin/settings` | Admin | Platform configuration key-values |
| PUT | `/api/v1/admin/settings/{key}` | Admin | Update platform setting |

---

## 15. File Management (`/api/v1/files`)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/v1/files/upload` | Authorized | Upload multipart file (avatar, portfolio, attachment) |
| DELETE | `/api/v1/files` | Authorized | Delete uploaded file |
