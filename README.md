# Medical Integration Demo

**A hands-on healthcare interoperability project built with C# and .NET 10.**

This repository explores how a hospital information system (HIS), radiology information system (RIS), imaging modality, and picture archiving and communication system (PACS) can exchange information using **HL7 v2, MLLP, DICOM, Modality Worklist (MWL), and Modality Performed Procedure Step (MPPS)**.

> **Status:** Educational prototype. HL7 order processing, RIS persistence, DICOM C-ECHO, database-backed MWL C-FIND, and MPPS N-CREATE/N-SET with SQLite persistence are implemented and tested. DICOM C-STORE and PACS image storage remain future work.
>
> **Data:** Use fictional test patients and orders only. This project is not intended for clinical use.

## Architecture

```mermaid
flowchart LR
    HIS[HIS / HL7 sender] -->|HL7 v2 over MLLP| Mirth[Mirth Connect]
    Mirth -->|MLLP| HL7[MedicalIntegrationDemo\nHL7 receiver]
    HL7 -->|Patients, orders, message IDs| DB[(SQLite RIS database)]
    CT[CT modality simulator\nDICOM client] -->|C-ECHO / MWL C-FIND| MWL[DicomMwlServer]
    MWL -->|EF Core read queries| DB
    MWL -->|MWL responses| CT
    CT -->|MPPS N-CREATE / N-SET| MWL
    MWL -->|MPPS status updates via EF Core| DB
    CT -.->|C-STORE: planned| PACS[Future PACS component]
```

### Implemented components

| Component | Responsibility | Status |
| --- | --- | --- |
| `MedicalIntegrationDemo` | Receive and process HL7 orders over MLLP, generate acknowledgements, persist RIS data | Implemented/tested |
| Mirth Connect | Route HL7 messages to the application | Configured/tested |
| SQLite RIS database | Store patients, imaging orders, processed HL7 messages, and performed procedure steps | Implemented/tested |
| `DicomMwlServer` | DICOM server supporting C-ECHO, MWL C-FIND, and MPPS N-CREATE/N-SET | Implemented/tested |
| `DicomEchoClient` | Exercise C-ECHO, date-filtered MWL C-FIND, MPPS N-CREATE, and N-SET | Implemented/tested |
| MPPS persistence | Link MPPS instances to RIS imaging orders and store procedure state | Implemented/tested |
| PACS / C-STORE | Receive and archive DICOM image instances | Planned |

## Technologies

- C# / .NET 10, Generic Host and dependency injection
- Entity Framework Core with SQLite
- fo-dicom for DICOM networking and datasets
- HL7 v2 over MLLP
- Mirth Connect (interface engine)
- Visual Studio 2026 Community for development

## HL7 order processing

The HL7 receiver accepts messages over MLLP and returns HL7 acknowledgements. The RIS persistence layer includes:

- `Patient`: source-system patient identifier, assigning authority, name, birth date and sex.
- `ImagingOrder`: placer/filler order identifiers, order control, procedure code and description, accession number, modality, scheduled date/time and scheduled procedure step ID.
- `ProcessedHl7Message`: tracks message identity and acknowledgement information to support idempotent processing.
- `PerformedProcedureStep`: stores an MPPS SOP Instance UID, linked RIS order, modality AE title, start/completion timestamps, and status.

The database enforces a unique patient identity on `(AssigningAuthority, PatientIdentifier)` and a unique processed-message identity on `(SendingApplication, SendingFacility, MessageControlId)`.

```mermaid
sequenceDiagram
    participant H as HIS / Sender
    participant M as Mirth Connect
    participant R as HL7 Receiver
    participant D as SQLite RIS
    H->>M: HL7 order (MLLP)
    M->>R: Forward HL7 message
    R->>D: Check message identity and persist order
    D-->>R: Result
    R-->>M: HL7 ACK
    M-->>H: Routed response (configuration-dependent)
```

## DICOM Modality Worklist

The DICOM server listens on a configurable port (used locally: **11112**) and negotiates the Verification and Modality Worklist Information Model - FIND SOP Classes. It supports Explicit VR Little Endian and Implicit VR Little Endian transfer syntaxes.

