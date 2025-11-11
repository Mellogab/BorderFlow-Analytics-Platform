# Frontex BorderFlow Analytics Platform

## 📋 About the Project

The **Frontex BorderFlow Analytics Platform** is a border control data analytics solution that implements a complete ETL (Extract, Transform, Load) pipeline with Clean Architecture and asynchronous processing.

The system processes border crossing data (entries and exits), automatically detects irregularities, and exposes analytical APIs for metrics visualization and dashboards.

## 🏗️ Project Architecture

```
Frontex Challenge/
├── Frontex/                          # Main API (ASP.NET Core)
│   ├── Controllers/                  # REST API Controllers
│   │   ├── BorderFlowController.cs   # /api/analytics/border-flow
│   │   └── RiskController.cs         # /api/analytics/risk-overview
│   └── Program.cs                    # Application configuration
│
├── Frontex.Core/                     # Domain/Application Layer
│   └── Queries/                      # CQRS - Query Handlers
│       ├── Border/                   # Border Flow Analytics
│       │   ├── GetBorderFlowOverviewQueryHandler.cs
│       │   └── Contracts/            # DTOs (without PKs)
│       └── Risk/                     # Risk Analytics
│           ├── GetRiskOverviewQueryHandler.cs
│           └── Contracts/
│
├── Frontex.Infrastructure/           # Infrastructure Layer
│   ├── EntityFramework/              # EF Core InMemory
│   │   ├── FrontexDbContext.cs       # DbContext with Star Schema
│   │   └── Entities/                 # Dimensional model entities
│   │       ├── DateDimension.cs      # Time Dimension
│   │       ├── CountryDimension.cs   # Country Dimension
│   │       ├── CheckpointDimension.cs# Checkpoint Dimension
│   │       ├── EventTypeDimension.cs # Event Type Dimension
│   │       ├── PassengerDimension.cs # Passenger Dimension
│   │       └── FactBorderActivity.cs # Fact Table
│   └── Jobs/                         # Background Jobs
│       ├── ExtractTransformAndLoadBorderControlDataRecurringJob.cs
│       ├── JobMappings.cs            # CSV -> Entities mapping
│       └── Contracts/
│
├── Frontex.Tests/                    # Unit Tests
│   └── Jobs/                         # ETL Tests
│       ├── CsvParsingTests.cs        # 5 parsing tests
│       └── JobMappingsTests.cs       # 8 mapping tests
│
└── BorderControlDataSource/          # Data Source
    └── BorderControl_2025.csv        # CSV file with data
```

## 🗄️ Data Model - Star Schema

The project implements a **Star Schema** optimized for OLAP analytics:

```
                           ┌──────────────────────┐
                           │   DateDimension      │
                           ├──────────────────────┤
                           │ PK DateKey (int)     │
                           │    Date              │
                           │    Year              │
                           │    Month             │
                           │    Day               │
                           │    DayOfWeek         │
                           └──────────────────────┘
                                       │
                                       │
┌──────────────────────┐              │              ┌──────────────────────┐
│  CountryDimension    │              │              │  EventTypeDimension  │
├──────────────────────┤              │              ├──────────────────────┤
│ PK CountryId (AI)    │              │              │ PK EventTypeId (AI)  │
│    CountryKey        │              │              │    EventTypeKey      │
│    CountryName       │              │              │    EventTypeName     │
│    CountryCode       │              │              └──────────────────────┘
└──────────────────────┘              │                         │
            │                         │                         │
            │                         │                         │
            │              ┌──────────▼──────────┐              │
            └──────────────┤ FactBorderActivity  ├──────────────┘
                           ├─────────────────────┤
                           │ PK ActivityId (AI)  │
                           │    SourceActivityId │
                           │ FK PassengerId      │
                           │ FK DateKey          │
                           │ FK CountryId        │
                           │ FK CheckpointId     │
                           │ FK EventTypeId      │
                           │    Quantity         │
                           └─────────────────────┘
                                       │
                                       │
                    ┌──────────────────┴────────┐
                    │                           │
         ┌──────────▼──────────┐     ┌──────────▼──────────────┐
         │ CheckpointDimension │     │  PassengerDimension     │
         ├─────────────────────┤     ├─────────────────────────┤
         │ PK CheckpointId (AI)│     │ PK PassengerId (AI)     │
         │    CheckpointKey    │     │    PassportId (BK)      │
         │    CheckpointName   │     │    FullName             │
         │    Latitude         │     │    DateOfBirth          │
         │    Longitude        │     │    Nationality          │
         └─────────────────────┘     └─────────────────────────┘

Legend:
  PK = Primary Key
  FK = Foreign Key
  AI = Auto-Increment Surrogate Key
  BK = Business Key (indexed, non-unique)
```

