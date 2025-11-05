# Evenzaa - College Event Management System

A comprehensive web-based Event Management System for colleges/universities/schools with role-based access control.

## Tech Stack

### Frontend
- React 18 with JavaScript
- React Router for navigation
- Axios for API calls
- Tailwind CSS for styling
- Vite as build tool

### Backend
- ASP.NET Core Web API
- SQL Server with Entity Framework Core
- JWT Authentication
- BCrypt for password hashing

## Project Structure

```
evenzaa/
├── server/          # ASP.NET Core Web API
│   ├── Controllers/
│   ├── Models/
│   ├── DTOs/
│   ├── Services/
│   ├── Data/
│   └── Program.cs
└── client/          # React Frontend
    ├── src/
    │   ├── components/
    │   ├── pages/
    │   ├── context/
    │   ├── services/
    │   └── App.jsx
    └── package.json
```

## Features

### Role-Based Access Control
- **Admin**: Manage users, approve events, view analytics, generate reports
- **Organizer**: Create/edit events, manage registrations, view analytics
- **Attendee**: Browse events, register/unregister, view personal dashboard

### Key Functionalities
- JWT-based authentication
- Event management (CRUD operations)
- Registration system with approval workflow
- Notifications system
- Search and filter events
- Responsive UI design
- Real-time statistics and analytics

## Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server (LocalDB or full instance)
- Node.js 18+ and npm/yarn

### Backend Setup

1. Navigate to the server directory:
```bash
cd server
```

2. Update `appsettings.json` with your SQL Server connection string:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Your-SQL-Server-Connection-String"
  },
  "Jwt": {
    "Key": "YourSuperSecretKeyThatIsAtLeast32CharactersLong123456789",
    "Issuer": "EventManagementAPI",
    "Audience": "EventManagementAPI"
  }
}
```

3. Restore packages and run:
```bash
dotnet restore
dotnet run
```

The API will be available at `http://localhost:5000`

### Frontend Setup

1. Navigate to the client directory:
```bash
cd client
```

2. Install dependencies:
```bash
npm install
# or
yarn install
```

3. Start the development server:
```bash
npm run dev
# or
yarn dev
```

The frontend will be available at `http://localhost:5173`

## API Endpoints

### Authentication
- `POST /api/auth/login` - User login
- `POST /api/auth/register` - User registration

### Events
- `GET /api/events` - Get all events (with filters)
- `GET /api/events/{id}` - Get event details
- `POST /api/events` - Create event (Organizer/Admin)
- `PUT /api/events/{id}` - Update event (Organizer/Admin)
- `DELETE /api/events/{id}` - Delete event (Organizer/Admin)
- `POST /api/events/{id}/approve` - Approve event (Admin)
- `POST /api/events/{id}/reject` - Reject event (Admin)

### Registrations
- `POST /api/registrations` - Register for event (Attendee)
- `DELETE /api/registrations/{eventId}` - Unregister (Attendee)
- `GET /api/registrations/my` - Get my registrations (Attendee)
- `GET /api/registrations/event/{eventId}` - Get event registrations (Organizer/Admin)
- `PUT /api/registrations/{id}/approve` - Approve registration
- `PUT /api/registrations/{id}/reject` - Reject registration
- `POST /api/registrations/{id}/checkin` - Check in participant

### Users (Admin Only)
- `GET /api/users` - Get all users
- `GET /api/users/{id}` - Get user details
- `POST /api/users` - Create user
- `POST /api/users/bulk` - Bulk create users
- `PUT /api/users/{id}` - Update user
- `DELETE /api/users/{id}` - Delete user
- `GET /api/users/analytics` - Get analytics

### Notifications
- `GET /api/notifications` - Get notifications
- `PUT /api/notifications/{id}/read` - Mark as read
- `PUT /api/notifications/read-all` - Mark all as read
- `GET /api/notifications/unread-count` - Get unread count

## Default Credentials

After running the backend for the first time, you'll need to create users. You can use the Admin endpoint or register through the API.

To create an admin user, you can use the API directly:
```bash
POST /api/users
{
  "name": "Admin",
  "email": "admin@evenzaa.com",
  "password": "Admin123!",
  "role": "Admin"
}
```

## Development Notes

- JWT tokens are stored in localStorage
- Tokens expire after 7 days
- All API requests include the JWT token in the Authorization header
- The database is created automatically on first run
- CORS is configured to allow requests from `http://localhost:5173` and `http://localhost:3000`

## License

This project is open source and available under the MIT License.

