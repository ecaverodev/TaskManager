import { Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';
import { toErrorMessage } from '../../core/api-error';
import { DATE_PICKER_DISPLAY_FORMAT, toLocalDate } from '../../core/formatting/date-formats';
import { CreateTaskRequest, IsoDate, Task } from '../../core/tasks/task.models';
import { TasksStore } from '../../core/tasks/tasks.store';

const TITLE_MAX_LENGTH       = 120;
const DESCRIPTION_MAX_LENGTH = 2000;

type TaskTextField = 'title' | 'description';

@Component({
  selector: 'app-task-form',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    DatePickerModule,
    InputTextModule,
    MessageModule,
    TextareaModule,
  ],
  templateUrl: './task-form.component.html',
  styleUrl:    './task-form.component.scss',
})
export class TaskFormComponent implements OnInit {
  private readonly store       = inject(TasksStore);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  readonly taskToEdit      = input<Task | null>(null);
  readonly taskToDuplicate = input<Task | null>(null);
  readonly saved           = output<Task>();
  readonly cancelled       = output<void>();

  readonly datePickerFormat     = DATE_PICKER_DISPLAY_FORMAT;
  readonly titleMaxLength       = TITLE_MAX_LENGTH;
  readonly descriptionMaxLength = DESCRIPTION_MAX_LENGTH;
  readonly isEditing            = computed(() => this.taskToEdit() !== null);
  readonly saving               = signal(false);
  readonly saveError            = signal<string | null>(null);
  private readonly today        = startOfToday();

  readonly form = this.formBuilder.group(
    {
      title:       ['', [Validators.required, Validators.maxLength(TITLE_MAX_LENGTH), notBlank]],
      description: ['', [Validators.maxLength(DESCRIPTION_MAX_LENGTH)]],
      startDate:   this.formBuilder.control<Date>(startOfToday()),
      dueDate:     this.formBuilder.control<Date | null>(null),
    },
    { validators: startNotAfterDue },
  );

  private readonly selectedStartDate = toSignal(this.form.controls.startDate.valueChanges, {
    initialValue: this.form.controls.startDate.value,
  });

  readonly minDueDate = computed(() => {
    const originalDueDate = this.taskToEdit()?.dueDate;
    const keptPastDueDate = originalDueDate ? toLocalDate(originalDueDate) : null;
    const earliestAllowed = keptPastDueDate && keptPastDueDate < this.today ? keptPastDueDate : this.today;
    const startDate       = this.selectedStartDate();
    return startDate && startDate > earliestAllowed ? startDate : earliestAllowed;
  });

  ngOnInit(): void {
    const taskToEdit = this.taskToEdit();
    if (taskToEdit) {
      this.fillFrom(taskToEdit);
      return;
    }
    const taskToDuplicate = this.taskToDuplicate();
    if (taskToDuplicate) this.copyContentWithFreshDates(taskToDuplicate);
  }

  shouldShowError(field: TaskTextField): boolean {
    const control = this.form.controls[field];
    return control.invalid && (control.touched || control.dirty);
  }

  async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.saveError.set(null);

    try {
      const taskToEdit = this.taskToEdit();
      const request    = this.buildRequest();
      const savedTask = taskToEdit
        ? await this.store.update(taskToEdit.id, request)
        : await this.store.create(request);
      this.saved.emit(savedTask);
    } catch (error) {
      this.saveError.set(toErrorMessage(error));
    } finally {
      this.saving.set(false);
    }
  }

  private fillFrom(task: Task): void {
    this.form.setValue({
      title:       task.title,
      description: task.description ?? '',
      startDate:   toLocalDate(task.startDate),
      dueDate:     task.dueDate ? toLocalDate(task.dueDate) : null,
    });
  }

  private copyContentWithFreshDates(task: Task): void {
    this.form.patchValue({ title: task.title, description: task.description ?? '' });
    this.form.markAsDirty();
  }

  private buildRequest(): CreateTaskRequest {
    const formValue = this.form.getRawValue();
    return {
      title:       formValue.title.trim(),
      description: formValue.description.trim() || null,
      startDate:   toIsoDate(formValue.startDate),
      dueDate:     formValue.dueDate ? toIsoDate(formValue.dueDate) : null,
    };
  }
}

function startNotAfterDue(group: AbstractControl): ValidationErrors | null {
  const startDate = group.get('startDate')?.value as Date | null;
  const dueDate   = group.get('dueDate')?.value as Date | null;
  return startDate && dueDate && startDate > dueDate ? { startAfterDue: true } : null;
}

function notBlank(control: { value: string }): ValidationErrors | null {
  return control.value && !control.value.trim() ? { blank: true } : null;
}

function startOfToday(): Date {
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  return today;
}

function toIsoDate(date: Date): IsoDate {
  const twoDigits = (value: number) => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${twoDigits(date.getMonth() + 1)}-${twoDigits(date.getDate())}`;
}