- **C-ECHO:** checks that the DICOM verification service responds successfully. It does not verify the RIS database.
- **C-FIND MWL:** queries scheduled imaging orders in SQLite, includes associated patient data, and returns one `Pending` response per matching order followed by a final `Success` response.
- **Implemented filters:** modality (`CT`, `MR`, etc.) and an exact scheduled date (`yyyyMMdd`). If either filter is omitted, that criterion is not applied.
- **Current limitations:** scheduled station AE title filtering, DICOM date ranges, more complete matching/validation, and production-grade error handling remain future work.

```mermaid
sequenceDiagram
    participant C as DICOM Client / Modality
    participant S as MWL Server
    participant D as RIS SQLite
    C->>S: Association request
    S-->>C: Association accepted
    C->>S: C-FIND (Modality=CT, Date=20261224)
    S->>D: Query scheduled orders and patients
    D-->>S: Matching records
    loop Each matching order
        S-->>C: C-FIND Pending + MWL dataset
    end
    S-->>C: C-FIND Success
    C->>S: Association release
    S-->>C: Release response
```

### Example local test data

The following **fictional** records were inserted for testing:

| Placer order | Accession number | Modality | Scheduled local date/time | SPS ID | Procedure |
| --- | --- | --- | --- | --- | --- |
| `ORD000457` | `ACC000457` | CT | 2026-12-24 09:00 | `SPS000457` | TAC Torax |
| `ORD000458` | `ACC000458` | CT | 2026-12-24 09:30 | `SPS000458` | TAC Torax |
| `ORD000459` | `ACC000459` | CT | 2026-12-24 10:00 | `SPS000459` | TAC Torax |

Example patient: `SILVA^JOAO`, patient ID `123456` (fictional).

### Verified behavior

| C-FIND criteria | Matching orders | Expected response pattern |
| --- | ---: | --- |
| Modality `CT`, date `20261224` | 3 | Three `Pending`, then `Success` |
| Modality `CT`, date `20261225` | 0 | `Success`, no `Pending` |
| Modality `MR` | 0 | `Success`, no `Pending` |

A C-ECHO request also returned `Success` during the local tests.

## DICOM MPPS (N-CREATE and N-SET)

The DICOM server also negotiates the **Modality Performed Procedure Step** SOP Class. This educational implementation reports the execution state of a scheduled imaging procedure; it does not transfer medical images.

- **N-CREATE:** the simulated modality sends a new MPPS SOP Instance UID, `IN PROGRESS` status, station AE title, and start date/time. The `ScheduledStepAttributesSequence` includes an accession number and requested/scheduled procedure identifiers. The server resolves the matching `ImagingOrder` and persists a `PerformedProcedureStep` before returning `Success`.
- **N-SET:** the client uses **the same MPPS SOP Instance UID** to change the procedure from `IN PROGRESS` to `COMPLETED` (or `DISCONTINUED`). The server updates the existing SQLite row and responds after persistence.
- **Persistence:** `MppsPersistenceService` uses `IDbContextFactory<RisDbContext>` to create a context per operation. The MPPS SOP Instance UID has a unique database index; the MPPS record has a foreign key to `ImagingOrder`.
- **Typed statuses:** `MppsStatus` is an enum in C#. A custom EF Core value converter stores the DICOM-defined strings (`IN PROGRESS`, `COMPLETED`, `DISCONTINUED`) in SQLite, preserving compatibility with existing records.

```mermaid
sequenceDiagram
    participant C as DICOM Client / Modality
    participant S as DicomMwlServer
    participant D as RIS SQLite
    C->>S: N-CREATE (MPPS UID, IN PROGRESS, scheduled step)
    S->>D: Find ImagingOrder by accession and insert MPPS
    D-->>S: Saved
    S-->>C: N-CREATE Success
    C->>S: N-SET (same MPPS UID, COMPLETED)
    S->>D: Update existing MPPS status and completion time
    D-->>S: Saved
    S-->>C: N-SET Success
```

**Verified local behavior:** N-CREATE returned `Success` and inserted a procedure associated with `ACC000459` / `ORD000459`; N-SET returned `Success` and updated that procedure to `COMPLETED`. The existing C-ECHO and C-FIND tests continued to succeed.

**Known limitations:** this is not a complete DICOM MPPS conformance implementation. The test payload is simplified; validation of required attributes and referenced scheduled steps, time-zone interpretation, repeat-request behavior, concurrency, detailed DICOM failure statuses, and recovery handling need further work. The current test generates a new MPPS UID on each run, so each run creates a separate procedure.

## Running the prototype

### Prerequisites

