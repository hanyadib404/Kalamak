import { Component, ElementRef, HostListener, Injector, OnDestroy, OnInit, computed, effect, inject, signal, untracked, viewChild } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';

interface Appointment {
  id: string;
  childId: string;
  childName: string;
  specialistId: string;
  specialistName: string;
  serviceId: string;
  serviceName: string;
  startAtUtc: string;
  endAtUtc: string;
  status: number;
  /** Only sent to center staff. */
  parentName?: string | null;
}

interface SpecialistOption { id: string; fullName: string; centerId: string; }
interface ParentOption { userId: string; fullName: string; email: string; }
interface ChildOption { id: string; fullName: string; }
interface ServiceOption { id: string; nameAr: string; durationMinutes: number; }

/** Staff "new appointment" form state. */
interface BookState {
  parentId: string; childId: string; specialistId: string; serviceId: string;
  date: string; slot: string; notes: string;
}
interface Slot { startAtUtc: string; endAtUtc: string; }

/** Staff edit panel state inside the details modal. */
interface EditState { specialistId: string; date: string; slot: string; reason: string; }

const ERRORS: Record<string, string> = {
  SPECIALIST_ALREADY_BOOKED: 'الأخصائي لديه موعد آخر في هذا الوقت.',
  OUTSIDE_SPECIALIST_WORKING_HOURS: 'الوقت خارج ساعات عمل الأخصائي.',
  SPECIALIST_ON_TIME_OFF: 'الأخصائي في إجازة في هذا الوقت.',
  APPOINTMENT_IN_PAST: 'لا يمكن نقل الموعد إلى وقت مضى.',
  APPOINTMENT_CANNOT_BE_RESCHEDULED: 'لا يمكن تعديل موعد مكتمل أو ملغى.',
  APPOINTMENT_CANNOT_BE_CANCELLED: 'هذا الموعد مكتمل أو ملغى بالفعل.',
  SPECIALIST_NOT_FOUND: 'الأخصائي غير متاح.',
  SERVICE_NOT_FOUND: 'الخدمة غير متاحة.',
  CHILD_CONSENT_REQUIRED: 'لم تُسجَّل موافقة ولي الأمر لهذا الطفل بعد.',
  CHILD_BOOKING_DENIED: 'هذا الطفل غير مرتبط بولي الأمر المختار.',
  IDEMPOTENCY_KEY_REUSED: 'حدث تعارض في الطلب. أعد المحاولة.'
};

function isoDate(d: Date) {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

interface PagedAppointmentsResponse {
  items: Appointment[];
}

type View = 'week' | 'day';
type ColorBy = 'service' | 'child' | 'specialist';

/** An appointment laid out inside one day column. */
interface Placed {
  appt: Appointment;
  start: Date;
  end: Date;
  top: number;
  height: number;
  col: number;
  cols: number;
}

interface LegendEntry { key: string; label: string; color: string; count: number; }

const HOUR_PX = 56;
const DEFAULT_START_HOUR = 8;
const DEFAULT_END_HOUR = 21;
const MIN_EVENT_PX = 24;
const LOCALE = 'ar-EG';

/* Distinct colours that keep white text readable. A group keeps its colour across weeks (hashed by id). */
const PALETTE = ['#c2185b', '#7b1fa2', '#3949ab', '#0277bd', '#00897b', '#558b2f', '#ef6c00', '#d84315', '#6d4c41', '#5e35b1', '#ad1457', '#00838f'];

const STATUS_LABELS = ['قيد الانتظار', 'مؤكد', 'أعيدت جدولته', 'ملغى من ولي الأمر', 'ملغى من المركز', 'مكتمل', 'غياب'];
/** The week starts on Saturday, as in Egyptian calendars. */
const WEEKDAY_LETTERS = ['س', 'ح', 'ن', 'ث', 'ر', 'خ', 'ج'];

const fmtHour = new Intl.DateTimeFormat(LOCALE, { hour: 'numeric' });
const fmtTime = new Intl.DateTimeFormat(LOCALE, { hour: 'numeric', minute: '2-digit' });
const fmtWeekday = new Intl.DateTimeFormat(LOCALE, { weekday: 'long' });
const fmtDayNum = new Intl.DateTimeFormat(LOCALE, { day: 'numeric' });
const fmtMonth = new Intl.DateTimeFormat(LOCALE, { month: 'long' });
const fmtMonthYear = new Intl.DateTimeFormat(LOCALE, { month: 'long', year: 'numeric' });
const fmtYear = new Intl.DateTimeFormat(LOCALE, { year: 'numeric' });
const fmtLongDate = new Intl.DateTimeFormat(LOCALE, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });

