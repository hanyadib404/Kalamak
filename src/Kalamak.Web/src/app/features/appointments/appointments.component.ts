import { Component, ElementRef, HostListener, OnDestroy, OnInit, computed, effect, inject, signal, untracked, viewChild } from '@angular/core';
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

/** Calendar of the signed-in parent's or specialist's appointments (week or day view). */
@Component({
  standalone: true,
  imports: [RouterLink],
  templateUrl: './appointments.component.html',
  styleUrl: './appointments.component.scss'
})
export class AppointmentsComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');

  readonly hourPx = HOUR_PX;
  readonly weekdayLetters = WEEKDAY_LETTERS;

  readonly isSpecialist = computed(() => this.auth.currentUser()?.roles.includes('Specialist') ?? false);

  // Phones open on the day view: seven columns don't fit.
  readonly view = signal<View>(window.matchMedia('(max-width: 720px)').matches ? 'day' : 'week');
  readonly cursor = signal(startOfDay(new Date()));
  readonly miniMonth = signal(new Date(new Date().getFullYear(), new Date().getMonth(), 1));
  readonly colorBy = signal<ColorBy>('service');
  readonly sidebarOpen = signal(false);
  readonly now = signal(new Date());

  readonly loading = signal(false);
  readonly items = signal<Appointment[]>([]);
  readonly errorMessage = signal('');
  readonly selected = signal<Appointment | null>(null);
  readonly cancelling = signal(false);
  readonly completing = signal(false);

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
  }

  ngOnDestroy() { clearInterval(this.timer); }

  @HostListener('document:keydown.escape')
  onEscape() { this.selected.set(null); this.sidebarOpen.set(false); }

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
      page: 1, pageSize: 100, from: from.toISOString(), to: to.toISOString()
    }).subscribe({
      next: response => {
        if (seq !== this.loadSeq) return; // a newer range was requested meanwhile
        this.items.set(response.items);
        this.loading.set(false);
        setTimeout(() => this.scrollToFirst());
      },
      error: () => {
        if (seq !== this.loadSeq) return;
        this.items.set([]);
        this.loading.set(false);
        this.errorMessage.set('تعذر تحميل المواعيد. سجّل الدخول مجددًا أو حاول لاحقًا.');
      }
    });
  }

  cancel(appt: Appointment) {
    this.cancelling.set(true);
    this.api.post<unknown>(`/appointments/${appt.id}/cancel`, { reason: 'تم الإلغاء من حساب ولي الأمر' }).subscribe({
      next: () => { this.cancelling.set(false); this.selected.set(null); this.load(); },
      error: () => { this.cancelling.set(false); this.errorMessage.set('تعذر إلغاء الموعد. حاول مجددًا.'); }
    });
  }

  /** Specialist marks a session that has started as held; a report can then be written for it. */
  complete(appt: Appointment) {
    this.completing.set(true);
    this.api.post<unknown>(`/appointments/${appt.id}/complete`, { notes: null }).subscribe({
      next: () => {
        this.completing.set(false);
        const done = { ...appt, status: 5 };
        this.items.update(list => list.map(a => a.id === appt.id ? done : a));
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
    return this.isSpecialist() ? a.childName : `${a.childName} · ${a.specialistName}`;
  }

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
  canCancel(a: Appointment) { return !this.isSpecialist() && a.status < 3 && new Date(a.startAtUtc) > this.now(); }
}
