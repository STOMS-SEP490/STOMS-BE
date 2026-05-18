# 🏢 STOMS — STEM–AI Teaching Operations Management System (Back-End)

> A centralized RESTful API platform for managing all operations of a student organization — members, training sessions, events, equipment, finance, attendance with face recognition, and real-time notifications.

---

## 📖 About the Project

**STOMS (STEM–AI Teaching Operations Management System)** is a full-scale back-end system built with ASP.NET Core 8 as a Capstone Project (SEP490) at FPT University. It provides a comprehensive API for managing the internal operations of a student organization, covering:

- Member management with role-based access control
- Training session and event scheduling with full lifecycle management
- Staff assignment workflow with approval chains
- Attendance tracking with face recognition (AWS Rekognition) and delegation
- Equipment borrowing and reservation
- Finance management (wallets, contributions, expenses, transactions)
- Real-time push notifications via SignalR and Firebase FCM
- Automated background jobs for session status transitions and reminders
- Full audit logging for all operations

---

## ✨ Features & API Modules

### Authentication (`/api/Auth`)
- Login with JWT (access token + refresh token)
- Role-based authorization (`roleId` claim in JWT)
- Auth session management (`/api/AuthSession`)
- SignalR JWT via query `access_token` for WebSocket connections

### Member Management (`/api/Member`, `/api/Role`)
- Full member CRUD with profile and image upload (Cloudinary)
- Role management (Manager, Program Coordinator, Team Leader, Staff, etc.)
- Member skill tracking (`/api/MemberSkill`, `/api/Skill`)
- User account management (`/api/User`)
- User device registration for push notifications (`/api/UserDevice`)

### Request & Session Management (`/api/Request`, `/api/Session`)
- Create and manage training/event requests with full status lifecycle
- Session scheduling (Subject Sessions, Event Sessions) with start/end times
- Session status flow: `Pending → Approved → Assigning → Assigned → Ongoing → Completed / Cancelled / Rejected`
- Request status flow: `Pending → Approved → Assigning → Published → Completed / Cancelled / Rejected`
- Auto-cancel sessions that reach start time without being fully assigned
- Auto-reject pending requests that pass their start time without approval

### Assignment Management (`/api/Assignment`)
- Assign staff members to sessions
- Assignment approval/rejection workflow
- Notification to assigned staff when request is published

### Attendance Management (`/api/Attendance`)
- Batch check-in and check-out with image evidence (Cloudinary)
- **Face recognition check-in** via AWS Rekognition — identify members from group photos
- Attendance delegation — Team Leader can delegate attendance rights to another member in the same team
- Attendance reclaim — Team Leader can reclaim delegated attendance rights
- Reset check-in / check-out records (before session end date)
- Full audit trail for all attendance actions

### Event Management (`/api/Event`, `/api/EventSession`)
- Event CRUD with session breakdown
- Event session skill and topic mapping (`/api/EventSessionSkill`, `/api/EventSessionTopic`)

### Training / Course Management (`/api/Course`, `/api/Subject`, `/api/Session`)
- Course and subject management
- Course-subject mapping (`/api/CourseSubject`)
- Subject session scheduling (`/api/SubjectSession`)
- Subject skill mapping (`/api/SubjectSkill`)
- Team and topic assignment per session (`/api/TeamSession`, `/api/TeamTopic`, `/api/Topic`)

### Team Management (`/api/Team`)
- Team CRUD and member grouping
- Team session and topic assignments

### Equipment Management (`/api/Equipment`, `/api/EquipmentBorrowing`, `/api/EquipmentReservation`)
- Equipment catalog with categories (`/api/Category`)
- Equipment borrowing requests with status tracking
- Equipment reservation per session
- Automated borrowing status updates (every 15 min during business hours, every 2h off-hours)
- Daily due-date reminder notifications at 12:00

### Finance Management (`/api/Wallet`, `/api/Transaction`, `/api/Contribution`, `/api/Expense`, `/api/Borrowing`)
- Member wallets with balance tracking
- Contribution records (member fund contributions)
- Expense tracking with categories
- Money borrowing records
- Transaction history

