import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, HostListener, OnDestroy, OnInit, computed, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';

interface CenterListResponse {
  items: Array<{ id: string; nameAr: string }>;
}

interface ParentAccount {
  userId: string;
  fullName: string;
  email: string;
}

interface Child {
  id: string;
  fullName: string;
  dateOfBirth: string;
}

interface Specialist {
  id: string;
  fullName: string;
}

interface Service {
  id: string;
  nameAr: string;
  durationMinutes: number;
}

interface SpecialistSchedule {
  id: string;
  specialistId: string;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  bufferMinutes: number;
}

interface Slot {
  startAtUtc: string;
  endAtUtc: string;
}

interface ProvisionedAccount {
  userId: string;
  fullName: string;
  email: string;
  temporaryPassword: string;
}

type DialogKey = 'post' | 'parent' | 'child' | 'specialist' | 'service' | 'schedule' | 'appointment';

interface ActionCard {
  key: DialogKey;
  title: string;
  description: string;
  button: string;
  icon: string;
}

/* One card per task; its button opens the matching form in a dialog. */
const ACTIONS: ActionCard[] = [
  { key: 'appointment', title: 'المواعيد', description: 'احجز موعدًا لطفل مع أخصائي في وقت متاح.', button: 'تحديد موعد',
    icon: 'M4 6h16v14H4zM4 10h16M9 3v4M15 3v4M9 15l2 2 4-4' },
  { key: 'parent', title: 'أولياء الأمور', description: 'أنشئ حساب ولي أمر بكلمة مرور مؤقتة.', button: 'إنشاء حساب ولي أمر',
    icon: 'M12 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM4 21c0-4 3.6-6.5 8-6.5s8 2.5 8 6.5' },
  { key: 'child', title: 'الأطفال', description: 'سجّل طفلًا لولي أمر بعد توثيق موافقته.', button: 'إضافة طفل',
    icon: 'M12 9a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM7 21v-5l-2-3 4-2h6l4 2-2 3v5M12 13v8' },
  { key: 'specialist', title: 'الأخصائيون', description: 'أضف أخصائيًا وأنشئ حسابه في المركز.', button: 'إضافة أخصائي',
    icon: 'M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM2 21c0-3.6 3-6 7-6s7 2.4 7 6M17 8h5M19.5 5.5v5' },
  { key: 'service', title: 'الخدمات العلاجية', description: 'حدّد الخدمات ومدتها وسعرها.', button: 'إضافة خدمة',
    icon: 'M12 21s-7-4.5-7-10a4 4 0 0 1 7-2.6A4 4 0 0 1 19 11c0 5.5-7 10-7 10z' },
  { key: 'schedule', title: 'أوقات العمل', description: 'حدّد أيام وساعات عمل كل أخصائي.', button: 'تحديد أوقات العمل',
    icon: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 7v5l3 2' },
  { key: 'post', title: 'منشورات المركز', description: 'انشر خبرًا أو إعلانًا مع صورة ورقم واتساب.', button: 'نشر منشور',
    icon: 'M4 5h16v11H8l-4 4zM8 9h8M8 12h5' }
];

const DIALOG_TITLES: Record<DialogKey, string> = {
  post: 'إضافة منشور للمركز',
  parent: 'إنشاء حساب ولي أمر',
  child: 'إضافة طفل لولي أمر',
  specialist: 'إضافة أخصائي',
  service: 'إضافة خدمة علاجية',
  schedule: 'تحديد أوقات عمل الأخصائي',
  appointment: 'تحديد موعد'
};

const fmtSlot = new Intl.DateTimeFormat('ar-EG', { hour: 'numeric', minute: '2-digit' });

@Component({
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './center-admin.component.html',
  styleUrl: './center-admin.component.scss'
})
export class CenterAdminComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  private readonly fb = inject(FormBuilder);
  private readonly dialogEl = viewChild<ElementRef<HTMLElement>>('dialog');

  readonly actions = ACTIONS;
  readonly days = [
    { value: 6, label: 'السبت' }, { value: 0, label: 'الأحد' }, { value: 1, label: 'الإثنين' },
    { value: 2, label: 'الثلاثاء' }, { value: 3, label: 'الأربعاء' }, { value: 4, label: 'الخميس' },
    { value: 5, label: 'الجمعة' }
  ];

  readonly centerId = signal('');
  readonly centerName = signal('');
  readonly parents = signal<ParentAccount[]>([]);
  readonly linkedChildren = signal<Child[]>([]);
  readonly appointmentChildren = signal<Child[]>([]);
  readonly specialists = signal<Specialist[]>([]);
  readonly services = signal<Service[]>([]);
  readonly availableSlots = signal<Slot[]>([]);
  readonly slotsLoading = signal(false);
  readonly createdParent = signal<ProvisionedAccount | null>(null);
  readonly createdSpecialist = signal<ProvisionedAccount | null>(null);
  readonly postImage = signal<File | null>(null);

  readonly pageError = signal('');
  readonly dialog = signal<DialogKey | null>(null);
  readonly dialogError = signal('');
  readonly saving = signal(false);
  readonly toast = signal('');
  readonly copied = signal(false);

  readonly dialogTitle = computed(() => {
    const key = this.dialog();
    return key ? DIALOG_TITLES[key] : '';
  });

  private toastTimer?: ReturnType<typeof setTimeout>;
  private returnFocus: HTMLElement | null = null;

  readonly postForm = this.fb.nonNullable.group({
    text: ['', [Validators.required, Validators.maxLength(5000)]],
    whatsappNumber: ['', [Validators.required, Validators.pattern(/^\+?[1-9]\d{7,14}$/)]]
  });
  readonly parentForm = this.fb.nonNullable.group({
    fullName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: ['']
  });
  readonly childForm = this.fb.nonNullable.group({
    parentId: ['', Validators.required],
    fullName: ['', Validators.required],
    dateOfBirth: ['', Validators.required],
    gender: [0],
    consentAccepted: [false, Validators.requiredTrue]
  });
  readonly specialistForm = this.fb.nonNullable.group({
    fullName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: [''],
    qualifications: ['', Validators.required],
    experienceYears: [0],
    biographyAr: ['', Validators.required],
    biographyEn: ['', Validators.required],
    specializations: [''],
    sessionDurationMinutes: [45, [Validators.required, Validators.min(15), Validators.max(240)]],
    sessionPrice: [0, [Validators.required, Validators.min(0)]]
  });
  readonly serviceForm = this.fb.nonNullable.group({
    nameAr: ['', Validators.required],
    nameEn: ['', Validators.required],
    durationMinutes: [45, [Validators.required, Validators.min(15), Validators.max(240)]],
    price: [0, [Validators.required, Validators.min(0)]]
  });
  readonly scheduleForm = this.fb.nonNullable.group({
    specialistId: ['', Validators.required],
    dayOfWeek: [6],
    startTime: ['', Validators.required],
    endTime: ['', Validators.required],
    bufferMinutes: [0, [Validators.required, Validators.min(0)]]
  });
  readonly appointmentForm = this.fb.nonNullable.group({
    parentId: ['', Validators.required],
    childId: ['', Validators.required],
    specialistId: ['', Validators.required],
    serviceId: ['', Validators.required],
    date: ['', Validators.required],
    startAtUtc: ['', Validators.required]
  });

  ngOnInit(): void {
    this.api.get<CenterListResponse>('/centers', { page: 1, pageSize: 1 }).subscribe({
      next: response => {
        const center = response.items[0];
        if (!center) {
          this.pageError.set('تعذر العثور على المركز.');
          return;
        }
        this.centerId.set(center.id);
        this.centerName.set(center.nameAr);
        this.loadCenterData();
      },
      error: () => this.pageError.set('تعذر تحميل بيانات المركز.')
    });
    this.loadParents();
  }

  ngOnDestroy(): void {
    clearTimeout(this.toastTimer);
    document.body.classList.remove('dialog-open');
  }

  // ---------- dialog ----------
  open(key: DialogKey): void {
    this.returnFocus = document.activeElement as HTMLElement | null;
    this.dialogError.set('');
    this.copied.set(false);
    // A credential is shown once, right after creation; reopening starts a fresh form.
    if (key === 'parent') this.createdParent.set(null);
    if (key === 'specialist') this.createdSpecialist.set(null);
    this.dialog.set(key);
    document.body.classList.add('dialog-open');
    setTimeout(() => {
      const first = this.dialogEl()?.nativeElement.querySelector<HTMLElement>('input, select, textarea, button.primary');
      first?.focus();
    });
  }

  close(): void {
    if (!this.dialog()) return;
    this.dialog.set(null);
    this.dialogError.set('');
    document.body.classList.remove('dialog-open');
    this.returnFocus?.focus();
  }

  @HostListener('document:keydown.escape')
  onEscape(): void { if (!this.saving()) this.close(); }

  /** Keeps Tab inside the open dialog. */
  @HostListener('document:keydown.tab', ['$event'])
  onTab(event: Event): void {
    const root = this.dialogEl()?.nativeElement;
    if (!root) return;
    const focusable = [...root.querySelectorAll<HTMLElement>('button, input, select, textarea, [href]')]
      .filter(el => !el.hasAttribute('disabled'));
    if (!focusable.length) return;
    const first = focusable[0], last = focusable[focusable.length - 1];
    const e = event as KeyboardEvent;
    if (e.shiftKey && document.activeElement === first) { last.focus(); e.preventDefault(); }
    else if (!e.shiftKey && document.activeElement === last) { first.focus(); e.preventDefault(); }
  }

  private done(message: string, keepOpen = false): void {
    this.saving.set(false);
    if (!keepOpen) this.close();
    this.showToast(message);
  }

  private fail(message: string): void {
    this.saving.set(false);
    this.dialogError.set(message);
  }

  private showToast(message: string): void {
    clearTimeout(this.toastTimer);
    this.toast.set(message);
    this.toastTimer = setTimeout(() => this.toast.set(''), 4000);
  }

  copy(text: string): void {
    navigator.clipboard?.writeText(text).then(() => this.copied.set(true), () => undefined);
  }

  // ---------- data ----------
  private loadCenterData(): void {
    this.api.get<{ items: Specialist[] }>('/specialists', {
      centerId: this.centerId(), page: 1, pageSize: 100
    }).subscribe({
      next: response => this.specialists.set(response.items),
      error: () => this.pageError.set('تعذر تحميل قائمة الأخصائيين.')
    });
    this.api.get<Service[]>(`/centers/${this.centerId()}/services`).subscribe({
      next: services => this.services.set(services),
      error: () => this.pageError.set('تعذر تحميل قائمة الخدمات.')
    });
  }

  private loadParents(): void {
    this.api.get<ParentAccount[]>('/center-admin/parents').subscribe({
      next: parents => this.parents.set(parents),
      error: () => this.pageError.set('تعذر تحميل قائمة أولياء الأمور.')
    });
  }

  // ---------- post ----------
  selectPostImage(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.postImage.set(null);
    if (!file) return;

    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > 5 * 1024 * 1024) {
      input.value = '';
      this.dialogError.set('اختر صورة بصيغة JPEG أو PNG أو WebP وحجم لا يتجاوز 5 ميجابايت.');
      return;
    }

    this.dialogError.set('');
    this.postImage.set(file);
  }

  createPost(imageInput: HTMLInputElement): void {
    if (this.postForm.invalid) return;
    const values = this.postForm.getRawValue();
    const formData = new FormData();
    formData.append('text', values.text);
    formData.append('whatsappNumber', values.whatsappNumber);
    const image = this.postImage();
    if (image) formData.append('image', image, image.name);

    this.saving.set(true);
    this.dialogError.set('');
    this.api.post('/center-admin/posts', formData).subscribe({
      next: () => {
        this.postForm.reset();
        this.postImage.set(null);
        imageInput.value = '';
        this.done('تم نشر المنشور بنجاح.');
      },
      error: (error: HttpErrorResponse) => {
        const code = error.error?.code;
        this.fail(code === 'INVALID_WHATSAPP_NUMBER'
          ? 'أدخل رقم واتساب صحيحًا بالصيغة الدولية.'
          : code === 'UNSUPPORTED_POST_IMAGE'
            ? 'محتوى الصورة غير صالح أو صيغتها غير مدعومة.'
            : 'تعذر نشر المنشور. تحقق من النص والصورة وحاول مرة أخرى.');
      }
    });
  }

  // ---------- parent ----------
  createParent(): void {
    if (this.parentForm.invalid) return;
    this.saving.set(true);
    this.dialogError.set('');
    this.api.post<ProvisionedAccount>('/center-admin/parents', this.parentForm.getRawValue()).subscribe({
      next: account => {
        this.createdParent.set(account);
        this.parents.update(list => [...list, account].sort((a, b) => a.fullName.localeCompare(b.fullName, 'ar')));
        this.parentForm.reset();
        // Stay open: the temporary password is shown only once, in the dialog.
        this.done('تم إنشاء حساب ولي الأمر.', true);
      },
      error: () => this.fail('تعذر إنشاء الحساب. تحقق من البريد الإلكتروني وحاول مجددًا.')
    });
  }

  // ---------- child ----------
  loadChildrenForParent(): void {
    this.linkedChildren.set([]);
    const parentId = this.childForm.controls.parentId.value;
    if (!parentId) return;
    this.api.get<Child[]>(`/center-admin/parents/${parentId}/children`).subscribe({
      next: children => this.linkedChildren.set(children),
      error: () => this.dialogError.set('تعذر تحميل أطفال ولي الأمر.')
    });
  }

  createChild(): void {
    if (this.childForm.invalid) return;
    const value = this.childForm.getRawValue();
    this.saving.set(true);
    this.dialogError.set('');
    this.api.post<Child>(
      `/center-admin/parents/${value.parentId}/children`,
      {
        fullName: value.fullName,
        dateOfBirth: value.dateOfBirth,
        gender: Number(value.gender),
        profilePictureUrl: null,
        parentNotes: null,
        medicalHistory: null,
        consentAccepted: value.consentAccepted,
        preferredLanguage: 'ar'
      }
    ).subscribe({
      next: child => {
        this.linkedChildren.update(list => [...list, child]);
        this.childForm.patchValue({ fullName: '', dateOfBirth: '', gender: 0, consentAccepted: false });
        this.done('تمت إضافة الطفل وربطه بولي الأمر.');
      },
      error: (error: HttpErrorResponse) => {
        const code = error.error?.code;
        this.fail(code === 'CHILD_CONSENT_REQUIRED'
          ? 'يجب توثيق موافقة ولي الأمر قبل إضافة الطفل.'
          : code === 'CHILD_NAME_REQUIRED'
            ? 'يرجى إدخال اسم الطفل.'
            : code === 'INVALID_CHILD_DATE_OF_BIRTH'
              ? 'يجب أن يكون تاريخ الميلاد قبل اليوم.'
              : code
                ? `تعذر إضافة الطفل (رمز الخطأ: ${code}).`
                : 'تعذر إضافة الطفل. تحقق من البيانات وحاول مجددًا.');
      }
    });
  }

  // ---------- specialist ----------
  createSpecialist(): void {
    if (this.specialistForm.invalid || !this.centerId()) return;
    const value = this.specialistForm.getRawValue();
    this.saving.set(true);
    this.dialogError.set('');
    this.api.post<{ specialist: Specialist; account: ProvisionedAccount }>(
      `/center-admin/${this.centerId()}/specialists`,
      {
        ...value,
        specializations: value.specializations.split(',').map(item => item.trim()).filter(Boolean)
      }
    ).subscribe({
      next: result => {
        this.createdSpecialist.set(result.account);
        this.specialists.update(list => [...list, result.specialist]);
        this.specialistForm.reset({
          fullName: '', email: '', phoneNumber: '', qualifications: '', experienceYears: 0,
          biographyAr: '', biographyEn: '', specializations: '', sessionDurationMinutes: 45, sessionPrice: 0
        });
        this.done('تم إنشاء حساب الأخصائي وإضافته إلى المركز.', true);
      },
      error: () => this.fail('تعذر إضافة الأخصائي. تحقق من البيانات والبريد الإلكتروني.')
    });
  }

  // ---------- service ----------
  createService(): void {
    if (this.serviceForm.invalid || !this.centerId()) return;
    this.saving.set(true);
    this.dialogError.set('');
    this.api.post<Service>(`/center-admin/${this.centerId()}/services`, this.serviceForm.getRawValue()).subscribe({
      next: service => {
        this.services.update(list => [...list, service]);
        this.serviceForm.reset({ nameAr: '', nameEn: '', durationMinutes: 45, price: 0 });
        this.done('تمت إضافة الخدمة.');
      },
      error: () => this.fail('تعذر إضافة الخدمة. تحقق من الاسم والمدة والسعر.')
    });
  }

  // ---------- schedule ----------
  saveSchedule(): void {
    if (this.scheduleForm.invalid) return;
    const value = this.scheduleForm.getRawValue();
    if (value.endTime <= value.startTime) {
      this.dialogError.set('يجب أن يكون وقت الانتهاء بعد وقت البداية.');
      return;
    }
    this.saving.set(true);
    this.dialogError.set('');
    this.api.put<SpecialistSchedule>(
      `/center-admin/schedules/${value.specialistId}`,
      {
        dayOfWeek: Number(value.dayOfWeek),
        startTime: `${value.startTime}:00`,
        endTime: `${value.endTime}:00`,
        bufferMinutes: value.bufferMinutes
      }
    ).subscribe({
      next: () => this.done('تم حفظ جدول عمل الأخصائي.'),
      error: (error: HttpErrorResponse) => {
        const code = error.error?.code;
        this.fail(code === 'INVALID_SCHEDULE_TIME'
          ? 'يجب أن يكون وقت الانتهاء بعد وقت البداية.'
          : code === 'INVALID_DAY_OF_WEEK'
            ? 'اليوم المحدد غير صالح.'
            : code === 'SPECIALIST_NOT_FOUND'
              ? 'تعذر العثور على الأخصائي المحدد.'
              : code === 'CENTER_ACCESS_DENIED'
                ? 'ليس لديك صلاحية تعديل جدول هذا الأخصائي.'
                : 'تعذر حفظ الجدول. تحقق من بيانات الجدول وحاول مرة أخرى.');
      }
    });
  }

  // ---------- appointment ----------
  loadAppointmentChildren(): void {
    this.appointmentChildren.set([]);
    this.appointmentForm.patchValue({ childId: '', startAtUtc: '' });
    const parentId = this.appointmentForm.controls.parentId.value;
    if (!parentId) return;
    this.api.get<Child[]>(`/center-admin/parents/${parentId}/children`).subscribe({
      next: children => this.appointmentChildren.set(children),
      error: () => this.dialogError.set('تعذر تحميل أطفال ولي الأمر.')
    });
  }

  loadSlots(): void {
    this.availableSlots.set([]);
    this.appointmentForm.controls.startAtUtc.setValue('');
    const value = this.appointmentForm.getRawValue();
    if (!value.specialistId || !value.serviceId || !value.date) return;
    this.slotsLoading.set(true);
    this.api.post<Slot[]>('/appointments/available-slots', {
      specialistId: value.specialistId,
      serviceId: value.serviceId,
      date: value.date
    }).subscribe({
      next: slots => { this.availableSlots.set(slots); this.slotsLoading.set(false); },
      error: () => { this.slotsLoading.set(false); this.dialogError.set('تعذر تحميل الأوقات المتاحة.'); }
    });
  }

  pickSlot(slot: Slot): void {
    this.appointmentForm.controls.startAtUtc.setValue(slot.startAtUtc);
  }

  slotLabel(slot: Slot): string { return fmtSlot.format(new Date(slot.startAtUtc)); }

  scheduleAppointment(): void {
    if (this.appointmentForm.invalid) return;
    const value = this.appointmentForm.getRawValue();
    this.saving.set(true);
    this.dialogError.set('');
    this.api.post('/center-admin/appointments', {
      parentId: value.parentId,
      appointment: {
        specialistId: value.specialistId,
        serviceId: value.serviceId,
        childId: value.childId,
        roomId: null,
        startAtUtc: value.startAtUtc,
        idempotencyKey: crypto.randomUUID(),
        parentNotes: null
      }
    }).subscribe({
      next: () => {
        this.appointmentForm.patchValue({ startAtUtc: '' });
        this.availableSlots.update(list => list.filter(s => s.startAtUtc !== value.startAtUtc));
        this.done('تم تحديد الموعد، وسيظهر في حساب ولي الأمر والأخصائي.');
      },
      error: () => this.fail('تعذر حفظ الموعد. قد يكون الوقت محجوزًا أو انتهت صلاحيته.')
    });
  }

  // ---------- card summaries ----------
  summary(key: DialogKey): string {
    switch (key) {
      case 'parent': return `${this.parents().length} ولي أمر`;
      case 'specialist': return `${this.specialists().length} أخصائي`;
      case 'service': return `${this.services().length} خدمة`;
      default: return '';
    }
  }

  preview(key: DialogKey): string[] {
    switch (key) {
      case 'specialist': return this.specialists().map(s => s.fullName);
      case 'service': return this.services().map(s => `${s.nameAr} · ${s.durationMinutes} د`);
      default: return [];
    }
  }
}
