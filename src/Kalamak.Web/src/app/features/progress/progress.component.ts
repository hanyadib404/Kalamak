import { HttpErrorResponse } from '@angular/common/http';
import { Component, HostListener, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable, forkJoin, map, switchMap } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';

interface ChildRef { id: string; fullName: string; }

interface MyAppointment {
  id: string;
  childId: string;
  childName: string;
  serviceName: string;
  startAtUtc: string;
  status: number;
}

interface Evaluation {
  id: string;
  summary: string;
  findingsJson: string;
  createdAt: string;
  specialistName: string;
}

interface SessionReport {
  id: string;
  appointmentId: string;
  summary: string;
  privateNotes: string | null;
  createdAt: string;
  specialistName: string;
  sessionStartAtUtc: string | null;
  serviceName: string | null;
}

interface Goal {
  id: string;
  title: string;
  description: string;
  targetDate: string | null;
  isCompleted: boolean;
  createdAt: string;
  specialistName: string;
}

interface Assignment {
  id: string;
  title: string;
  instructions: string;
  dueDate: string | null;
  isCompleted: boolean;
  createdAt: string;
  specialistName: string;
}

interface AreaScore { key: string; label: string; score: number; }
/** Shape stored in an evaluation's FindingsJson. */
interface Findings { version: 1; areas: AreaScore[]; recommendations: string; }

interface EvaluationView extends Evaluation {
  areas: (AreaScore & { trend: 'up' | 'down' | 'same' | null })[];
  recommendations: string;
  average: number | null;
}

type Tab = 'evaluations' | 'goals' | 'assignments' | 'reports';
type DialogKey = 'evaluation' | 'goal' | 'assignment' | 'report';

/** Skill areas a specialist rates from 1 to 5. */
const AREAS = [
  { key: 'articulation', label: 'النطق ومخارج الحروف' },
  { key: 'receptive', label: 'فهم اللغة' },
  { key: 'expressive', label: 'التعبير اللغوي' },
  { key: 'fluency', label: 'الطلاقة' },
  { key: 'social', label: 'التواصل الاجتماعي' },
  { key: 'attention', label: 'الانتباه والتركيز' }
];
const SCORE_LABELS = ['', 'ضعيف جدًا', 'ضعيف', 'متوسط', 'جيد', 'ممتاز'];

const COMPLETED = 5;
/** Sessions the specialist may still mark as held: pending, confirmed, rescheduled. */
const OPEN_STATUSES = [0, 1, 2];

const fmtDate = new Intl.DateTimeFormat('ar-EG', { day: 'numeric', month: 'long', year: 'numeric' });

/** Today as yyyy-MM-dd in local time, comparable with the API's DateOnly strings. */
function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
const fmtSession = new Intl.DateTimeFormat('ar-EG', { weekday: 'long', day: 'numeric', month: 'long', hour: 'numeric', minute: '2-digit' });

function parseFindings(json: string): Partial<Findings> {
  try {
    const value = JSON.parse(json);
    return value && typeof value === 'object' ? value : {};
  } catch {
    return {};
  }
}