function startOfDay(d: Date) { return new Date(d.getFullYear(), d.getMonth(), d.getDate()); }
function addDays(d: Date, n: number) { return new Date(d.getFullYear(), d.getMonth(), d.getDate() + n); }
function startOfWeek(d: Date) { return addDays(startOfDay(d), -((d.getDay() + 1) % 7)); }
function sameDay(a: Date, b: Date) { return a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate(); }
function minutesOfDay(d: Date) { return d.getHours() * 60 + d.getMinutes(); }
function hash(s: string) { let h = 0; for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) | 0; return Math.abs(h); }

/** Calendar of appointments (week or day view): a parent's or specialist's own, or the whole center's for staff. */
@Component({
  standalone: true,
  imports: [RouterLink, FormsModule],
  templateUrl: './appointments.component.html',
  styleUrl: './appointments.component.scss'
})
export class AppointmentsComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly injector = inject(Injector);
  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');

  readonly hourPx = HOUR_PX;
  readonly weekdayLetters = WEEKDAY_LETTERS;

  readonly isSpecialist = computed(() => this.auth.currentUser()?.roles.includes('Specialist') ?? false);
  /** Center admin / receptionist: sees every appointment and can edit them. */
  readonly isStaff = computed(() => {
    const roles = this.auth.currentUser()?.roles ?? [];
    return roles.includes('CenterAdmin') || roles.includes('Receptionist');
  });

  // Phones open on the day view: seven columns don't fit.
  readonly view = signal<View>(window.matchMedia('(max-width: 720px)').matches ? 'day' : 'week');
  readonly cursor = signal(startOfDay(new Date()));
  readonly miniMonth = signal(new Date(new Date().getFullYear(), new Date().getMonth(), 1));
  readonly colorBy = signal<ColorBy>('service');
  readonly sidebarOpen = signal(false);
  readonly now = signal(new Date());

  readonly loading = signal(false);
  /** Everything loaded for the visible range. */
  readonly allItems = signal<Appointment[]>([]);
  /** Staff: show one specialist only ('' = all). */
  readonly specialistFilter = signal('');
  readonly items = computed(() => {
    const id = this.specialistFilter();
    return id ? this.allItems().filter(a => a.specialistId === id) : this.allItems();
  });
  /** Specialists that appear in the loaded range (for the filter). */
  readonly rangeSpecialists = computed(() => {
    const map = new Map<string, string>();
    for (const a of this.allItems()) map.set(a.specialistId, a.specialistName);
    if (this.specialistFilter() && !map.has(this.specialistFilter())) {
      const s = this.specialists().find(x => x.id === this.specialistFilter());
      if (s) map.set(s.id, s.fullName);
    }
    return [...map].map(([id, fullName]) => ({ id, fullName })).sort((a, b) => a.fullName.localeCompare(b.fullName, 'ar'));
  });
  readonly errorMessage = signal('');
  readonly selected = signal<Appointment | null>(null);
  readonly cancelling = signal(false);
  readonly completing = signal(false);
  readonly confirming = signal(false);

  // ---- staff editing ----
  readonly specialists = signal<SpecialistOption[]>([]);
  readonly mode = signal<'view' | 'edit' | 'cancel'>('view');
  readonly edit = signal<EditState>({ specialistId: '', date: '', slot: '', reason: '' });
  readonly slots = signal<Slot[]>([]);
  readonly slotsLoading = signal(false);
  readonly saving = signal(false);
  readonly modalError = signal('');
  readonly cancelReason = signal('');
  readonly toast = signal('');
  readonly todayIso = isoDate(new Date());
  private toastTimer?: ReturnType<typeof setTimeout>;
  private slotSeq = 0;

  // ---- staff: new appointment ----
  readonly booking = signal<BookState | null>(null);
  readonly parents = signal<ParentOption[]>([]);
  readonly bookChildren = signal<ChildOption[]>([]);
  readonly services = signal<ServiceOption[]>([]);
  readonly bookError = signal('');
  readonly bookReady = computed(() => {
    const b = this.booking();
    return !!b && !!b.parentId && !!b.childId && !!b.specialistId && !!b.serviceId && !!b.slot;
  });
  private bookKey = '';

  private timer?: ReturnType<typeof setInterval>;
  private loadSeq = 0;

  /** Days shown in the grid. */
  readonly days = computed(() => {
    if (this.view() === 'day') return [this.cursor()];
    const first = startOfWeek(this.cursor());
    return Array.from({ length: 7 }, (_, i) => addDays(first, i));
  });

  readonly rangeLabel = computed(() => {
    const d = this.days();
    const a = d[0], b = d[d.length - 1];
    if (d.length === 1) return fmtLongDate.format(a);
    if (a.getMonth() === b.getMonth()) return `${fmtDayNum.format(a)} – ${fmtDayNum.format(b)} ${fmtMonthYear.format(a)}`;
    const yearA = a.getFullYear() === b.getFullYear() ? '' : ` ${fmtYear.format(a)}`;
    return `${fmtDayNum.format(a)} ${fmtMonth.format(a)}${yearA} – ${fmtDayNum.format(b)} ${fmtMonthYear.format(b)}`;
  });

  /** Visible hours: 8 AM–9 PM, widened to fit any appointment outside that window. */
  readonly hourRange = computed(() => {
    let start = DEFAULT_START_HOUR, end = DEFAULT_END_HOUR;
    for (const a of this.items()) {
      const s = new Date(a.startAtUtc), e = new Date(a.endAtUtc);
      start = Math.min(start, s.getHours());
      end = Math.max(end, sameDay(s, e) ? Math.ceil(minutesOfDay(e) / 60) : 24);
    }
    return { start, end };
  });

  readonly hours = computed(() => {
    const { start, end } = this.hourRange();
    return Array.from({ length: end - start }, (_, i) => start + i);
  });

  readonly gridHeight = computed(() => this.hours().length * HOUR_PX);

  readonly placedByDay = computed(() => this.days().map(day => this.layoutDay(day)));

  readonly legend = computed<LegendEntry[]>(() => {
    const map = new Map<string, LegendEntry>();
    for (const a of this.items()) {
      const { key, label } = this.groupOf(a);
      const entry = map.get(key) ?? { key, label, color: this.colorOf(a), count: 0 };
      entry.count++;
      map.set(key, entry);
    }
    return [...map.values()].sort((x, y) => y.count - x.count);
  });

  readonly colorOptions = computed(() => {
    const options: { value: ColorBy; label: string }[] = [
      { value: 'service', label: 'الخدمة' },
      { value: 'child', label: 'الطفل' }
    ];
    if (!this.isSpecialist()) options.push({ value: 'specialist', label: 'الأخصائي' });
    return options;
  });

  readonly miniDays = computed(() => {
    const month = this.miniMonth();
    const first = startOfWeek(month);
    return Array.from({ length: 42 }, (_, i) => addDays(first, i)).map(date => ({
      date,
      label: fmtDayNum.format(date),
      outside: date.getMonth() !== month.getMonth()
    }));
  });

  readonly miniTitle = computed(() => fmtMonthYear.format(this.miniMonth()));

  readonly nowTop = computed(() => (minutesOfDay(this.now()) - this.hourRange().start * 60) / 60 * HOUR_PX);

  constructor() {
    // Reload whenever the visible range changes.
    effect(() => {
      const days = this.days();
      untracked(() => this.load(days));
    });
  }

  ngOnInit() {
    this.timer = setInterval(() => this.now.set(new Date()), 60_000);
    // Center staff colour by specialist by default and need the specialist list for editing.
    effect(() => {
      if (!this.isStaff()) return;
      untracked(() => {
        this.colorBy.set('specialist');
        if (!this.specialists().length) this.loadSpecialists();
      });
    }, { injector: this.injector });
  }

  ngOnDestroy() { clearInterval(this.timer); clearTimeout(this.toastTimer); }

  @HostListener('document:keydown.escape')
  onEscape() {
    if (this.booking()) { this.closeBooking(); return; }
    if (this.selected() && this.mode() !== 'view' && !this.saving()) { this.mode.set('view'); return; }
    this.closeDetails();
    this.sidebarOpen.set(false);
  }

  open(appt: Appointment) {
    this.mode.set('view');
    this.modalError.set('');
    this.selected.set(appt);
  }

  closeDetails() {
    if (this.saving() || this.cancelling()) return;
    this.selected.set(null);
    this.mode.set('view');
  }

  // ---- navigation ----
  today() { this.goTo(startOfDay(new Date())); }
  step(dir: 1 | -1) { this.goTo(addDays(this.cursor(), dir * (this.view() === 'week' ? 7 : 1))); }
  setView(v: View) { this.view.set(v); }
  pickDay(date: Date) { this.goTo(date); this.sidebarOpen.set(false); }
  openDay(date: Date) { this.cursor.set(date); this.view.set('day'); }
  stepMiniMonth(dir: 1 | -1) {
    const m = this.miniMonth();
    this.miniMonth.set(new Date(m.getFullYear(), m.getMonth() + dir, 1));
  }
  private goTo(date: Date) {
    this.cursor.set(date);
    this.miniMonth.set(new Date(date.getFullYear(), date.getMonth(), 1));
  }

  // ---- data ----
  load(days: Date[] = this.days()) {
    const seq = ++this.loadSeq;
    const from = days[0];
    const to = addDays(days[days.length - 1], 1);
    this.loading.set(true);
    this.errorMessage.set('');
    this.api.get<PagedAppointmentsResponse>('/appointments/my', {
      page: 1, pageSize: this.isStaff() ? 500 : 100, from: from.toISOString(), to: to.toISOString()
    }).subscribe({
      next: response => {
        if (seq !== this.loadSeq) return; // a newer range was requested meanwhile
        this.allItems.set(response.items);
        this.loading.set(false);
        setTimeout(() => this.scrollToFirst());
      },
      error: () => {
        if (seq !== this.loadSeq) return;
        this.allItems.set([]);
        this.loading.set(false);
        this.errorMessage.set('تعذر تحميل المواعيد. سجّل الدخول مجددًا أو حاول لاحقًا.');
      }
    });
  }

  cancel(appt: Appointment) {
    this.cancelling.set(true);
    this.modalError.set('');
    const reason = this.isStaff()
      ? (this.cancelReason().trim() || 'تم الإلغاء من إدارة المركز')
      : 'تم الإلغاء من حساب ولي الأمر';
    this.api.post<unknown>(`/appointments/${appt.id}/cancel`, { reason }).subscribe({
      next: () => {
        this.cancelling.set(false);
        this.patch({ ...appt, status: this.isStaff() ? 4 : 3 });
        this.selected.set(null);
        this.showToast('تم إلغاء الموعد.');
      },
      error: (e: HttpErrorResponse) => { this.cancelling.set(false); this.modalError.set(this.errorText(e, 'تعذر إلغاء الموعد. حاول مجددًا.')); }
    });
  }

  /** Staff confirms a pending or rescheduled appointment. */
  confirm(appt: Appointment) {
    this.confirming.set(true);
    this.modalError.set('');
    this.api.post<unknown>(`/appointments/${appt.id}/confirm`, { notes: null }).subscribe({
      next: () => {
        this.confirming.set(false);
        const done = { ...appt, status: 1 };
        this.patch(done);
        this.selected.set(done);
      },
      error: (e: HttpErrorResponse) => { this.confirming.set(false); this.modalError.set(this.errorText(e, 'تعذر تأكيد الموعد.')); }
    });
  }

  // ---- staff: edit (move to another time and/or specialist) ----
  startEdit(appt: Appointment) {
    const start = new Date(appt.startAtUtc);
    const date = start > new Date() ? isoDate(start) : this.todayIso;
    this.edit.set({ specialistId: appt.specialistId, date, slot: '', reason: '' });
    this.modalError.set('');
    this.mode.set('edit');
    this.loadSlots();
  }

  startCancel() {
    this.cancelReason.set('');
    this.modalError.set('');
    this.mode.set('cancel');
  }

  setEdit(patch: Partial<EditState>) {
    this.edit.update(e => ({ ...e, ...patch, slot: patch.slot ?? '' }));
    if (patch.specialistId !== undefined || patch.date !== undefined) this.loadSlots();
  }

  /** Free slots for the chosen specialist and day; the current time stays offered when unchanged. */
  private loadSlots() {
    const appt = this.selected();
    const { specialistId, date } = this.edit();
    this.fetchSlots(specialistId, appt?.serviceId ?? '', date);
  }

  private fetchSlots(specialistId: string, serviceId: string, date: string) {
    const seq = ++this.slotSeq;
    if (!specialistId || !serviceId || !date) { this.slots.set([]); this.slotsLoading.set(false); return; }
    this.slotsLoading.set(true);
    this.api.post<Slot[]>('/appointments/available-slots', { specialistId, serviceId, date }).subscribe({
      next: slots => {
        if (seq !== this.slotSeq) return;
        const now = Date.now();
        this.slots.set(slots.filter(s => new Date(s.startAtUtc).getTime() > now));
        this.slotsLoading.set(false);
      },
      error: () => {
        if (seq !== this.slotSeq) return;
        this.slots.set([]);
        this.slotsLoading.set(false);
      }
    });
  }

  saveEdit(appt: Appointment) {
    const e = this.edit();
    if (!e.slot) return;
    this.saving.set(true);
    this.modalError.set('');
    this.api.post<{ startAtUtc: string; endAtUtc: string; specialistId: string; status: number }>(
      `/appointments/${appt.id}/reschedule`,
      { startAtUtc: e.slot, specialistId: e.specialistId, reason: e.reason.trim() || null, roomId: null }
    ).subscribe({
      next: r => {
        this.saving.set(false);
        const specialistName = this.specialists().find(s => s.id === r.specialistId)?.fullName ?? appt.specialistName;
        const updated = { ...appt, startAtUtc: r.startAtUtc, endAtUtc: r.endAtUtc, specialistId: r.specialistId, specialistName, status: r.status };
        this.patch(updated);
        this.selected.set(null);
        this.mode.set('view');
        this.showToast('تم تعديل الموعد، وسيصل لولي الأمر تذكير بالموعد الجديد.');
      },
      error: (err: HttpErrorResponse) => {
        this.saving.set(false);
        this.modalError.set(this.errorText(err, 'تعذر حفظ التعديل.'));
        this.loadSlots();
      }
    });
  }

  private loadSpecialists() {
    this.api.get<{ items: SpecialistOption[] }>('/specialists', { page: 1, pageSize: 100 }).subscribe({
      next: r => {
        this.specialists.set(r.items.map(s => ({ id: s.id, fullName: s.fullName, centerId: s.centerId })));
        this.loadServices();
      },
      error: () => undefined
    });
  }

  /** Services belong to the (single) center; its id comes from the specialists list. */
  private loadServices() {
    const centerId = this.specialists()[0]?.centerId;
    if (!centerId || this.services().length) return;
    this.api.get<ServiceOption[]>(`/centers/${centerId}/services`).subscribe({
      next: list => {
        this.services.set(list);
        const b = this.booking();
        if (b && !b.serviceId && list.length === 1) this.setBook({ serviceId: list[0].id });
      },
      error: () => undefined
    });
  }

  /** Opens the booking form on the day in view (or today, if that day has passed). */
  openBooking() {
    const day = this.cursor() < startOfDay(new Date()) ? new Date() : this.cursor();
    this.bookKey = crypto.randomUUID();
    this.bookError.set('');
    this.bookChildren.set([]);
    this.slots.set([]);
    this.booking.set({
      parentId: '', childId: '',
      specialistId: this.specialistFilter() || '',
      serviceId: this.services().length === 1 ? this.services()[0].id : '',
      date: isoDate(day), slot: '', notes: ''
    });
    if (!this.parents().length) {
      this.api.get<ParentOption[]>('/center-admin/parents').subscribe({
        next: list => this.parents.set([...list].sort((a, b) => a.fullName.localeCompare(b.fullName, 'ar'))),
        error: () => this.bookError.set('تعذر تحميل أولياء الأمور.')
      });
    }
    if (!this.specialists().length) this.loadSpecialists(); else this.loadServices();
    this.refreshBookSlots();
  }

  closeBooking() {
    if (this.saving()) return;
    this.booking.set(null);
  }

  setBook(patch: Partial<BookState>) {
    const prev = this.booking();
    if (!prev) return;
    const next: BookState = { ...prev, ...patch };
    if (patch.parentId !== undefined && patch.parentId !== prev.parentId) {
      next.childId = '';
      this.bookChildren.set([]);
      if (patch.parentId) {
        this.api.get<ChildOption[]>(`/center-admin/parents/${patch.parentId}/children`).subscribe({
          next: list => {
            this.bookChildren.set(list);
            if (list.length === 1 && this.booking()?.parentId === patch.parentId) this.setBook({ childId: list[0].id });
          },
          error: () => this.bookError.set('تعذر تحميل أطفال ولي الأمر.')
        });
      }
    }
    const slotInputsChanged = ['specialistId', 'serviceId', 'date'].some(k => k in patch && (patch as Record<string, string>)[k] !== (prev as unknown as Record<string, string>)[k]);
    if (slotInputsChanged) next.slot = '';
    this.booking.set(next);
    if (slotInputsChanged) this.refreshBookSlots();
  }

  private refreshBookSlots() {
    const b = this.booking();
    if (b) this.fetchSlots(b.specialistId, b.serviceId, b.date);
  }

  saveBooking() {
    const b = this.booking();
    if (!b || !this.bookReady()) return;
    this.saving.set(true);
    this.bookError.set('');
    this.api.post<unknown>('/center-admin/appointments', {
      parentId: b.parentId,
      appointment: {
        specialistId: b.specialistId, serviceId: b.serviceId, childId: b.childId, roomId: null,
        startAtUtc: b.slot, idempotencyKey: this.bookKey, parentNotes: b.notes.trim() || null
      }
    }).subscribe({
      next: () => {
        this.saving.set(false);
        this.booking.set(null);
        this.goTo(startOfDay(new Date(b.slot)));
        this.load();
        this.showToast('تم حجز الموعد، وسيظهر في حساب ولي الأمر والأخصائي.');
      },
      error: (e: HttpErrorResponse) => {
        this.saving.set(false);
        // A new key, so a corrected retry is not treated as the same request.
        this.bookKey = crypto.randomUUID();
        this.bookError.set(this.errorText(e, 'تعذر حجز الموعد. قد يكون الوقت قد حُجز للتو.'));
        this.refreshBookSlots();
      }
    });
  }

  /** Replaces one appointment in place (it may have moved out of the visible range). */
  private patch(updated: Appointment) {
    this.allItems.update(list => list.map(a => a.id === updated.id ? updated : a));
  }

  private errorText(e: HttpErrorResponse, fallback: string) {
    const code = e.error?.code as string | undefined;
    if (code && ERRORS[code]) return ERRORS[code];
    return e.status === 403 ? 'ليست لديك صلاحية لهذا الإجراء.' : fallback;
  }

  private showToast(message: string) {
    clearTimeout(this.toastTimer);
    this.toast.set(message);
    this.toastTimer = setTimeout(() => this.toast.set(''), 4000);
  }

  /** Specialist marks a session that has started as held; a report can then be written for it. */
  complete(appt: Appointment) {
    this.completing.set(true);
    this.api.post<unknown>(`/appointments/${appt.id}/complete`, { notes: null }).subscribe({
      next: () => {
        this.completing.set(false);
        const done = { ...appt, status: 5 };
        this.patch(done);
        this.selected.set(done);
      },
      error: () => { this.completing.set(false); this.errorMessage.set('تعذر تسجيل الجلسة كمكتملة. حاول مجددًا.'); }
    });
  }

  /** Scrolls the time grid so the earliest appointment (or 8 AM) is near the top. */
  private scrollToFirst() {
    const el = this.scroller()?.nativeElement;
    if (!el) return;
    const starts = this.items().map(a => new Date(a.startAtUtc).getHours());
    const hour = starts.length ? Math.min(...starts) : DEFAULT_START_HOUR;
    el.scrollTop = Math.max(0, (hour - this.hourRange().start) * HOUR_PX - 8);
  }

  // ---- layout ----
  /** Places one day's appointments; overlapping ones share the column width side by side. */
  private layoutDay(day: Date): Placed[] {
    const dayStart = day.getTime();
    const dayEnd = addDays(day, 1).getTime();
    const rangeStartMin = this.hourRange().start * 60;
    const rangeEndMin = this.hourRange().end * 60;

    const events = this.items()
      .map(appt => ({ appt, start: new Date(appt.startAtUtc), end: new Date(appt.endAtUtc) }))
      .filter(e => e.start.getTime() < dayEnd && e.end.getTime() > dayStart)
      .sort((a, b) => a.start.getTime() - b.start.getTime() || b.end.getTime() - a.end.getTime());

    const placed: Placed[] = [];
    let cluster: Placed[] = [];
    let colEnds: number[] = [];
    let clusterEnd = -Infinity;

    const closeCluster = () => {
      for (const p of cluster) p.cols = colEnds.length;
      cluster = []; colEnds = []; clusterEnd = -Infinity;
    };

    for (const e of events) {
      const s = e.start.getTime(), en = e.end.getTime();
      if (s >= clusterEnd) closeCluster();
      let col = colEnds.findIndex(end => end <= s);
      if (col === -1) { col = colEnds.length; colEnds.push(en); } else colEnds[col] = en;
      clusterEnd = Math.max(clusterEnd, en);

      const startMin = s <= dayStart ? 0 : minutesOfDay(e.start);
      const endMin = en >= dayEnd ? 24 * 60 : minutesOfDay(e.end);
      const top = (Math.max(startMin, rangeStartMin) - rangeStartMin) / 60 * HOUR_PX;
      const bottom = (Math.min(endMin, rangeEndMin) - rangeStartMin) / 60 * HOUR_PX;
      const p: Placed = { ...e, top, height: Math.max(bottom - top, MIN_EVENT_PX), col, cols: 1 };
      cluster.push(p);
      placed.push(p);
    }
    closeCluster();
    return placed;
  }

  // ---- display helpers ----
  private groupOf(a: Appointment): { key: string; label: string } {
    switch (this.colorBy()) {
      case 'child': return { key: a.childId, label: a.childName };
      case 'specialist': return { key: a.specialistId, label: a.specialistName };
      default: return { key: a.serviceId, label: a.serviceName };
    }
  }

  colorOf(a: Appointment) { return PALETTE[hash(this.groupOf(a).key) % PALETTE.length]; }

  /** Second line of an event: who the appointment is with, from the viewer's side. */
  subtitle(a: Appointment) {
    if (this.isStaff()) return this.colorBy() === 'specialist' ? a.childName : `${a.childName} · ${a.specialistName}`;
    return this.isSpecialist() ? a.childName : `${a.childName} · ${a.specialistName}`;
  }

  slotLabel(s: Slot) { return fmtTime.format(new Date(s.startAtUtc)); }

  hourLabel(h: number) { return fmtHour.format(new Date(2000, 0, 1, h)); }
  timeRange(p: { start: Date; end: Date }) { return `${fmtTime.format(p.start)} – ${fmtTime.format(p.end)}`; }
  apptTimeRange(a: Appointment) { return this.timeRange({ start: new Date(a.startAtUtc), end: new Date(a.endAtUtc) }); }
  apptDate(a: Appointment) { return fmtLongDate.format(new Date(a.startAtUtc)); }
  weekday(d: Date) { return fmtWeekday.format(d); }
  dayNum(d: Date) { return fmtDayNum.format(d); }
  isToday(d: Date) { return sameDay(d, this.now()); }
  isInView(d: Date) { return this.days().some(x => sameDay(x, d)); }
  statusLabel(status: number) { return STATUS_LABELS[status] ?? String(status); }
  isCancelled(status: number) { return status === 3 || status === 4; }
  canComplete(a: Appointment) { return a.status < 3 && new Date(a.startAtUtc) <= this.now(); }
  /** Parents may cancel future appointments; staff may cancel any open one. */
  canCancel(a: Appointment) {
    if (this.isStaff()) return a.status < 3;
    return !this.isSpecialist() && a.status < 3 && new Date(a.startAtUtc) > this.now();
  }
  canConfirm(a: Appointment) { return this.isStaff() && (a.status === 0 || a.status === 2); }
  canEdit(a: Appointment) { return this.isStaff() && a.status < 3; }
}
