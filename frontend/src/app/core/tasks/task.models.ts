export type TaskStatus = 'Todo' | 'InProgress' | 'Done';
export type TaskFocus  = 'Open' | 'Todo' | 'InProgress' | 'Done' | 'Overdue';

export type IsoDate        = string;
export type IsoDateTimeUtc = string;

export interface TaskListOptions {
  pageSizes:       number[];
  defaultPageSize: number;
  maxPageSize:     number;
  statuses:        TaskStatus[];
  focuses:         TaskFocus[];
}

export interface Task {
  id:                 string;
  title:              string;
  description:        string | null;
  status:             TaskStatus;
  startDate:          IsoDate;
  dueDate:            IsoDate | null;
  isOverdue:          boolean;
  allowedTransitions: TaskStatus[];
  createdAtUtc:       IsoDateTimeUtc;
  updatedAtUtc:       IsoDateTimeUtc;
}

export interface PagedResult<T> {
  items:      T[];
  page:       number;
  pageSize:   number;
  totalCount: number;
  totalPages: number;
}

export interface TaskSummary {
  all:        number;
  todo:       number;
  inProgress: number;
  done:       number;
  overdue:    number;
}

export interface CreateTaskRequest {
  title:       string;
  description: string | null;
  dueDate:     IsoDate | null;
  startDate?:  IsoDate | null;
}

export type UpdateTaskRequest = CreateTaskRequest;