@Component({
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './progress.component.html',
  styleUrl: './progress.component.scss'
})
export class ProgressComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly areas = AREAS;
  readonly scoreLabels = SCORE_LABELS;
  readonly stars = [1, 2, 3, 4, 5];

  readonly isSpecialist = signal(false);
  readonly children = signal<ChildRef[]>([]);
  readonly childId = signal<string | null>(null);
  readonly tab = signal<Tab>('evaluations');
  /** The specialist's own appointments (used for the session picker). */
  readonly appointments = signal<MyAppointment[]>([]);

  readonly loadingChildren = signal(true);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly evaluations = signal<Evaluation[]>([]);
  readonly reports = signal<SessionReport[]>([]);
  readonly goals = signal<Goal[]>([]);
  readonly assignments = signal<Assignment[]>([]);
  /** Id of the goal / assignment whose status is being saved. */
  readonly toggling = signal<string | null>(null);

  readonly dialog = signal<DialogKey | null>(null);
  readonly dialogError = signal('');
  readonly saving = signal(false);
  readonly toast = signal('');
  readonly scores = signal<Record<string, number>>({});

  readonly evaluationForm = this.fb.nonNullable.group({
    summary: ['', [Validators.required, Validators.maxLength(4000)]],
    recommendations: ['', Validators.maxLength(4000)]
  });
  readonly goalForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(300)]],
    description: ['', Validators.maxLength(4000)],
    targetDate: ['']
  });
  readonly assignmentForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(300)]],
    instructions: ['', [Validators.required, Validators.maxLength(4000)]],
    dueDate: ['']
  });
  readonly reportForm = this.fb.nonNullable.group({
    appointmentId: ['', Validators.required],
    summary: ['', [Validators.required, Validators.maxLength(4000)]],
    privateNotes: ['', Validators.maxLength(4000)]
  });

  readonly child = computed(() => this.children().find(c => c.id === this.childId()) ?? null);

  /** Open goals first, achieved ones after. */
  readonly sortedGoals = computed(() => [...this.goals()].sort((a, b) => Number(a.isCompleted) - Number(b.isCompleted)));
  readonly goalsDone = computed(() => this.goals().filter(g => g.isCompleted).length);

  /** Pending assignments first (earliest due date first), done ones after. */
  readonly sortedAssignments = computed(() => [...this.assignments()].sort((a, b) =>
    Number(a.isCompleted) - Number(b.isCompleted) ||
    (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')));
  readonly assignmentsPending = computed(() => this.assignments().filter(a => !a.isCompleted).length);

  /** Evaluations with parsed scores and the change since the previous evaluation. */
  readonly evaluationViews = computed<EvaluationView[]>(() => {
    const list = this.evaluations();
    return list.map((ev, i) => {
      const findings = parseFindings(ev.findingsJson);
      const previous = list[i + 1] ? parseFindings(list[i + 1].findingsJson).areas ?? [] : [];
      const areas = (findings.areas ?? []).filter(a => a && a.score >= 1 && a.score <= 5).map(a => {
        const before = previous.find(p => p.key === a.key)?.score;
        const trend = before === undefined ? null : a.score > before ? 'up' : a.score < before ? 'down' : 'same';
        return { ...a, label: a.label || AREAS.find(x => x.key === a.key)?.label || a.key, trend } as EvaluationView['areas'][number];
      });
      const average = areas.length ? areas.reduce((s, a) => s + a.score, 0) / areas.length : null;
      return { ...ev, areas, recommendations: findings.recommendations ?? '', average };
    });
  });

  /** Sessions of the selected child that can still receive a report. */
  readonly reportableSessions = computed(() => {
    const reported = new Set(this.reports().map(r => r.appointmentId));
    const now = Date.now();
    return this.appointments()
      .filter(a => a.childId === this.childId() && !reported.has(a.id))
      .filter(a => a.status === COMPLETED || (OPEN_STATUSES.includes(a.status) && new Date(a.startAtUtc).getTime() <= now))
      .sort((a, b) => b.startAtUtc.localeCompare(a.startAtUtc));
  });

  ngOnInit(): void {
    // The role decides where the children come from, so wait for the signed-in user.
    if (this.auth.currentUser()) {
      this.init();
      return;
    }
    this.auth.getCurrentUser().subscribe({
      next: () => this.init(),
      error: () => {
        this.loadingChildren.set(false);
        this.error.set('تعذر تحميل بيانات الحساب. سجّل الدخول مجددًا.');
      }
    });
  }

  private init(): void {
    const specialist = this.auth.currentUser()?.roles.includes('Specialist') ?? false;
    this.isSpecialist.set(specialist);
    const query = this.route.snapshot.queryParamMap;
    const wantedChild = query.get('child');
    const wantedAppointment = query.get('appointment');

    // Parents list their own children; specialists derive theirs from their appointments.
    const source: Observable<ChildRef[]> = specialist
      ? this.api.get<{ items: MyAppointment[] }>('/appointments/my', { page: 1, pageSize: 100 }).pipe(
          map(({ items }) => {
            this.appointments.set(items);
            const seen = new Map<string, ChildRef>();
            for (const a of items) if (!seen.has(a.childId)) seen.set(a.childId, { id: a.childId, fullName: a.childName });
            return [...seen.values()].sort((a, b) => a.fullName.localeCompare(b.fullName, 'ar'));
          }))
      : this.api.get<ChildRef[]>('/children').pipe(map(list => list.map(c => ({ id: c.id, fullName: c.fullName }))));

    source.subscribe({
      next: kids => {
        this.children.set(kids);
        this.loadingChildren.set(false);
        const first = kids.find(k => k.id === wantedChild) ?? kids[0];
        if (first) this.select(first.id, wantedAppointment);
      },
      error: () => {
        this.loadingChildren.set(false);
        this.error.set('تعذر تحميل قائمة الأطفال. حاول مرة أخرى.');
      }
    });
  }

  select(childId: string, openReportFor: string | null = null): void {
    this.childId.set(childId);
    void this.router.navigate([], { queryParams: { child: childId }, replaceUrl: true });
    this.loadRecords(openReportFor);
  }

  private loadRecords(openReportFor: string | null = null): void {
    const id = this.childId();
    if (!id) return;
    this.loading.set(true);
    this.error.set('');
    forkJoin({
      evaluations: this.api.get<Evaluation[]>(`/children/${id}/evaluations`),
      goals: this.api.get<Goal[]>(`/children/${id}/goals`),
      assignments: this.api.get<Assignment[]>(`/children/${id}/assignments`),
      reports: this.api.get<SessionReport[]>(`/children/${id}/reports`)
    }).subscribe({
      next: ({ evaluations, goals, assignments, reports }) => {
        if (this.childId() !== id) return;
        this.evaluations.set(evaluations);
        this.goals.set(goals);
        this.assignments.set(assignments);
        this.reports.set(reports);
        this.loading.set(false);
        if (openReportFor && this.isSpecialist()) {
          this.tab.set('reports');
          if (this.reportableSessions().some(s => s.id === openReportFor)) this.openReport(openReportFor);
        }
      },
      error: (e: HttpErrorResponse) => {
        this.loading.set(false);
        this.evaluations.set([]);
        this.goals.set([]);
        this.assignments.set([]);
        this.reports.set([]);
        this.error.set(e.status === 403 ? 'ليس لديك صلاحية عرض سجلات هذا الطفل.' : 'تعذر تحميل التقييمات والتقارير.');
      }
    });
  }

  // ---------- dialogs ----------
  openEvaluation(): void {
    this.dialogError.set('');
    this.dialog.set('evaluation');
  }

  openGoal(): void {
    this.dialogError.set('');
    this.goalForm.reset();
    this.dialog.set('goal');
  }

  openAssignment(): void {
    this.dialogError.set('');
    this.assignmentForm.reset();
    this.dialog.set('assignment');
  }

  /** The specialist's "add" action for the current tab. */
  addForTab(): void {
    switch (this.tab()) {
      case 'goals': this.openGoal(); break;
      case 'assignments': this.openAssignment(); break;
      case 'reports': this.openReport(); break;
      default: this.openEvaluation();
    }
  }

  readonly addLabel = computed(() => ({
    evaluations: 'تقييم جديد', goals: 'هدف جديد', assignments: 'واجب جديد', reports: 'تقرير جلسة'
  })[this.tab()]);

  saveGoal(): void {
    const id = this.childId();
    if (!id || this.goalForm.invalid) return;
    const v = this.goalForm.getRawValue();
    this.saving.set(true);
    this.dialogError.set('');
    this.api.post<Goal>(`/children/${id}/goals`, {
      title: v.title.trim(), description: v.description.trim(), targetDate: v.targetDate || null
    }).subscribe({
      next: goal => {
        this.goals.update(list => [goal, ...list]);
        this.finish('تمت إضافة الهدف، وأصبح ظاهرًا لولي الأمر.', 'goals');
      },
      error: (e: HttpErrorResponse) => this.fail(e)
    });
  }

  saveAssignment(): void {
    const id = this.childId();
    if (!id || this.assignmentForm.invalid) return;
    const v = this.assignmentForm.getRawValue();
    this.saving.set(true);
    this.dialogError.set('');
    this.api.post<Assignment>(`/children/${id}/assignments`, {
      title: v.title.trim(), instructions: v.instructions.trim(), dueDate: v.dueDate || null
    }).subscribe({
      next: assignment => {
        this.assignments.update(list => [assignment, ...list]);
        this.finish('تمت إضافة الواجب المنزلي، وأصبح ظاهرًا لولي الأمر.', 'assignments');
      },
      error: (e: HttpErrorResponse) => this.fail(e)
    });
  }

  /** Specialist: mark a goal achieved (or reopen it). Only the goal's own specialist may. */
  toggleGoal(goal: Goal): void {
    this.toggling.set(goal.id);
    this.api.put<Goal>(`/goals/${goal.id}`, {
      title: goal.title, description: goal.description, targetDate: goal.targetDate, isCompleted: !goal.isCompleted
    }).subscribe({
      next: updated => {
        this.toggling.set(null);
        this.goals.update(list => list.map(g => g.id === goal.id ? { ...g, isCompleted: updated.isCompleted } : g));
      },
      error: (e: HttpErrorResponse) => {
        this.toggling.set(null);
        this.showToast(e.status === 403 ? 'يمكن تعديل الهدف من الأخصائي الذي أضافه فقط.' : 'تعذر تحديث الهدف.');
      }
    });
  }

  /** Parent: tick a home assignment as done (or undo). */
  toggleAssignment(assignment: Assignment): void {
    this.toggling.set(assignment.id);
    this.api.post<Assignment>(`/assignments/${assignment.id}/complete`, { isCompleted: !assignment.isCompleted }).subscribe({
      next: updated => {
        this.toggling.set(null);
        this.assignments.update(list => list.map(a => a.id === assignment.id ? { ...a, isCompleted: updated.isCompleted } : a));
      },
      error: () => {
        this.toggling.set(null);
        this.showToast('تعذر تحديث حالة الواجب.');
      }
    });
  }

  openReport(appointmentId = ''): void {
    this.dialogError.set('');
    this.reportForm.reset({ appointmentId: appointmentId || (this.reportableSessions()[0]?.id ?? ''), summary: '', privateNotes: '' });
    this.dialog.set('report');
  }

  close(): void {
    if (this.saving()) return;
    this.dialog.set(null);
  }

  @HostListener('document:keydown.escape')
  onEscape(): void { this.close(); }

  setScore(key: string, score: number): void {
    this.scores.update(s => ({ ...s, [key]: s[key] === score ? 0 : score }));
  }

  saveEvaluation(): void {
    const id = this.childId();
    if (!id || this.evaluationForm.invalid) return;
    const value = this.evaluationForm.getRawValue();
    const findings: Findings = {
      version: 1,
      areas: AREAS.filter(a => this.scores()[a.key] > 0).map(a => ({ ...a, score: this.scores()[a.key] })),
      recommendations: value.recommendations.trim()
    };
    this.saving.set(true);
    this.dialogError.set('');
    this.api.post<Evaluation>(`/children/${id}/evaluations`, {
      summary: value.summary.trim(),
      findingsJson: JSON.stringify(findings)
    }).subscribe({
      next: evaluation => {
        this.evaluations.update(list => [evaluation, ...list]);
        this.evaluationForm.reset();
        this.scores.set({});
        this.finish('تم حفظ التقييم، وأصبح متاحًا لولي الأمر.', 'evaluations');
      },
      error: (e: HttpErrorResponse) => this.fail(e)
    });
  }

  saveReport(): void {
    const id = this.childId();
    if (!id || this.reportForm.invalid) return;
    const value = this.reportForm.getRawValue();
    const session = this.appointments().find(a => a.id === value.appointmentId);
    const body = {
      appointmentId: value.appointmentId,
      summary: value.summary.trim(),
      privateNotes: value.privateNotes.trim() || null,
      attachmentUrl: null
    };
    // A report needs a completed session: mark a held session as completed first.
    const needsCompletion = !!session && session.status !== COMPLETED;
    const complete$ = this.api.post<unknown>(`/appointments/${value.appointmentId}/complete`, { notes: null });
    const report$ = this.api.post<SessionReport>(`/children/${id}/reports`, body);

    this.saving.set(true);
    this.dialogError.set('');
    (needsCompletion ? complete$.pipe(switchMap(() => report$)) : report$).subscribe({
      next: report => {
        if (needsCompletion) {
          this.appointments.update(list => list.map(a => a.id === value.appointmentId ? { ...a, status: COMPLETED } : a));
        }
        this.reports.update(list => [report, ...list]);
        this.finish('تم حفظ تقرير الجلسة، وأصبح متاحًا لولي الأمر.', 'reports');
      },
      error: (e: HttpErrorResponse) => this.fail(e)
    });
  }

  private finish(message: string, tab: Tab): void {
    this.saving.set(false);
    this.dialog.set(null);
    this.tab.set(tab);
    this.showToast(message);
  }

  private toastTimer?: ReturnType<typeof setTimeout>;
  private showToast(message: string): void {
    clearTimeout(this.toastTimer);
    this.toast.set(message);
    this.toastTimer = setTimeout(() => this.toast.set(''), 4000);
  }

  private fail(e: HttpErrorResponse): void {
    this.saving.set(false);
    const code = e.error?.code;
    this.dialogError.set(
      code === 'SESSION_REPORT_EXISTS' ? 'تمت كتابة تقرير لهذه الجلسة من قبل.' :
      code === 'INVALID_SESSION_APPOINTMENT' ? 'الجلسة المحددة غير مكتملة أو لا تخص هذا الطفل.' :
      code === 'EVALUATION_SUMMARY_REQUIRED' || code === 'REPORT_SUMMARY_REQUIRED' ? 'يرجى كتابة الملخص.' :
      code === 'GOAL_TITLE_REQUIRED' || code === 'ASSIGNMENT_TITLE_REQUIRED' ? 'يرجى كتابة العنوان.' :
      e.status === 403 ? 'ليس لديك صلاحية على سجلات هذا الطفل.' :
      'تعذر الحفظ. حاول مرة أخرى.');
  }

  // ---------- display helpers ----------
  date(iso: string): string { return fmtDate.format(new Date(iso)); }
  /** Formats a yyyy-MM-dd date (no time zone shift). */
  day(isoDate: string): string {
    const [y, m, d] = isoDate.split('-').map(Number);
    return fmtDate.format(new Date(y, m - 1, d));
  }
  isOverdue(a: Assignment): boolean { return !a.isCompleted && !!a.dueDate && a.dueDate < todayIso(); }
  isDueToday(a: Assignment): boolean { return !a.isCompleted && a.dueDate === todayIso(); }
  readonly today = todayIso();
  sessionLabel(a: { startAtUtc: string; serviceName: string; status?: number }): string {
    const text = `${fmtSession.format(new Date(a.startAtUtc))} — ${a.serviceName}`;
    return a.status !== undefined && a.status !== COMPLETED ? `${text} (سيتم تسجيلها كمكتملة)` : text;
  }
  reportSession(r: SessionReport): string {
    if (!r.sessionStartAtUtc) return 'جلسة';
    return `${fmtSession.format(new Date(r.sessionStartAtUtc))}${r.serviceName ? ' — ' + r.serviceName : ''}`;
  }
  averageLabel(avg: number): string { return SCORE_LABELS[Math.round(avg)] ?? ''; }
  average(avg: number): string { return avg.toLocaleString('ar-EG', { maximumFractionDigits: 1 }); }
}
