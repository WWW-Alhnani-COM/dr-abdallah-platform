# Initial Architecture

## Application shape

Use a modular monolith: one deployable ASP.NET Core API organized into business modules, with a separate Next.js web application. Keep module boundaries explicit without introducing microservices prematurely.

## Approved baseline

- Next.js + React + TypeScript for public pages and authenticated interfaces.
- ASP.NET Core Web API on .NET 10 LTS.
- PostgreSQL as the relational database.
- Entity Framework Core for data access when persistence is introduced.

## Planned modules

- Identity and access
- Students and academic grades
- Courses and lectures
- Subscriptions and manual payment verification
- Learning resources
- Quizzes and question bank
- Homework and grading
- Notifications
- Reporting and administration

## Video decision requiring validation

The requested direction is to upload videos through the administration UI and store the original plus generated 360p, 480p, 720p, and 1080p renditions in PostgreSQL using binary storage, with chunked upload and FFmpeg/HLS processing. This is not implemented yet.

Before implementation, the SRS must define:
- Maximum practical database and object sizes, despite the requested absence of a fixed application-level file limit.
- Chunk size, resumable upload protocol, and integrity checks.
- Whether BYTEA rows or PostgreSQL large objects are appropriate for the expected workload.
- Streaming/range delivery design and HLS segment storage.
- Database growth, backup/restore time, replication, and bandwidth costs.
- Authorization, signed playback access, and deletion/retention semantics.

No storage design can provide literally unlimited capacity or prevent screen recording completely.
