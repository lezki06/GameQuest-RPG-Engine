# 🎮 GameQuest RPG Engine - Database Management System

![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)
![WPF](https://img.shields.io/badge/WPF-.NET-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![MySQL](https://img.shields.io/badge/MySQL-4479A1?style=for-the-badge&logo=mysql&logoColor=white)
![License](https://img.shields.io/badge/License-MIT-green.svg?style=for-the-badge)

A comprehensive **WPF Desktop application** integrated with a **MySQL database**, featuring a full RPG engine management system with real-time CRUD operations, item market transactions, equipment/inventory management, and advanced analytical SQL queries.

---

## 📌 Project Overview

**GameQuest RPG Engine** bridges object-oriented C# desktop interface design with relational database architecture. Built as a database management solution, it allows administrators to manage game entities (users, items, character stats) and enables players to interact with a dynamic game economy (purchasing items, equipping gear, balancing attributes).

---

## 🛠️ Key Features

- **🧙 Characters View:** Complete CRUD (Create, Read, Update, Delete) management for RPG characters, stat points, classes, and experience points.
- **🎒 Inventory & Equipment System:** Interactive gear management with dynamic attribute bonuses (STR, AGI, INT, HP, Mana) updated in real-time.
- **🛒 Market System:** Transactional marketplace for buying and selling items backed by MySQL database logs.
- **🛡️ Admin Panel:** Privileged user control panel for account authorization, item generation, and market listings.
- **📊 Advanced Analytical Queries:** 8 complex database queries utilizing `JOIN`s, aggregate functions, and SQL window functions for analytics.

---

## 🏗️ System Architecture & Diagrams

The project architecture and relational database designs are documented using Draw.io:

- **Entity-Relationship Diagram (ERD):** [`Updated_ER_Diagram_.drawio`](./Updated_ER_Diagram_.drawio)
- **Relational Schema:** [`Updated_Relational_Schema.drawio`](./Updated_Relational_Schema.drawio)

---

## 📂 Project Structure

```text
DATABASE FINAL REPORT/
├── .sql files/
│   ├── tablo1.sql                  # Database schema definition (DDL)
│   ├── insert1.sql                 # Initial seed data & item stat calculations
│   └── insert2.sql                 # Enemy data, market listings & character stat balancing
├── GameQuestApp/
│   ├── App.xaml / App.xaml.cs      # WPF Application entry point
│   ├── DatabaseManager.cs          # MySQL database connection helper & query execution
│   ├── MainWindow.xaml / .cs       # Main GUI logic & user interface panels
│   └── GameQuestApp.csproj         # Visual Studio C# Project File
├── RUN_GAME.bat                    # Shortcut execution script
├── Updated_ER_Diagram_.drawio       # Draw.io ER Diagram source
├── Updated_Relational_Schema.drawio# Draw.io Relational Schema source
├── .gitignore                      # Git ignore rules for .NET & Visual Studio
└── README.md                       # Technical documentation
```

---

## 🗄️ Database Setup (CRITICAL)

Before starting the application, initialize the MySQL database in the following order:

1. Launch **MySQL Workbench** (or your preferred SQL client) and connect to your local MySQL server.
2. **Execute Schema Creation:** Open and run [`tablo1.sql`](./.sql%20files/tablo1.sql). This creates the `gamequest_db` database schema and all table relations.
3. **Execute Core Data:** Open and run [`insert1.sql`](./.sql%20files/insert1.sql). This populates users, characters, items, and initial stat formulas.
4. **Execute Extended Data:** Open and run [`insert2.sql`](./.sql%20files/insert2.sql). This populates enemies, marketplace listings, and automatically balances character stats based on level formulas.

> ⚠️ **Database Credentials Notice:**  
> Update the MySQL connection string in [`GameQuestApp/DatabaseManager.cs`](./GameQuestApp/DatabaseManager.cs) if your local MySQL instance uses a custom password or port:
> ```csharp
> private string connectionString = "server=localhost;user=root;password=YOUR_PASSWORD;database=gamequest_db;port=3306";
> ```

---

## 🚀 Getting Started & How to Run

### Prerequisites
- **Visual Studio 2022** (with *.NET Desktop Development* workload enabled)
- **.NET 6.0 SDK** or later
- **MySQL Server 8.0+** (via XAMPP, WAMP, or standalone installer)

### Quick Run
1. Clone the repository:
   ```bash
   git clone https://github.com/YOUR_USERNAME/GameQuest-RPG-Engine.git
   ```
2. Open `GameQuestApp/GameQuestApp.csproj` (or solution file) in **Visual Studio**.
3. Restore NuGet packages (Right-click project -> **Restore NuGet Packages**).
4. Press `F5` or click **Start** to run the app.

---

## 🔑 Demo Test Credentials

| Role | Username | Password | Notes |
| :--- | :--- | :--- | :--- |
| **Admin** | `admin_user` | `hashed_pass123` | Full access to Admin Panel, user management, and item listings. |
| **Player** | `bloodMage663` | `1406` | Pre-loaded with 9,996 Gold for market & inventory testing. |

---

## 📜 License

Distributed under the MIT License. See `LICENSE` for more details.
