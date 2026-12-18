# 🐾 VetClinic – Veterinary Clinic Appointment and Patient Tracking System

**Web Programlama – Fall 2026-2027 – Sakarya University**

| | |
|---|---|
| **Student number** | b231200577 |
| **Name** | Weiam Abdulqader Al-Qiari |
| **Group** | B |
| **GitHub** | https://github.com/WeiamQ/VetClinic |

---

## 1. Introduction

VetClinic is a web application for a veterinary clinic. Pet owners can register, add their pets,
follow their vaccinations and book appointments online. Veterinarians approve, reject and complete
their own appointments and write an examination note. The admin manages the services, the
veterinarians, their working hours and all appointments.

The same business rules are used by **three** clients:

1. the **MVC website** (Razor views),
2. the **REST API** (JSON),
3. the **MCP server** (tools for AI assistants).

The booking rules are written only once, in the service layer:

- `IAppointmentService` (booking, change time, free times, approve / reject / complete) is used by the
  **website**, the **REST API** and the **MCP server**.
- `IVaccinationService` (vaccination schedule with upcoming / overdue status) is used by the
  **REST API** and the **MCP server**.

The admin's **Reports** page reads its data from the REST API with jQuery, so the website itself also
talks to the database through the API.

### Main features

- **3 roles:** Admin, Veterinarian, Member (pet owner). A new account gets the **Member** role automatically.
- **Register with full name** (saved as a claim in `AspNetUserClaims`).
- **Clinic opening hours** for every day of the week (CRUD – Admin). A day without hours = closed.
- **Services** with duration and price (CRUD – Admin).
- **Veterinarians** with specialty, the services they give (many-to-many) and working hours (CRUD – Admin).
- **Pets** of the owner: species, breed, birth date, weight (CRUD – Member).
- **Vaccinations** of each pet with upcoming / overdue status (CRUD – Member).
- **Appointments:** booking with a conflict check that uses the **service duration**,
  the **clinic's opening hours**, the vet's working hours and the existing appointments of the vet and the pet.
- **Approval flow:** `Pending → Approved / Rejected`, then `Approved → Completed` (with an examination note).
  Only the admin or the appointment's own veterinarian can do this.
- **Change time / cancel:** the owner can move a future appointment to a new time (checked with the same
  booking rules; the appointment becomes `Pending` again for a new approval) or cancel it.
- **Role-based home page:** a dashboard for the admin, the veterinarian and the member; a clinic
  introduction (services and veterinarians from the database) for visitors.
- **jQuery:** on the booking page, only the veterinarians who give the chosen service are shown;
  the admin's **Reports** page loads the report from the REST API.
- **IDOR protection:** a user cannot open another user's pet, vaccination or appointment by changing
  the id in the URL (the answer is **404**).

## 2. Technologies

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core – Code First, Migrations, LINQ, SQLite
- ASP.NET Core Identity (roles, cookie login, Bearer token for API/MCP)
- REST API with DTOs (`[ApiController]`)
- MCP server – `ModelContextProtocol.AspNetCore`
- Bootstrap 5, HTML, CSS, JavaScript, jQuery

## 3. Database (ER Diagram)

```mermaid
erDiagram
    AspNetUsers ||--o{ Pet : "owns"
    AspNetUsers |o--o| Veterinarian : "login account"
    Pet ||--o{ Vaccination : "has"
    Pet ||--o{ Appointment : "has"
    Veterinarian ||--o{ Appointment : "handles"
    Service ||--o{ Appointment : "booked as"
    Veterinarian ||--o{ Availability : "works in"
    Veterinarian }o--o{ Service : "gives (ServiceVeterinarian)"

    ClinicHour {
        int Id PK
        int Day "unique"
        time OpenTime
        time CloseTime
    }

    AspNetUsers {
        string Id PK
        string Email
        string PasswordHash
    }
    Service {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
    }
    Veterinarian {
        int Id PK
        string FullName
        string Specialty
        string Phone
        string UserId FK
    }
    Availability {
        int Id PK
        int Day
        time StartTime
        time EndTime
        int VeterinarianId FK
    }
    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal Weight
        string OwnerId FK
    }
    Vaccination {
        int Id PK
        string VaccineName
        date DateGiven
        date NextDoseDate
        int PetId FK
    }
    Appointment {
        int Id PK
        datetime StartTime
        int DurationMinutes
        decimal Price
        int Status
        string ExaminationNote
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
    }
```

- `Veterinarian ↔ Service` is **many-to-many**. EF Core creates the join table `ServiceVeterinarian`.
- `Appointment` copies `DurationMinutes` and `Price` from the service at booking time, so a later price
  change does not change old appointments.
- `ClinicHour` has one row per open day (`Day` is unique). It is not linked to other tables; it is
  checked by the booking rules.
- `Status`: 0 Pending, 1 Approved, 2 Rejected, 3 Completed, 4 Cancelled.
- Deleting a service, veterinarian or pet that has appointments is restricted (`DeleteBehavior.Restrict`).

## 4. Screenshots

**Home page (visitor)**

![Home page](docs/screenshots/home-visitor.png)

**Booking an appointment** (jQuery shows only the vets who give the chosen service)

![Booking](docs/screenshots/book.png)

**My appointments (member)**

![My appointments](docs/screenshots/my-appointments.png)

**Admin dashboard**

![Admin](docs/screenshots/admin-home.png)

## 5. REST API

