# Kalamak ERD

```mermaid
erDiagram
    ApplicationUser ||--o{ RefreshToken : has
    ApplicationUser ||--o{ Child : guardians
    ApplicationUser ||--o{ CenterUser : assigned
    ApplicationUser ||--o{ Post : authors
    ApplicationUser ||--o{ Notification : receives

    Center ||--o{ CenterUser : employs
    Center ||--o{ Specialist : operates
    Center ||--o{ Service : offers
    Specialist ||--o{ SpecialistSchedule : schedules
    Specialist ||--o{ Appointment : serves
    Specialist ||--o{ SpecialistTimeOff : unavailable

    Child ||--o{ ChildGuardian : authorizes
    Child ||--o{ ChildEvaluation : evaluates
    Child ||--o{ TherapyGoal : targets
    Child ||--o{ TherapyProgress : tracks
    Child ||--o{ SessionReport : receives
    Child ||--o{ HomeAssignment : assigned

    TherapyRoom o|--o{ Appointment : hosts
    Service ||--o{ Appointment : reserves
    Appointment ||--o{ AppointmentStatusHistory : changes
    Appointment ||--o{ AppointmentReminder : schedules

    ParentGroup ||--o{ GroupMember : includes
    ParentGroup ||--o{ Post : contains
    Post ||--o{ PostMedia : includes
    Post ||--o{ PostLike : receives
    Post ||--o{ Comment : has
    Post ||--o{ PostReport : reported

    ApplicationUser ||--o{ DeviceToken : registers
    ApplicationUser ||--o{ NotificationQueueItem : receives
    NotificationQueueItem ||--o{ NotificationLog : logs
```
