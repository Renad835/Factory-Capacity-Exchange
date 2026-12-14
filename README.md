\# Factory Capacity Exchange



A B2B Manufacturing Marketplace Connecting Businesses with Available Factory Capacity.



\## Overview



Factory Capacity Exchange is a web-based B2B marketplace designed to connect companies looking for manufacturing services with factories and workshops that have available production capacity.



The platform helps businesses submit manufacturing requests, receive quotations from factories, compare offers, and manage orders through a centralized system.



It aims to improve the utilization of unused manufacturing capacity and simplify collaboration between businesses and manufacturers.



\## Key Features



\### Company

\- Register and manage company profiles.

\- Create and manage manufacturing requests.

\- Browse manufacturing categories.

\- Receive and review factory quotations.

\- Accept quotations and manage orders.

\- Communicate with factories.

\- Upload and manage request files.

\- Rate completed orders.



\### Factory

\- Register and manage factory profiles.

\- Submit factory verification requests.

\- Manage machines and machine availability.

\- Browse open manufacturing requests.

\- Submit and manage quotations.

\- Track orders and update production status.

\- Communicate with companies.



\### Admin

\- Monitor platform activity.

\- Review and approve factory verification requests.

\- Manage users and platform operations.



\### Shared Features

\- Authentication and role-based authorization.

\- Notifications.

\- Messaging.

\- File management.

\- Order tracking.

\- Ratings and reviews.



\## Technologies Used



\### Backend

\- ASP.NET Core Web API

\- C#

\- .NET 10

\- Entity Framework Core

\- SQL Server

\- JWT Authentication



\### Frontend

\- ASP.NET Core MVC

\- Razor Views

\- HTML

\- CSS

\- JavaScript

\- Bootstrap



\### Tools

\- Visual Studio

\- SQL Server Management Studio

\- Swagger / OpenAPI

\- Git \& GitHub



\## Project Architecture



The solution contains two main projects:



```text

Factory-Capacity-Exchange/

│

├── factorycapacityexchange/

│   └── ASP.NET Core Web API

│

├── FactoryCapacityExchange.MVC/

│   └── ASP.NET Core MVC Frontend

│

├── factorycapacityexchange.slnx

└── README.md

```



The MVC application communicates with the Web API, while the API handles business logic, authentication, and database operations.



\## Getting Started



\### Prerequisites



\- .NET 10 SDK

\- SQL Server

\- SQL Server Management Studio (SSMS)

\- Visual Studio 2022 or a compatible IDE



\### 1. Clone the Repository



```bash

git clone https://github.com/YOUR\_USERNAME/Factory-Capacity-Exchange.git

cd Factory-Capacity-Exchange

```



\### 2. Configure the Database



Create a SQL Server database named:



```text

FactoryCapacityExchange

```



Configure the database connection string using ASP.NET Core User Secrets.



From the repository root, run:



```powershell

dotnet user-secrets set "ConnectionStrings:FactoryDatabase" "YOUR\_CONNECTION\_STRING" --project .\\factorycapacityexchange\\factorycapacityexchange.csproj

```



\### 3. Configure JWT



Set your own JWT signing key using User Secrets:



```powershell

dotnet user-secrets set "Jwt:SigningKey" "YOUR\_BASE64\_SIGNING\_KEY" --project .\\factorycapacityexchange\\factorycapacityexchange.csproj

```



The API also uses the configured JWT issuer and audience from its application settings.



\### 4. Configure the MVC API URL



Set the API base URL in the MVC development configuration:



```json

{

&#x20; "Api": {

&#x20;   "BaseUrl": "https://localhost:7202/"

&#x20; }

}

```



Use the actual API URL configured on your machine if it differs.



\### 5. Run the API



```powershell

dotnet run --project .\\factorycapacityexchange\\factorycapacityexchange.csproj

```



Swagger is available in the API development environment.



\### 6. Run the MVC Application



Open another terminal and run:



```powershell

dotnet run --project .\\FactoryCapacityExchange.MVC\\FactoryCapacityExchange.MVC.csproj

```



Open the MVC URL displayed in the terminal.



\## Security Notes



\- Sensitive configuration values are not committed to source control.

\- JWT signing keys and database connection strings should be configured locally using User Secrets or secure environment variables.

\- Development-specific settings are excluded from Git.



\## Project Purpose



Factory Capacity Exchange aims to make manufacturing collaboration more accessible by connecting businesses with available production resources, helping factories utilize unused capacity, and simplifying the quotation and order management process.



\---



\*\*Factory Capacity Exchange — Connecting Businesses with Manufacturing Capacity.\*\*