All answers are JSON (DTOs, not entities). Status codes: `200 OK`, `201 Created`, `400 Bad Request`,
`401 Unauthorized`, `403 Forbidden`, `404 Not Found`.

The protected endpoints accept **both** the website login cookie and a **Bearer token**
(`Authorization: Bearer <accessToken>` from `POST /api/auth/login`), so they can be tested with Postman.

| Method | URL | Who | Description |
|---|---|---|---|
| POST | `/api/auth/login` | everyone | Login, returns a Bearer token |
| GET | `/api/services?search=&maxDuration=&maxPrice=` | everyone | Services, with LINQ filters |
| GET | `/api/services/{id}` | everyone | One service (404 if not found) |
| GET | `/api/appointments?status=&from=&to=` | Member | **My** appointments, with LINQ filters |
| GET | `/api/appointments/{id}` | Member | One of **my** appointments (404 otherwise) |
| POST | `/api/appointments` | Member | Book an appointment (201 / 400 / 404) |
| GET | `/api/vaccinations?petId=` | Member | Vaccination history and next doses of **my** pets (404 if the pet is not mine) |
| GET | `/api/reports/services?from=&to=` | Admin | Number of appointments and revenue per service |

### Example 1 – filtering services

**Request**

```http
GET /api/services?maxDuration=30&maxPrice=450
```

**Response – 200 OK**

```json
[
  { "id": 7, "name": "Eye Examination", "durationMinutes": 15, "price": 400.0, "veterinarians": ["Memi Ahmed"] },
  { "id": 2, "name": "Vaccination", "durationMinutes": 15, "price": 350.0, "veterinarians": ["Memi Ahmed", "Ramzi Ali"] }
]
```

### Example 2 – booking an appointment

**Request** (logged in as a member)

```http
POST /api/appointments
Content-Type: application/json

{ "petId": 3, "serviceId": 1, "veterinarianId": 1, "startTime": "2026-12-21T10:00:00" }
```

**Response – 201 Created** (header `Location: /api/appointments/5`)

```json
{
  "id": 5,
  "startTime": "2026-12-21T10:00:00",
  "durationMinutes": 30,
  "price": 500.0,
  "status": "Pending",
  "petName": "Snow",
  "serviceName": "Examination",
  "veterinarianName": "Memi Ahmed",
  "examinationNote": null
}
```

**The same request again – 400 Bad Request**

```text
This time conflicts with another appointment of Memi Ahmed (10:00-10:30).
```

### Example 3 – report (Admin)

**Request**

```http
GET /api/reports/services
```

**Response – 200 OK** (example)

```json
[
  { "serviceName": "Vaccination", "appointmentCount": 1, "revenue": 350.0 },
  { "serviceName": "Examination", "appointmentCount": 3, "revenue": 0.0 }
]
```

Revenue counts only **completed** appointments. Rejected and cancelled appointments are not counted.
The admin's **Reports** page in the website shows this report (jQuery calls this endpoint).

## 6. MCP Server

The MCP endpoint is **`POST /mcp`** (Streamable HTTP). It is protected: without a valid
**Bearer token** the answer is `401`. Every tool knows the user from the token, so a user can only
see and book for **their own pets**. The tools use the same service layer as the website and the API.

| Tool | Reads / Writes | Description |
|---|---|---|
| `klinik_bilgisi` | reads | Clinic opening hours, services and veterinarians with their ids and working hours |
| `uygun_saatler(serviceId, date, veterinarianId?)` | reads | Free start times for a service on a date. Without `veterinarianId` it lists **every** veterinarian who gives the service (clinic hours, service duration and existing appointments are used) |
| `asi_takvimi(petName?, petId?)` | reads | Vaccination schedule of **my** pets (upcoming / overdue). The pet can be given by **name**, e.g. `Snow` |
| `randevu_olustur(petId, serviceId, veterinarianId, startTime)` | **writes** | Books an appointment for one of **my** pets (status Pending). If it is not possible, the reason is returned |

### How to test with MCP Inspector

1. Run the project.
2. Get a token: `POST /api/auth/login` with `{ "email": "jory@test.com", "password": "abc123" }` → `accessToken`.
3. Start the inspector (local development certificate):

   ```bash
   set NODE_TLS_REJECT_UNAUTHORIZED=0
   npx @modelcontextprotocol/inspector
   ```

4. Add a server: transport **Streamable HTTP**, URL `https://localhost:7234/mcp`,
   custom header `Authorization: Bearer <accessToken>`, then connect.

**The four tools in MCP Inspector**

![MCP tools](docs/screenshots/mcp-tools.png)

**Calling `randevu_olustur` (booking from the MCP client)**

![MCP booking](docs/screenshots/mcp-booking.png)

## 7. How to Run

```bash
git clone https://github.com/WeiamQ/VetClinic.git
cd VetClinic/VetClinic
dotnet run
```

The SQLite database (`app.db`) is created automatically at the first start (migrations are applied),
and demo data is added. There are no passwords or API keys in the repository.

### Demo accounts

| Role | E-mail | Password |
|---|---|---|
| Admin | b231200577@sakarya.edu.tr | sau |
| Veterinarian | memi@vetclinic.com | vet123 |
| Veterinarian | ramzi@vetclinic.com | vet123 |
| Veterinarian | layla@vetclinic.com | vet123 |
| Veterinarian | omer@vetclinic.com | vet123 |
| Member | mohammed@test.com | abc123 |
| Member | jory@test.com | abc123 |
