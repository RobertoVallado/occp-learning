import { Component, inject } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { timer, switchMap, catchError, of } from 'rxjs';
import { ApiService } from '../api.service';
import { LogEntry } from '../models';

/**
 * The dashboard / functionality-check tab. Polls the REST API every 2 seconds
 * and shows summary cards, charge-point tiles, recent transactions, and a live
 * OCPP message log. This is the "did it work?" view for whatever the Simulator
 * tab sends.
 */
@Component({
  selector: 'app-dashboard',
  imports: [DatePipe, DecimalPipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  private api = inject(ApiService);
  private poll = timer(0, 2000);

  summary = toSignal(
    this.poll.pipe(switchMap(() => this.api.summary().pipe(catchError(() => of(null))))),
    { initialValue: null },
  );
  chargePoints = toSignal(
    this.poll.pipe(switchMap(() => this.api.chargePoints().pipe(catchError(() => of([]))))),
    { initialValue: [] },
  );
  transactions = toSignal(
    this.poll.pipe(switchMap(() => this.api.transactions(25).pipe(catchError(() => of([]))))),
    { initialValue: [] },
  );
  messages = toSignal(
    this.poll.pipe(switchMap(() => this.api.messages(60).pipe(catchError(() => of([]))))),
    { initialValue: [] },
  );

  connectorClass(status: string): string {
    switch (status) {
      case 'Available': return 'on';
      case 'Charging':
      case 'Preparing':
      case 'Finishing': return 'info';
      case 'Faulted': return 'err';
      default: return 'off';
    }
  }

  logClass(log: LogEntry): string {
    if (log.messageType === 4) return 'err';
    return log.direction === 'In' ? 'info' : 'on';
  }

  typeLabel(t: number | null): string {
    switch (t) {
      case 2: return 'CALL';
      case 3: return 'RESULT';
      case 4: return 'ERROR';
      default: return '?';
    }
  }

  kWh(wh: number | null | undefined): number {
    return (wh ?? 0) / 1000;
  }
}
