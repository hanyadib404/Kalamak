namespace Kalamak.Domain;

public enum CenterStatus { Pending, Approved, Suspended, Rejected }
public enum CenterUserRole { CenterAdmin, Specialist, Receptionist }
public enum AppointmentStatus { Pending, Confirmed, Rescheduled, CancelledByParent, CancelledByCenter, Completed, NoShow }
public enum Gender { Male, Female, Other, PreferNotToSay }
public enum GuardianRelation { Parent, LegalGuardian }
public enum PostVisibility { Public, Parents, GroupOnly }
public enum NotificationChannel { InApp, FirebasePush, WhatsApp }
public enum NotificationStatus { Pending, Processing, Sent, Failed, DeadLetter, Cancelled }
public enum ReminderType { Immediate, AppointmentDay, BeforeStart }
