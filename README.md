# Inventory Management System

A full-stack inventory management application built with **Angular 22**, **ASP.NET Core Web API (.NET 10)**, and **PostgreSQL**.

The system is designed to manage products, warehouses, branches, inventory balances, and stock operations. Its backend follows a layered architecture with separate Controllers, Services, Repositories, and Data Access components.

## Key Features

### 1. Authentication and Authorization
- User registration and authentication.
- JWT-based authentication.
- Role-based access control.
- Supports `ADMIN`, `MANAGER`, and `STAFF` roles.

### 2. Product Management
- Product and category management.
- Product information and inventory-related data.
- Product validation and SKU uniqueness.

### 3. Warehouse and Branch Management
- Warehouse and branch management.
- Warehouse locations and branch assignments.
- Inventory organization across warehouse locations.

### 4. Inventory and Stock Management
- Inventory balance tracking by product and location.
- Stock In, Stock Out, and Adjustment operations.
- Internal stock transfers.
- Partial transfer dispatch and receiving.
- Stock movement posting and reversal.
- Stock movement reference number generation.

### 5. Stock Reservation
- Stock reservation management.
- Reservation status tracking.
- Reservation and inventory-related business rules.

### 6. Stock Reconciliation
- Stock reconciliation management.
- Reconciliation items and status tracking.
- Reference number generation for reconciliation records.

## Technology Stack

| Area | Technologies |
|---|---|
| Frontend | Angular 22, TypeScript, HTML, CSS |
| Backend | C#, ASP.NET Core Web API (.NET 10) |
| Data Access | Entity Framework Core |
| Database | PostgreSQL |
| Authentication | JWT |
| Testing | xUnit, ASP.NET Core integration testing |
| API Testing | Postman |
| Version Control | Git and GitHub |

## Architecture

The backend uses a layered architecture to separate application responsibilities.

```text
InventoryManagementSystem/
â”‚
â”œâ”€â”€ backend/
â”‚   â”œâ”€â”€ Controllers/       # HTTP API endpoints
â”‚   â”œâ”€â”€ Services/          # Business logic
â”‚   â”œâ”€â”€ Repositories/      # Data access operations
â”‚   â”œâ”€â”€ Data/              # AppDbContext
â”‚   â”œâ”€â”€ DTOs/              # Data transfer objects
â”‚   â”œâ”€â”€ Models/            # Domain and entity models
â”‚   â”œâ”€â”€ Exceptions/        # Exception handling
â”‚   â””â”€â”€ Migrations/        # Database migrations
â”‚
â”œâ”€â”€ backend.Tests/
â”‚   â”œâ”€â”€ Infrastructure/    # Integration test infrastructure
â”‚   â””â”€â”€ *Tests.cs          # API and service tests
â”‚
â”œâ”€â”€ frontend/              # Angular application
â”‚
â””â”€â”€ README.md
```

## Database and Data Integrity

- PostgreSQL is used as the primary relational database.
- Entity Framework Core manages database access and migrations.
- Inventory balances are organized by product and warehouse location.
- Stock operations use database transactions and locking mechanisms to help protect inventory consistency during concurrent operations.
- Integration tests use a dedicated test database.

## Getting Started

### Prerequisites

Install the following tools:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js](https://nodejs.org/)
- [PostgreSQL](https://www.postgresql.org/)
- [Git](https://git-scm.com/)

### 1. Clone the repository

```powershell
git clone https://github.com/lyhengsymeng-create/InventoryManagementSystem.git

cd InventoryManagementSystem
```

### 2. Configure the Backend

Configure the PostgreSQL connection string and required application settings using the supported configuration or environment-variable approach.

Do not commit real database credentials, JWT secrets, or other sensitive configuration values.

### 3. Run the Backend

From the project root:

```powershell
cd backend

dotnet restore

dotnet build

dotnet run
```

The API address and port are provided by the application when it starts.

### 4. Run the Frontend

Open a separate terminal from the project root:

```powershell
cd frontend

npm install

npm start
```

Open the local URL printed by Angular in the terminal.

### 5. Run Automated Tests

Configure the following environment variable with a dedicated PostgreSQL test database:

```text
INVENTORY_TEST_CONNECTION_STRING
```

The test infrastructure is designed to protect databases by checking that the target database name is exactly:

```text
inventory_management_integration_test
```

From the project root, run:

```powershell
dotnet test .\backend.Tests\backend.Tests.csproj
```

**Important:** Never use a production or important development database for integration tests.

## Testing

The backend test project includes:

- Authentication API and service tests.
- Product API and service tests.
- Branch API tests.
- Warehouse API and service tests.
- Stock movement API tests.
- Stock reservation API tests.
- Stock reconciliation API tests.
- Test database safety tests.

The project uses automated integration testing to verify API behavior and important application workflows.

## Security Practices

- JWT-based authentication and role-based authorization.
- Input validation for important business operations.
- Sensitive configuration values are kept outside source control.
- Dedicated database configuration for integration testing.
- Database transactions and locking for inventory-related operations.

This section describes implemented application practices; it is not a claim that the application has completed an independent security audit.

## Project Status

This project is an ongoing portfolio and software engineering project.

The backend, frontend, warehouse foundation, stock operations, reservations, and reconciliation features have been implemented and tested locally.

**Deployment and production operational readiness are not claimed.**

## Future Improvements

- CI/CD automation.
- Cloud deployment and production configuration.
- API documentation and usage examples.
- Additional monitoring and logging.
- Frontend screenshots and user documentation.

## Author

**Lyheng Symeng**

Computer Science Student
Royal University of Phnom Penh (RUPP), Cambodia

- **GitHub:** [lyhengsymeng-create](https://github.com/lyhengsymeng-create)
- **Portfolio:** [lyhengsymeng-portfolio.vercel.app](https://lyhengsymeng-portfolio.vercel.app)
