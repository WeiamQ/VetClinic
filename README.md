\# 🐾 VetClinic – Veterinary Clinic Appointment and Patient Tracking System



\*\*Web Programlama – Fall 2026-2027 – Sakarya University\*\*



| | |

|---|---|

| \*\*Student number\*\* | b231200577 |

| \*\*Name\*\* | Weiam Abdulqader Al-Qiari |

| \*\*Group\*\* | B |

| \*\*GitHub\*\* | https://github.com/WeiamQ/VetClinic |



\---



\## 1. Introduction



VetClinic is a web application for a veterinary clinic. Pet owners can register, add their pets,

follow their vaccinations and book appointments online. Veterinarians approve, reject and complete

their own appointments and write an examination note. The admin manages the services, the

veterinarians, their working hours and all appointments.



The same business rules are used by \*\*three\*\* clients:



1\. the \*\*MVC website\*\* (Razor views),

2\. the \*\*REST API\*\* (JSON),

3\. the \*\*MCP server\*\* (tools for AI assistants).



All three call the same service layer (`IAppointmentService`, `IVaccinationService`), so a rule is

written only once.



\### Main features



\- \*\*3 roles:\*\* Admin, Veterinarian, Member (pet owner). A new account gets the \*\*Member\*\* role automatically.

\- \*\*Register with full name\*\* (saved as a claim in `AspNetUserClaims`).

\- \*\*Services\*\* with duration and price (CRUD – Admin).

\- \*\*Veterinarians\*\* with specialty, the services they give (many-to-many) and working hours (CRUD – Admin).

\- \*\*Pets\*\* of the owner: species, breed, birth date, weight (CRUD – Member).

\- \*\*Vaccinations\*\* of each pet with upcoming / overdue status (CRUD – Member).

\- \*\*Appointments:\*\* booking with a conflict check that uses the \*\*service duration\*\*,

&#x20; the vet's working hours and the existing appointments of the vet and the pet.

\- \*\*Approval flow:\*\* `Pending → Approved / Rejected`, then `Approved → Completed` (with an examination note).

&#x20; Only the admin or the appointment's own veterinarian can do this.

\- \*\*Role-based home page:\*\* a dashboard for the admin, the veterinarian and the member; a clinic

&#x20; introduction (services and veterinarians from the database) for visitors.

\- \*\*jQuery:\*\* on the booking page, only the veterinarians who give the chosen service are shown.

\- \*\*IDOR protection:\*\* a user cannot open another user's pet, vaccination or appointment by changing

&#x20; the id in the URL (the answer is \*\*404\*\*).



\## 2. Technologies



\- ASP.NET Core MVC (.NET 10 LTS), C#

\- Entity Framework Core – Code First, Migrations, LINQ, SQLite

\- ASP.NET Core Identity (roles, cookie login, Bearer token for API/MCP)

\- REST API with DTOs (`\[ApiController]`)

\- MCP server – `ModelContextProtocol.AspNetCore`

\- Bootstrap 5, HTML, CSS, JavaScript, jQuery



\## 3. Database (ER Diagram)



```mermaid

erDiagram

&#x20;   AspNetUsers ||--o{ Pet : "owns"

&#x20;   AspNetUsers |o--o| Veterinarian : "login account"

&#x20;   Pet ||--o{ Vaccination : "has"

&#x20;   Pet ||--o{ Appointment : "has"

&#x20;   Veterinarian ||--o{ Appointment : "handles"

&#x20;   Service ||--o{ Appointment : "booked as"

&#x20;   Veterinarian ||--o{ Availability : "works in"

&#x20;   Veterinarian }o--o{ Service : "gives (ServiceVeterinarian)"



&#x20;   AspNetUsers {

&#x20;       string Id PK

&#x20;       string Email

&#x20;       string PasswordHash

&#x20;   }

&#x20;   Service {

&#x20;       int Id PK

&#x20;       string Name

&#x20;       int DurationMinutes

&#x20;       decimal Price

&#x20;   }

&#x20;   Veterinarian {

&#x20;       int Id PK

&#x20;       string FullName

&#x20;       string Specialty

&#x20;       string Phone

&#x20;       string UserId FK

&#x20;   }

&#x20;   Availability {

&#x20;       int Id PK

&#x20;       int Day

&#x20;       time StartTime

&#x20;       time EndTime

&#x20;       int VeterinarianId FK

&#x20;   }

&#x20;   Pet {

&#x20;       int Id PK

&#x20;       string Name

&#x20;       string Species

&#x20;       string Breed

&#x20;       date BirthDate

&#x20;       decimal Weight

&#x20;       string OwnerId FK

&#x20;   }

&#x20;   Vaccination {

&#x20;       int Id PK

&#x20;       string VaccineName

&#x20;       date DateGiven

&#x20;       date NextDoseDate

&#x20;       int PetId FK

&#x20;   }

&#x20;   Appointment {

&#x20;       int Id PK

&#x20;       datetime StartTime

&#x20;       int DurationMinutes

&#x20;       decimal Price

&#x20;       int Status

&#x20;       string ExaminationNote

&#x20;       int PetId FK

&#x20;       int VeterinarianId FK

&#x20;       int ServiceId FK

&#x20;   }

```



\- `Veterinarian ↔ Service` is \*\*many-to-many\*\*. EF Core creates the join table `ServiceVeterinarian`.

\- `Appointment` copies `DurationMinutes` and `Price` from the service at booking time, so a later price

&#x20; change does not change old appointments.

\- `Status`: 0 Pending, 1 Approved, 2 Rejected, 3 Completed, 4 Cancelled.

\- Deleting a service, veterinarian or pet that has appointments is restricted (`DeleteBehavior.Restrict`).



\## 4. Screenshots



\*\*Home page (visitor)\*\*

