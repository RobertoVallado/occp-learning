import { Component, signal } from '@angular/core';
import { Simulator } from './simulator/simulator';
import { Dashboard } from './dashboard/dashboard';
import { NoSql } from './nosql/nosql';

type Tab = 'simulator' | 'dashboard' | 'nosql';

/**
 * Single-screen app with three tabs:
 *   1. Simulator - acts as a charge point (sends OCPP over a WebSocket)
 *   2. Dashboard - checks the functionality (live status, transactions, log)
 *   3. NoSQL     - shows how the data is stored as documents
 *
 * All three components stay mounted; we just toggle visibility, so the
 * simulator's WebSocket and the pollers keep running as you switch tabs.
 */
@Component({
  selector: 'app-root',
  imports: [Simulator, Dashboard, NoSql],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  // Default to the Simulator tab, but allow ?tab=dashboard|nosql deep links.
  tab = signal<Tab>(this.initialTab());
  setTab(t: Tab) { this.tab.set(t); }

  private initialTab(): Tab {
    const t = new URLSearchParams(window.location.search).get('tab');
    return t === 'dashboard' || t === 'nosql' ? t : 'simulator';
  }
}
