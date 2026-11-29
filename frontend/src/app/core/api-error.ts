import { HttpErrorResponse } from '@angular/common/http';

const UNEXPECTED_ERROR_MESSAGE   = 'Something went wrong. Please try again.';
const SERVER_UNREACHABLE_MESSAGE = 'Cannot reach the server. Is the API running?';
const NO_RESPONSE_STATUS         = 0;

interface ProblemDetails {
  detail?: string;
  title?:  string;
  errors?: Record<string, string[]>;
}

export function toErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return UNEXPECTED_ERROR_MESSAGE;
  if (error.status === NO_RESPONSE_STATUS) return SERVER_UNREACHABLE_MESSAGE;

  const problem            = error.error as ProblemDetails | null;
  const validationMessages = problem?.errors ? Object.values(problem.errors).flat() : [];
  if (validationMessages.length) return validationMessages.join(' ');
  return problem?.detail ?? problem?.title ?? `Request failed (${error.status}).`;
}