!\[Home page](docs/screenshots/home-visitor.png)



\*\*Booking an appointment\*\* (jQuery shows only the vets who give the chosen service)

!\[Booking](docs/screenshots/book.png)



\*\*My appointments (member)\*\*

!\[My appointments](docs/screenshots/my-appointments.png)



\*\*Admin dashboard\*\*

!\[Admin](docs/screenshots/admin-home.png)



\## 5. REST API



All answers are JSON. Status codes: `200 OK`, `201 Created`, `400 Bad Request`, `401 Unauthorized`,

`403 Forbidden`, `404 Not Found`.



| Method | URL | Who | Description |

|---|---|---|---|

| POST | `/api/auth/login` | everyone | Login, returns a Bearer token |

| GET | `/api/services?search=\&maxDuration=\&maxPrice=` | everyone | Services, with LINQ filters |

| GET | `/api/services/{id}` | everyone | One service (404 if not found) |

| GET | `/api/appointments?status=\&from=\&to=` | Member | \*\*My\*\* appointments, with LINQ filters |

| GET | `/api/appointments/{id}` | Member | One of \*\*my\*\* appointments (404 otherwise) |

| POST | `/api/appointments` | Member | Book an appointment (201 / 400 / 404) |

| GET | `/api/reports/services?from=\&to=` | Admin | Number of appointments and revenue per service |



\### Example 1 – filtering services



\*\*Request\*\*

```http

GET /api/services?maxDuration=30\&maxPrice=450

```

\*\*Response – 200 OK\*\*

```json

\[

&#x20; { "id": 7, "name": "Eye Examination", "durationMinutes": 15, "price": 400.0, "veterinarians": \["Memi Ahmed"] },

&#x20; { "id": 2, "name": "Vaccination", "durationMinutes": 15, "price": 350.0, "veterinarians": \["Memi Ahmed", "Ramzi Ali"] }

]

```



\### Example 2 – booking an appointment



\*\*Request\*\* (logged in as a member)

```http

POST /api/appointments

Content-Type: application/json



{ "petId": 3, "serviceId": 1, "veterinarianId": 1, "startTime": "2026-12-21T10:00:00" }

```

\*\*Response – 201 Created\*\* (header `Location: /api/appointments/5`)

```json

{

&#x20; "id": 5,

&#x20; "startTime": "2026-12-21T10:00:00",

&#x20; "durationMinutes": 30,

&#x20; "price": 500.0,

&#x20; "status": "Pending",

&#x20; "petName": "Snow",

&#x20; "serviceName": "Examination",

&#x20; "veterinarianName": "Memi Ahmed",

&#x20; "examinationNote": null

}

```

\*\*The same request again – 400 Bad Request\*\*

```text

This time conflicts with another appointment of Memi Ahmed (10:00-10:30).

```



\### Example 3 – report (Admin)



\*\*Request\*\*

```http

GET /api/reports/services

```

\*\*Response – 200 OK\*\* (example)

```json

\[

&#x20; { "serviceName": "Vaccination", "appointmentCount": 1, "revenue": 350.0 },

&#x20; { "serviceName": "Examination", "appointmentCount": 3, "revenue": 0.0 }

]

```

Revenue counts only \*\*completed\*\* appointments. Rejected and cancelled appointments are not counted.



\## 6. MCP Server



The MCP endpoint is \*\*`POST /mcp`\*\* (Streamable HTTP). It is protected: without a valid

\*\*Bearer token\*\* the answer is `401`. Every tool knows the user from the token, so a user can only

see and book for \*\*their own pets\*\*. The tools use the same service layer as the website and the API.



| Tool | Reads / Writes | Description |

|---|---|---|

| `klinik\_bilgisi` | reads | Services and veterinarians with their ids and working hours |

| `uygun\_saatler` | reads | Free start times of a vet for a service on a date (uses the service duration and existing appointments) |

| `asi\_takvimi` | reads | Vaccination schedule of \*\*my\*\* pets (upcoming / overdue) |

| `randevu\_olustur` | \*\*writes\*\* | Books an appointment for one of \*\*my\*\* pets (status Pending) |



\### How to test with MCP Inspector



1\. Run the project.

2\. Get a token: `POST /api/auth/login` with `{ "email": "jory@test.com", "password": "abc123" }` → `accessToken`.

3\. Start the inspector (local development certificate):

&#x20;  ```bash

&#x20;  set NODE\_TLS\_REJECT\_UNAUTHORIZED=0

&#x20;  npx @modelcontextprotocol/inspector

&#x20;  ```

4\. Add a server: transport \*\*Streamable HTTP\*\*, URL `https://localhost:7234/mcp`,

&#x20;  custom header `Authorization: Bearer <accessToken>`, then connect.



\*\*The four tools in MCP Inspector\*\*

!\[MCP tools](docs/screenshots/mcp-tools.png)



\*\*Calling `randevu\_olustur` (booking from the MCP client)\*\*

!\[MCP booking](docs/screenshots/mcp-booking.png)



\## 7. How to Run



```bash

git clone https://github.com/WeiamQ/VetClinic.git

cd VetClinic/VetClinic

dotnet run

```



The SQLite database (`app.db`) is created automatically at the first start (migrations are applied),

and demo data is added. There are no passwords or API keys in the repository.



\### Demo accounts



| Role | E-mail | Password |

|---|---|---|

| Admin | b231200577@sakarya.edu.tr | sau |

| Veterinarian | memi@vetclinic.com | vet123 |

| Veterinarian | ramzi@vetclinic.com | vet123 |

| Veterinarian | layla@vetclinic.com | vet123 |

| Veterinarian | omer@vetclinic.com | vet123 |

| Member | mohammed@test.com | abc123 |

| Member | jory@test.com | abc123 |