### 📊 Star Schema Characteristics

- **1 Fact Table**: `FactBorderActivity` - Stores border activity metrics
- **5 Dimension Tables**: Date, Country, Checkpoint, EventType, Passenger
- **Surrogate Keys**: All dimensions use auto-increment integer PKs for performance
- **Business Keys**: Original CSV keys (PassportId, CountryKey, etc.) stored for lookup/reference
- **Denormalization**: Dimensions have **NO relationships with each other** (only with Fact)
- **Optimized for Analytical Queries**: Star schema enables simple joins and fast read performance
- **Idempotent ETL**: Job can run multiple times - dimensions are reused, facts are always new

## 🔄 ETL Process (Extract, Transform, Load)

### Asynchronous Job Flow

```
┌─────────────────────────────────────────────────────────────────┐
│  Hangfire Recurring Job (Cron: * * * * * - Every minute)       │
└────────────────────────────────┬────────────────────────────────┘
                                 │
                                 ▼
                    ┌────────────────────────┐
                    │  1. EXTRACT            │
                    │  ─────────────────     │
                    │  • Read CSV from folder│
                    │  • Remove quotes       │
                    │  • Validate content    │
                    └───────────┬────────────┘
                                │
                                ▼
                    ┌────────────────────────┐
                    │  2. TRANSFORM          │
                    │  ─────────────────     │
                    │  • Parse CSV → Objects │
                    │  • Map to Entities     │
                    │  • Create Dimensions   │
                    │  • Create Facts        │
                    └───────────┬────────────┘
                                │
                                ▼
                    ┌────────────────────────┐
                    │  3. LOAD               │
                    │  ─────────────────     │
                    │  • Batch processing    │
                    │  • Upsert Dimensions   │
                    │  • Insert Facts        │
                    │  • SaveChanges         │
                    │  • Clear Tracker       │
                    └────────────────────────┘
```

### Implementation Details

#### **Extract** (`ReadCsvContentAsync`)
```csharp
// Reads CSV file from BorderControlDataSource folder
// Navigates one level up from application directory
var solutionRoot = Directory.GetParent(Directory.GetCurrentDirectory())?.FullName;
var csvPath = Path.Combine(solutionRoot, "BorderControlDataSource", "BorderControl_2025.csv");
var content = await File.ReadAllTextAsync(csvPath);
```

#### **Transform** (`MapDataFromString`)
```csharp
// Clean CSV (remove extra quotes)
var lines = content.Split(newlines, RemoveEmptyEntries);
var cleanedLines = lines.Select(line => line.Trim('"'));
var cleanedContent = string.Join(NewLine, cleanedLines);

// Parse with CsvHelper
var config = new CsvConfiguration(InvariantCulture) {
    HasHeaderRecord = true,
    MissingFieldFound = null,  // Tolerant to missing fields
    HeaderValidated = null,     // Don't validate headers
    TrimOptions = Trim,
    BadDataFound = null
};

var records = reader.GetRecords<BorderFlowAnalyticsRecord>().ToList();
```

