# OWJIFY Business Rules & Policy Specifications

## 1. Role Matrix & Permissions

| Role | Discover & Search | Create Requests | Manage Own Ads | Moderate Reports | Admin Settings & Role Changes |
|---|---|---|---|---|---|
| **Customer** | Yes | Yes | No | No | No |
| **Professional** | Yes | No (Receive only) | Yes | No | No |
| **Operator** | Yes | View only | View only | Yes | No |
| **Admin** | Full Access | Full Access | Full Access | Full Access | Full Access |

---

## 2. Authentication & Account Conversion Rules

1. **Self-Registration Restrictions**:
   - Users may only register with `AccountType` equal to `Customer` (1) or `Professional` (2).
   - Any attempt to submit registration with `Admin` (4) or `Operator` (3) is rejected with HTTP 400.
2. **Customer-to-Professional Conversion**:
   - An active `Customer` account may submit a conversion request containing headline, experience years, biography, and optional skills.
   - Upon conversion:
     - The user's `AccountType` changes to `Professional`.
     - An associated `ProfessionalProfile` is initialized with status `Unverified`.
     - The user is removed from Identity role `Customer` and added to `Professional`.
     - Existing customer requests, messages, and reviews remain preserved.
     - A fresh JWT access token and refresh token are immediately issued with the `Professional` claim and `professionalProfileId`.
3. **Account Deactivation**:
   - Administrators can set `IsActive = false` on any account.
   - Inactive accounts are immediately denied login with an explicit account deactivation message.

---

## 3. Service Request State Machine

```
      +-------------+
      |   Pending   |
      +------+------+
             |
             +-----------------------+----------------------+
             | (Pro accepts)         | (Pro rejects)        | (Customer cancels)
             v                       v                      v
      +-------------+         +--------------+       +--------------+
      |  Accepted   |         |   Rejected   |       |  Cancelled   |
      +------+------+         +--------------+       +--------------+
             |
             +-----------------------+
             | (Pro/Cust starts)     | (Cancel with reason)
             v                       v
      +-------------+         +--------------+
      | InProgress  |         |  Cancelled   |
      +------+------+         +--------------+
             |
             | (Pro/Cust completes)
             v
      +-------------+
      |  Completed  |  =======> Customer becomes eligible to submit ONE review!
      +-------------+
```

### Transition Validation Rules:
1. `Pending` -> `Accepted` / `Rejected`: Only the assigned professional or an administrator can accept/reject.
2. `Accepted` -> `InProgress`: Allowed when work commences.
3. `InProgress` -> `Completed`: Marks the job done, sets `CompletedAt = DateTime.UtcNow`, and increments `ProfessionalProfile.CompletedJobs`.
4. `Completed` requests cannot be cancelled or rejected.
5. Self-hiring is strictly forbidden (`CustomerId != ProfessionalProfile.UserId`).

---

## 4. Review & Rating Aggregation Rules

1. **Eligibility Rule**:
   - A customer is eligible to review a professional **only** if they have an existing service request in `Completed` status.
   - Pending, Accepted, InProgress, or Cancelled requests cannot be reviewed.
2. **One-Review-Per-Job**:
   - Exactly one review is permitted per `ServiceRequestId`.
   - Unique database constraint on `Reviews.ServiceRequestId` guarantees idempotency.
3. **Rating Recalculation**:
   - When a review is created, edited, or deleted, the professional's `AverageRating` and `TotalReviews` are automatically recomputed using all active reviews:
     $$\text{AverageRating} = \text{Round}\left(\frac{\sum \text{Ratings}}{\text{TotalReviews}}, 1\right)$$
4. **Professional Reply**:
   - Only the reviewed professional may post a reply to a review.
   - Maximum of one reply per review.

---

## 5. Advertisement Management Rules

1. **Ownership**:
   - Only the owning professional or an administrator can update, delete, or change the status of an advertisement.
2. **Unique Slugs**:
   - Slugs are generated from the title and guaranteed unique across the platform.
3. **Status Flow**:
   - `Draft` -> `Published` -> `Archived` / `Suspended`.
   - Only `Published` advertisements appear in public marketplace search queries.

---

## 6. Real-Time Messaging & Chat Rules

1. **Participant Verification**:
   - Messages can only be read or posted by users registered in `ConversationParticipants`.
   - SignalR clients trying to join conversation groups are authenticated and verified before joining.
2. **Unread Tracking**:
   - Opening or fetching messages for a conversation automatically marks all incoming messages as `IsRead = true` and updates `LastReadAt`.

---

## 7. Moderation & Support Ticket Rules

1. **Support Tickets**:
   - Ticket numbers are generated sequentially with format `TCK-YYYYMMDD-XXXXXX`.
   - Customers can view and reply to their own tickets.
   - Operators and Administrators can view all tickets, reply, update status, and assign operators.
2. **User & Content Reporting**:
   - Users can report other users, advertisements, messages, or reviews with reason and details.
   - Operators review and transition reports from `Pending` -> `UnderReview` -> `Resolved` / `Rejected`.