### Contract Management (`/api/Contract`)
- Contract creation and management per session/assignment
- Attachment support (`/api/Attachment`)

### Task Reports (`/api/TaskReport`)
- Staff task report submission per session
- Report review and approval

### Reservation Management (`/api/Reservation`)
- Room/resource reservation linked to sessions

### Notifications (`/api/Notification`)
- In-app notification management
- Real-time push via SignalR hub (`/hubs/notifications`)
- Firebase Cloud Messaging (FCM) push to mobile devices

### Dashboard (`/api/Dashboard`)
- Aggregated statistics for organization overview

### Audit Logs (`/api/AuditLog`)
- Full audit trail for all create/update/delete operations across all modules

---

## ⚙️ Scheduled Background Jobs (Hangfire)

| Job | Schedule | Description |
|---|---|---|
| `ProcessSessionStatusesAsync` | Every 5 minutes | Auto-transition session statuses (Assigned→Ongoing→Completed), auto-cancel/reject overdue sessions, notify all affected parties |
| `ProcessBorrowingStatusesAsync` | Every 15 min (08:00–21:45) | Update equipment borrowing statuses during business hours |
| `ProcessBorrowingStatusesAsync` | Every 2h (00:00–07:00, 22:00–23:00) | Update equipment borrowing statuses off-hours |
| `SendDailyDueBorrowingReminderAsync` | Daily 12:00 | Send reminders for equipment borrowings due today |
| `NotifySessionsAndReservationsTodayAsync` | Daily 00:00 | Notify members about sessions and reservations scheduled for today |

Hangfire dashboard available at `/hangfire`.

---

## 🛠️ Tech Stack

| Technology | Details |
|---|---|
| Framework | ASP.NET Core 8.0 Web API |
| Language | C# (.NET 8) |
| Database | PostgreSQL |
| ORM | Entity Framework Core (Npgsql) |
| Authentication | JWT Bearer (HS256) + Refresh Token |
| Real-time | SignalR WebSocket Hub |
| Object Mapping | AutoMapper |
| Background Jobs | Hangfire (Memory Storage) |
| Image Storage | Cloudinary |
| Face Recognition | AWS Rekognition |
| Push Notifications | Firebase Cloud Messaging (FCM) |
| Email | Brevo (SMTP via HttpClient) |
| Password Hashing | BCrypt.Net-Next |
| Excel Export | ClosedXML |
| API Docs | Swagger / Swashbuckle |
| Containerization | Docker |
| Deployment | Render (port 8080) |

---

## 🏛️ Project Structure

```
STOMS.BE/
├── STOMS.API/                    # API Layer
│   ├── Controllers/              # 40 REST API controllers
│   ├── Mapping/                  # AutoMapper API profiles
│   ├── Models/                   # Request/Response view models
│   ├── Templates/                # Excel report templates
│   ├── Key/                      # Firebase service account key
│   └── Program.cs                # DI registration, middleware, Hangfire jobs
├── STOMS.Service/                # Business Logic Layer
│   ├── Services/
│   │   ├── Interfaces/           # Service interfaces
│   │   ├── Implementations/      # Service implementations (44 services)
│   │   └── Helpers/              # JWT, Vietnam time, AWS helpers
│   ├── BussinessModel/           # Business model DTOs
│   ├── Common/                   # Shared enums, exceptions, pagination
│   ├── Helpers/                  # Utility helpers
│   └── SignalR/                  # NotificationHub
└── STOMS.Repository/             # Data Access Layer
    ├── Models/                   # EF Core entity models (40 entities)
    ├── DBContext/                 # STOMSContext
    ├── Repositories/             # Repository implementations
    └── UnitOfWork/               # Unit of Work pattern
```

### Domain Entities

