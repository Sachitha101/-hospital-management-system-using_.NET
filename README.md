---

# 🏥 AyurCare — WinForms Hospital Management App

A desktop-based hospital/clinic management system built with **C# and WinForms**, featuring custom UI components, EF Core integration, and demo-ready authentication.

---

## ⚙️ Tech Stack Overview

| Layer            | Details                                                                 |
|------------------|-------------------------------------------------------------------------|
| 💻 UI            | Classic WinForms + GDI+ drawing (rounded panels, custom controls)       |
| 🧠 Language       | C# 14, targeting `.NET 10.0-windows7.0`                                 |
| 🗃️ Data Access    | Entity Framework Core 9.0.0 + SQL Server (.mdf local DB)                |
| 🧾 Settings       | JSON-based persistence via `System.Text.Json`                           |
| 🎨 Graphics       | Custom illustrations, logo controls, rounded rectangle helpers          |
| 🧰 Utilities      | CSV export, inline prompt dialog, master–detail Employee admin          |

---

## 🧪 Compatibility Notes

| Target Runtime | Action Required |
|----------------|-----------------|
| .NET 10        | ✅ Default target |
| .NET 9 / 8     | 🔧 Retarget in `.csproj` or Visual Studio<br>🔄 Update EF Core versions<br>🧪 Run smoke tests |

> Project file: `Win Forms App.csproj`  
> TargetFramework: `<TargetFramework>net10.0-windows7.0</TargetFramework>`

---

## 🔐 Authentication Paths

| Type         | Description                                                                 |
|--------------|-----------------------------------------------------------------------------|
| 🧑‍💼 Real Users | Stored in DB (`AppUser`) — passwords currently in plain text (⚠️ demo only) |
| 🧪 Demo Users | Fallback credentials in `LoginForm.TryLogin()`                             |

### Demo Credentials

| Role   | Username | Password     |
|--------|----------|--------------|
| Admin  | ADMIN    | Admin1234    |
| Doctor | DOCTOR   | Doctor1234   |
| Nurse  | NURSE    | Nurse1234    |

> 🔍 Defined in `LoginForm.cs` → `TryLogin()`  
> 🔧 Editable via `EmployeeForm.cs`

---

## 🔒 Security Recommendations

- ❌ Avoid plain-text passwords — use salted hashing (e.g., PBKDF2, Argon2)
- 🔐 Consider ASP.NET Core Identity for production
- 🧹 Remove fallback credentials before deployment
- 🔐 Encrypt settings or restrict access to `.mdf` files
- 📦 Audit EF Core versions for security updates

---

## 📁 Key Files & Structure

| File                          | Purpose                                           |
|-------------------------------|---------------------------------------------------|
| `Win Forms App.csproj`        | Target framework + EF Core package references     |
| `LoginForm.cs`                | Fallback login logic                              |
| `Admin\EmployeeForm.cs`       | CRUD for `AppUser`, CSV export, password reset    |
| `Data\AppUser.cs`             | User entity definition                           |
| `Data\EmployeesContext.cs`    | EF Core `DbContext`                              |
| `SettingsStore.cs`            | JSON-based settings + login history persistence   |

---

## 🚀 Getting Started

1. Clone the repo  
2. Open in Visual Studio  
3. Build and run the project  
4. Use demo credentials or create new users via Employee admin panel

---