#### **Load** (Optimized Batch Processing)
```csharp
const int batchSize = 100;

for (int i = 0; i < records.Count; i += batchSize) {
    var batch = records.Skip(i).Take(batchSize);

    // Step 1: Load existing dimensions into cache (bulk query)
    var existingPassengers = await dbContext.PassengerDimensions
        .Where(p => passportIds.Contains(p.PassportId))
        .ToDictionaryAsync(p => p.PassportId, p => p.PassengerId);

    // Step 2: Add only NEW dimensions
    foreach (var record in batch) {
        if (!existingPassengers.ContainsKey(record.PassportId)) {
            dbContext.PassengerDimensions.Add(new PassengerDimension { ... });
        }
    }

    // Step 3: Save dimensions to get auto-generated IDs
    await dbContext.SaveChangesAsync();

    // Step 4: Create Facts with surrogate key FKs
    foreach (var record in batch) {
        var fact = new FactBorderActivity {
            PassengerId = existingPassengers[record.PassportId],
            CountryId = existingCountries[record.CountryKey],
            // ... (ActivityId is auto-increment)
        };
        dbContext.FactBorderActivities.Add(fact);
    }

    await dbContext.SaveChangesAsync();
    dbContext.ChangeTracker.Clear();  // Free memory
}
```

### ⏱️ Asynchronous Processing with Hangfire

**Hangfire** is used to orchestrate the ETL job in the background:

```csharp
// Configuration in Program.cs
services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseMemoryStorage());

services.AddHangfireServer();

// Recurring Job scheduling
RecurringJob.AddOrUpdate<IExtractTransformAndLoadBorderControlDataRecurringJob>(
    "extract-transform-and-load-border-control-data-recurring-job",
    job => job.HandleAsync(),
    "* * * * *");  // Runs every minute
```

**Features**:
- ✅ **Background Execution**: Doesn't block HTTP requests
- ✅ **Automatic Retry**: Up to 2 attempts on failure
- ✅ **Concurrent Execution Control**: `[DisableConcurrentExecution(30)]`
- ✅ **Web Dashboard**: `https://localhost:7288/hangfire` for monitoring
- ✅ **Persistence**: Uses MemoryStorage (can be SQL Server in production)

## 🧠 Automatic Irregular Crossing Detection

The system **dynamically calculates** irregular crossings instead of relying on a CSV column:

### Detection Logic

```csharp
// For each passenger in each country
var activities = groupBy(PassportId, CountryKey)
    .OrderBy(Date);

var entries = activities.Where(type == "Entry");
var exits = activities.Where(type == "Exit");

// Case 1: More entries than exits
if (entries.Count > exits.Count)
    irregularities.Add(unmatchedEntries);

// Case 2: More exits than entries
if (exits.Count > entries.Count)
    irregularities.Add(unmatchedExits);

// Case 3: Wrong sequence (Entry→Entry or Exit→Exit)
for (i = 0; i < activities.Count - 1; i++)
    if (activities[i].Type == activities[i+1].Type)
        irregularities.Add(activities[i+1]);
```

### Examples of Detected Irregularities

| Passenger | Country | Sequence | Irregularity |
|------------|------|-----------|----------------|
| P1234567 | Portugal | Entry → Entry | 2nd Entry without Exit |
| P2345678 | Spain | Exit | Exit without prior Entry |
| P3456789 | Portugal | Entry → ... | Entry without corresponding Exit |

## 🔌 API Endpoints

### 1. Border Flow Overview
```
GET /api/analytics/border-flow
```

**Response**:
```json
{
  "summary": {
    "totalEntries": 12,
    "totalExits": 8,
    "totalIrregularCrossings": 4,
    "totalActivities": 20
  },
  "timeSeriesData": [
    {
      "date": "2025-11-01T00:00:00",
      "entries": 2,
      "exits": 1,
      "irregularCrossings": 1,
      "totalActivities": 3
    }
  ],
  "countryRanking": [...],
  "checkpointRanking": [...]
}
```

### 2. Risk Overview
```
GET /api/analytics/risk-overview
```

**Response**:
```json
{
  "summary": {
    "totalRiskEvents": 5,
    "totalIrregularCrossings": 4,
    "riskScore": 45.67,
    "riskLevel": "High"
  },
  "eventsByType": [...],
  "riskByCountry": [...]
}
```

