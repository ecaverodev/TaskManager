import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { Task } from '../../core/tasks/task.models';
import { TasksStore } from '../../core/tasks/tasks.store';
import { TaskFormComponent } from './task-form.component';

function buildTask(overrides: Partial<Task> = {}): Task {
  return {
    id:                 't1',
    title:              'Weekly report',
    description:        'Send to the team',
    status:             'Done',
    startDate:          '2026-01-05',
    dueDate:            '2026-01-09',
    isOverdue:          false,
    allowedTransitions: ['InProgress'],
    createdAtUtc:       '2026-01-05T08:00:00Z',
    updatedAtUtc:       '2026-01-09T08:00:00Z',
    ...overrides,
  };
}

function startOfToday(): Date {
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  return today;
}

describe('TaskFormComponent', () => {
  let fixture: ComponentFixture<TaskFormComponent>;
  let store: jasmine.SpyObj<TasksStore>;

  beforeEach(() => {
    store = jasmine.createSpyObj<TasksStore>('TasksStore', ['create', 'update']);
    store.create.and.callFake(async (request) => buildTask({ id: 'new', status: 'Todo', title: request.title }));
    TestBed.configureTestingModule({
      imports:   [TaskFormComponent],
      providers: [provideTranslateService(), { provide: TasksStore, useValue: store }],
    });
    fixture = TestBed.createComponent(TaskFormComponent);
  });

  describe('duplicate (taskToDuplicate)', () => {
    beforeEach(() => {
      fixture.componentRef.setInput('taskToDuplicate', buildTask());
      fixture.detectChanges();
    });

    it('copies title and description, starts today and leaves the due date empty', () => {
      const formValue = fixture.componentInstance.form.getRawValue();
      expect(formValue.title).toBe('Weekly report');
      expect(formValue.description).toBe('Send to the team');
      expect(formValue.startDate).toEqual(startOfToday());
      expect(formValue.dueDate).toBeNull();
      expect(fixture.componentInstance.isEditing()).toBeFalse();
    });

    it('saves as a NEW task (create, never update), with the dates the user picked', async () => {
      const form = fixture.componentInstance.form;
      form.patchValue({ title: 'Weekly report (Feb)', startDate: new Date(2030, 0, 10), dueDate: new Date(2030, 0, 14) });

      await fixture.componentInstance.submit();

      expect(store.update).not.toHaveBeenCalled();
      expect(store.create).toHaveBeenCalledWith({
        title:       'Weekly report (Feb)',
        description: 'Send to the team',
        startDate:   '2030-01-10',
        dueDate:     '2030-01-14',
      });
    });
  });

  it('a plain "new task" starts empty, today, with no due date', () => {
    fixture.detectChanges();
    const formValue = fixture.componentInstance.form.getRawValue();
    expect(formValue.title).toBe('');
    expect(formValue.startDate).toEqual(startOfToday());
    expect(formValue.dueDate).toBeNull();
  });
});
