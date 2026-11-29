import { TestBed } from '@angular/core/testing';
import { ConfirmRequest, ConfirmService } from './confirm.service';

describe('ConfirmService', () => {
  let service: ConfirmService;
  const deleteRequest: ConfirmRequest = {
    header:         'Delete task',
    message:        'Sure?',
    acceptLabel:    'Delete',
    rejectLabel:    'Cancel',
    acceptSeverity: 'danger',
  };

  beforeEach(() => (service = TestBed.inject(ConfirmService)));

  it('shows the request and resolves true on accept', async () => {
    const answer = service.ask(deleteRequest);
    expect(service.pendingRequest()).toEqual(deleteRequest);

    service.accept();

    expect(await answer).toBeTrue();
    expect(service.pendingRequest()).toBeNull();
  });

  it('resolves false on reject (cancel button or closing the drawer)', async () => {
    const answer = service.ask(deleteRequest);
    service.reject();
    expect(await answer).toBeFalse();
  });

  it('a new question cancels the pending one', async () => {
    const firstAnswer  = service.ask(deleteRequest);
    const secondAnswer = service.ask({ ...deleteRequest, message: 'Second?' });

    expect(await firstAnswer).toBeFalse();
    expect(service.pendingRequest()?.message).toBe('Second?');
    service.accept();
    expect(await secondAnswer).toBeTrue();
  });
});
