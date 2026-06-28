import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { timer, switchMap, catchError, of } from 'rxjs';
import { ApiService } from '../api.service';

/**
 * The "NoSQL" tab: shows the actual documents stored in LiteDB, grouped by
 * collection, as formatted JSON. This makes the document model tangible -
 * charge points with embedded connectors, transactions with embedded meter
 * values, and an append-only message-log collection.
 */
@Component({
  selector: 'app-nosql',
  templateUrl: './nosql.html',
  styleUrl: './nosql.scss',
})
export class NoSql {
  private api = inject(ApiService);
  private poll = timer(0, 3000); // refresh every 3s

  chargePoints = toSignal(
    this.poll.pipe(switchMap(() => this.api.dbChargePoints().pipe(catchError(() => of([]))))),
    { initialValue: [] as unknown[] },
  );
  transactions = toSignal(
    this.poll.pipe(switchMap(() => this.api.dbTransactions().pipe(catchError(() => of([]))))),
    { initialValue: [] as unknown[] },
  );
  messageLog = toSignal(
    this.poll.pipe(switchMap(() => this.api.dbMessageLog(30).pipe(catchError(() => of([]))))),
    { initialValue: [] as unknown[] },
  );

  pretty(value: unknown): string {
    return JSON.stringify(value, null, 2);
  }
}
