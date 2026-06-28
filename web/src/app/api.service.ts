import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ChargePoint, LogEntry, Summary, Transaction } from './models';

/**
 * Wrapper over the backend REST API. Relative "/api" paths mean the Angular dev
 * proxy forwards them to the .NET app in development, and they hit the same
 * origin in production.
 *
 * Two flavours:
 *   - friendly dashboard views (summary, chargePoints, transactions, messages)
 *   - raw document views (db*) used by the "NoSQL" tab to show how data is stored
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private base = '/api';

  // Dashboard views
  summary(): Observable<Summary> {
    return this.http.get<Summary>(`${this.base}/summary`);
  }
  chargePoints(): Observable<ChargePoint[]> {
    return this.http.get<ChargePoint[]>(`${this.base}/chargepoints`);
  }
  transactions(take = 25): Observable<Transaction[]> {
    return this.http.get<Transaction[]>(`${this.base}/transactions`, { params: { take } });
  }
  messages(take = 60): Observable<LogEntry[]> {
    return this.http.get<LogEntry[]>(`${this.base}/messages`, { params: { take } });
  }

  // Raw document views (the NoSQL tab) - returned as-is from the document store.
  dbChargePoints(): Observable<unknown[]> {
    return this.http.get<unknown[]>(`${this.base}/db/chargepoints`);
  }
  dbTransactions(): Observable<unknown[]> {
    return this.http.get<unknown[]>(`${this.base}/db/transactions`);
  }
  dbMessageLog(take = 30): Observable<unknown[]> {
    return this.http.get<unknown[]>(`${this.base}/db/messageLog`, { params: { take } });
  }
}