### 3. Swagger UI
```
https://localhost:7288/swagger
```

### 4. Hangfire Dashboard
```
https://localhost:7288/hangfire
```

## ⚙️ Technologies Used

| Technology | Version | Usage |
|------------|--------|-----|
| .NET | 9.0 | Main framework |
| ASP.NET Core | 9.0 | Web API |
| Entity Framework Core | 9.0.9 | ORM + InMemory DB |
| Hangfire | Latest | Background Jobs |
| CsvHelper | Latest | CSV Parsing |
| SimpleSoft.Mediator | Latest | CQRS Pattern |
| xUnit | 2.9.2 | Unit Testing |
| FluentAssertions | 6.12.2 | Assertions |
| Swagger/OpenAPI | Latest | API Documentation |

## 🧪 Unit Tests

The project has **13 tests** covering the ETL pipeline:

```bash
dotnet test
```

**Results**:
```
✅ CsvParsingTests (5 tests)
   - MapDataFromString_WithValidCsv_ShouldParseCorrectly
   - MapDataFromString_WithIrregularCrossing_ShouldParseCorrectly
   - MapDataFromString_WithRiskEvent_ShouldParseCorrectly
   - MapDataFromString_WithMultipleRecords_ShouldParseAll
   - MapDataFromString_WithEmptyContent_ShouldReturnEmpty

✅ JobMappingsTests (8 tests)
   - ToPassengerDimension_ShouldMapCorrectly
   - ToDateDimension_ShouldMapCorrectly
   - ToCountryDimension_ShouldMapCorrectly
   - ToCheckpointDimension_ShouldMapCorrectly
   - ToEventTypeDimension_ShouldMapCorrectly
   - ToFactBorderActivity_ShouldMapCorrectly
   - ToAllEntities_ShouldMapAllEntitiesCorrectly
   - ToAllEntities_WithIrregularCrossing_ShouldMapCorrectly

Total: 13 tests | 13 passed ✅ | 0 failed
```

## 🚀 How to Run

### 1. Prerequisites
- .NET 9.0 SDK
- Visual Studio 2022 or VS Code

### 2. Run the Application
```bash
cd "Frontex Challenge/Frontex"
dotnet run
```

### 3. Access Services
- **API Swagger**: https://localhost:7288/swagger
- **Hangfire Dashboard**: https://localhost:7288/hangfire
- **Border Flow API**: https://localhost:7288/api/analytics/border-flow
- **Risk Overview API**: https://localhost:7288/api/analytics/risk-overview

### 4. Execute Job Manually
1. Access: https://localhost:7288/hangfire
2. Go to "Recurring Jobs"
3. Click "Trigger now" on the "extract-transform-and-load..." job

### 5. Run Tests
```bash
cd "Frontex Challenge/Frontex.Tests"
dotnet test --logger "console;verbosity=detailed"
```

## 📝 Implementation Notes

### CORS
CORS is enabled for development (`AllowAll` policy). In production, specify allowed origins:
```csharp
policy.WithOrigins("https://yourdomain.com")
```

### Database
Uses **EF Core InMemory** for development. For production, replace with SQL Server:
```csharp
services.AddDbContext<FrontexDbContext>(options =>
    options.UseSqlServer(connectionString));
```

### Performance
- ✅ Batch processing of 100 records
- ✅ `AsNoTracking()` for read-only queries
- ✅ `ChangeTracker.Clear()` after each batch
- ✅ Dimension upsert (avoids duplicates)

## 🎯 Future Improvements

- [ ] Implement caching with Redis
- [ ] Add pagination to APIs
- [ ] Implement date/country filters
- [ ] Add JWT authentication
- [ ] Migrate to SQL Server with optimized indexes
- [ ] Implement integration tests
- [ ] Add CI/CD pipeline
- [ ] Dockerize the application

## 📄 License

This project was developed as part of a technical challenge.

---

**Developed with ❤️ using Clean Architecture, CQRS, and Star Schema**