| Entity | Description |
|---|---|
| User / Member | User accounts and organization member profiles |
| Role | Role definitions (Manager, PC, Team Leader, Staff, etc.) |
| Team | Member groupings |
| Request | Training/event requests with full lifecycle |
| Session | Individual sessions within a request |
| Assignment | Staff assignments to sessions |
| Attendance | Check-in/check-out records per session |
| Event / EventSession | Events and their sessions |
| Course / Subject | Training courses and subjects |
| CourseSubject / SubjectSession | Course-subject and subject-session mappings |
| SubjectSkill / EventSessionSkill | Skill requirements per session |
| TeamSession / TeamTopic | Team assignments per session |
| Topic / EventSessionTopic | Topics covered in sessions |
| Skill / MemberSkill | Skills catalog and member skill profiles |
| Equipment / Category | Equipment catalog with categories |
| EquipmentBorrowing / EquipmentReservation | Equipment borrowing and reservation |
| Reservation | Room/resource reservations |
| Borrowing | Money borrowing records |
| Wallet / Transaction | Member wallets and transaction history |
| Contribution | Member fund contributions |
| Expense | Organization expense records |
| Contract | Contracts per session/assignment |
| Attachment | File attachments |
| TaskReport | Staff task reports |
| Notification | In-app notification records |
| UserDevice | FCM device tokens for push notifications |
| AuditLog | Full audit trail |
| AuthSession | Active authentication sessions |

---

## 🚀 Getting Started

### Prerequisites
- .NET 8 SDK
- PostgreSQL database
- Docker (optional)

### Configuration

Copy `.env.example` to `.env` (local) or set environment variables on Render:

```bash
# PostgreSQL
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=STOMS;Username=postgres;Password=YOUR_PASSWORD

# JWT
Jwt__Key=YOUR_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS
Jwt__Issuer=STOMSBE
Jwt__Audience=STOMCLIENT

# CORS
Cors__AllowedOrigins=https://your-frontend.com

# Brevo (email)
BrevoSettings__ApiKey=xkeysib-YOUR_BREVO_API_KEY
BrevoSettings__FromEmail=your@email.com
BrevoSettings__FromName=STOMS

# Cloudinary
CloudinarySettings__CloudName=your_cloud_name
CloudinarySettings__ApiKey=your_api_key
CloudinarySettings__ApiSecret=your_api_secret
```

> For local development, create `appsettings.Development.local.json` (already gitignored) with your secrets.

### Run Locally

```bash
cd STOMS.BE
dotnet restore STOMS.BE.sln
dotnet run --project STOMS.API/STOMS.API.csproj
```

API runs on `http://localhost:8080`
Swagger UI: `http://localhost:8080/swagger`
SignalR Hub: `http://localhost:8080/hubs/notifications`
Hangfire Dashboard: `http://localhost:8080/hangfire`

### Run with Docker

```bash
cd STOMS.BE
docker build -t stoms-be .
docker run -p 8080:8080 --env-file .env stoms-be
```

---

## 📡 Real-time (SignalR)

Clients connect to `/hubs/notifications` with JWT via query string:

```javascript
const connection = new signalR.HubConnectionBuilder()
  .withUrl("https://<api-url>/hubs/notifications?access_token=" + token)
  .build();

connection.on("ReceiveNotification", (notification) => {
  console.log(notification);
});

await connection.start();
```

---

## 🔐 Error Handling

All exceptions are handled globally with consistent JSON responses:

| Exception | HTTP Status |
|---|---|
| `NotFoundException` | 404 Not Found |
| `ConflictException` | 409 Conflict |
| `UnauthorizedAuthenticationException` | 401 Unauthorized |
| `EmailDeliveryFailedException` | 503 Service Unavailable |
| `ArgumentException` | 400 Bad Request |
| Unhandled | 500 Internal Server Error |

---

## 📚 Course Information

- **Course**: SEP490 — Capstone Project
- **Semester**: Semester 9
- **University**: FPT University

---

## 📝 License

This project is developed for educational purposes as part of the FPT University SEP490 Capstone program.