- .NET 10 SDK
- SQLite database created by the EF Core migrations
- fo-dicom and EF Core SQLite NuGet dependencies in the relevant projects
- Mirth Connect for the HL7 routing scenario

### 1. Configure the RIS database

The HL7 application and DICOM MWL server must point to **the same SQLite database file**. Configure each application's `appsettings.json` with a local path, for example:

```json
{
  "ConnectionStrings": {
    "RisDatabase": "Data Source=C:\\path\\to\\ris.db"
  }
}
```

Use your actual local path. Do not commit private credentials or real patient data. Apply EF Core migrations from the project that owns `RisDbContext` before starting the applications. The MWL server reads the existing database; it should not create a second one.

### 2. Start the DICOM server

Run `DicomMwlServer`. Its Generic Host starts `DicomServerWorker`, which creates the fo-dicom service using the configured port. In the tested setup, the server was on `127.0.0.1:11112`, with called AE title `MWL_SCP`.

### 3. Run the DICOM client

The separate client connects using calling AE title `CT_ROOM_1` and called AE title `MWL_SCP`. It sends C-ECHO and MWL C-FIND requests, then displays the patient, accession number, modality and scheduled procedure description returned in each `Pending` response.

To reproduce the tested query, request modality `CT` and set `ScheduledProcedureStepStartDate` to `20261224` inside `ScheduledProcedureStepSequence`.

### 4. Exercise the HL7 flow

Start the HL7 receiver and the configured Mirth Connect channel, then send a suitable HL7 order message through the channel. Check the ACK and the resulting `Patients`, `ImagingOrders`, and `ProcessedHl7Messages` tables. The HL7 listener was configured locally on `127.0.0.1:2575`; adapt this to your environment.

> **Note:** The exact project layout, launch profiles, package versions and Mirth channel configuration may vary. Review the checked-in project files before running the solution. The sample dates and records above are test fixtures, not live scheduling data.

#### 5. Verify MPPS persistence

After running the DICOM client, inspect `PerformedProcedureSteps` joined to `ImagingOrders` in the same SQLite database. Confirm that the new MPPS record is associated with accession `ACC000459`, has status `COMPLETED`, and has a completion timestamp. Do not reuse real patient data.

## Development roadmap

- [x] HL7 v2/MLLP receiver and acknowledgements
- [x] Mirth Connect routing test
- [x] SQLite persistence and message idempotency support
- [x] DICOM C-ECHO verification
- [x] Database-backed MWL C-FIND responses
- [x] MWL filtering by modality and exact scheduled date
- [ ] Add scheduled station AE title to RIS orders and filter MWL by equipment
- [ ] Improve MWL query validation, date ranges and error handling
- [ ] Populate scheduling fields through the HL7/RIS workflow rather than manual SQL updates
- [ ] Refactor shared RIS entities/context into a reusable library
- [x] Implement educational MPPS N-CREATE/N-SET with RIS-linked SQLite persistence
- [ ] Harden MPPS validation, idempotency, concurrency, and DICOM error handling
- [ ] Implement C-STORE and a minimal educational image archive
- [ ] Add automated integration tests, logging and failure/recovery scenarios

## Key concepts

| Term | Meaning |
| --- | --- |
| HIS | Hospital Information System |
| RIS | Radiology Information System |
| HL7 v2 | Healthcare messaging standard for orders and related events |
| MLLP | Minimal Lower Layer Protocol, commonly used to transport HL7 v2 over TCP |
| DICOM | Digital Imaging and Communications in Medicine |
| MWL | Modality Worklist: scheduled examination information queried by imaging equipment |
| C-ECHO | DICOM verification operation |
| C-FIND | DICOM query operation |
| MPPS | Modality Performed Procedure Step: reports procedure progress |
| N-CREATE | DICOM operation used here to create an MPPS instance |
| N-SET | DICOM operation used here to update an existing MPPS instance |
| C-STORE | DICOM operation for sending image instances to a storage provider |
| PACS | Picture Archiving and Communication System |

## Scope and safety

This is a learning and demonstration project, **not a certified medical device or production clinical system**. It does not yet implement full DICOM MWL/MPPS conformance, clinical workflow safeguards, access control, auditability, secure transport or comprehensive validation required in a healthcare deployment. Use synthetic data only.

## License

No license is declared in this README. Add a `LICENSE` file if you intend to specify reuse permissions.
