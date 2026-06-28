import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

interface LogLine {
  dir: 'sent' | 'recv' | 'info';
  kind?: 'call' | 'result' | 'error';
  text: string;
  time: string;
}

/**
 * An embedded OCPP 1.6-J charge-point simulator. It opens a real browser
 * WebSocket to our .NET server (ws://.../ocpp/{id}, subprotocol "ocpp1.6") and
 * sends the core OCPP messages, so you can drive the backend without any
 * external tool. This is the "charging station" side of the demo.
 */
@Component({
  selector: 'app-simulator',
  imports: [FormsModule],
  templateUrl: './simulator.html',
  styleUrl: './simulator.scss',
})
export class Simulator {
  // --- connection settings (editable in the UI) ---
  wsBase = this.defaultWsBase();
  chargePointId = 'CP001';
  idTag = 'ABC123';
  connectorId = 1;
  vendor = 'OcppLearning';
  model = 'SimulatorV1';

  // --- live state ---
  connected = signal(false);
  log = signal<LogLine[]>([]);
  transactionId = signal<number | null>(null);

  private socket: WebSocket | null = null;
  private msgCounter = 0;
  private pending = new Map<string, string>(); // msgId -> action (to correlate replies)
  private meter = 0;

  // Default WS URL: in dev (Angular on :4200) talk to the .NET app on :5083;
  // when served by the .NET app, reuse the current host.
  private defaultWsBase(): string {
    const loc = window.location;
    if (loc.port === '4200') return 'ws://localhost:5083';
    const proto = loc.protocol === 'https:' ? 'wss:' : 'ws:';
    return `${proto}//${loc.host}`;
  }

  connect() {
    if (this.socket) return;
    const url = `${this.wsBase}/ocpp/${this.chargePointId}`;
    this.info(`connecting to ${url} …`);
    const ws = new WebSocket(url, 'ocpp1.6');
    this.socket = ws;

    ws.onopen = () => {
      this.connected.set(true);
      this.info(`connected (subprotocol: ${ws.protocol || 'none'})`);
      this.bootNotification(); // a real charge point boots immediately on connect
    };
    ws.onmessage = (e) => this.onMessage(e.data);
    ws.onclose = () => { this.connected.set(false); this.socket = null; this.info('disconnected'); };
    ws.onerror = () => this.info('websocket error');
  }

  disconnect() {
    this.socket?.close();
  }

  // --- OCPP actions (each builds a CALL frame and sends it) ---

  bootNotification() {
    this.send('BootNotification', { chargePointVendor: this.vendor, chargePointModel: this.model });
  }
  heartbeat() {
    this.send('Heartbeat', {});
  }
  statusNotification(status: string) {
    this.send('StatusNotification', { connectorId: this.connectorId, status, errorCode: 'NoError' });
  }
  authorize() {
    this.send('Authorize', { idTag: this.idTag });
  }
  startTransaction() {
    this.meter = 0;
    this.send('StartTransaction', {
      connectorId: this.connectorId,
      idTag: this.idTag,
      meterStart: 0,
      timestamp: new Date().toISOString(),
    });
  }
  meterValues() {
    this.meter += 250; // pretend we consumed another 250 Wh
    this.send('MeterValues', {
      connectorId: this.connectorId,
      transactionId: this.transactionId(),
      meterValue: [{
        timestamp: new Date().toISOString(),
        sampledValue: [{ value: String(this.meter), measurand: 'Energy.Active.Import.Register', unit: 'Wh' }],
      }],
    });
  }
  stopTransaction() {
    this.send('StopTransaction', {
      transactionId: this.transactionId(),
      meterStop: this.meter,
      timestamp: new Date().toISOString(),
      reason: 'Local',
    });
    this.transactionId.set(null);
  }
  dataTransfer() {
    this.send('DataTransfer', { vendorId: this.vendor, messageId: 'ping', data: 'hello' });
  }

  // --- frame plumbing ---

  private send(action: string, payload: unknown) {
    if (!this.socket || this.socket.readyState !== WebSocket.OPEN) {
      this.info('not connected'); return;
    }
    const id = `m${++this.msgCounter}`;
    this.pending.set(id, action);
    const frame = JSON.stringify([2, id, action, payload]); // [2,...] = CALL
    this.socket.send(frame);
    this.add({ dir: 'sent', kind: 'call', text: `${action}  ${JSON.stringify(payload)}` });
  }

  private onMessage(raw: string) {
    let arr: any;
    try { arr = JSON.parse(raw); } catch { this.add({ dir: 'recv', kind: 'error', text: raw }); return; }
    const type = arr[0];
    const id = arr[1];
    if (type === 3) {
      // CALLRESULT - capture transactionId when it answers our StartTransaction.
      const action = this.pending.get(id);
      if (action === 'StartTransaction' && arr[2]?.transactionId != null) {
        this.transactionId.set(arr[2].transactionId);
      }
      this.add({ dir: 'recv', kind: 'result', text: `RESULT  ${JSON.stringify(arr[2])}` });
    } else if (type === 4) {
      this.add({ dir: 'recv', kind: 'error', text: `ERROR  ${arr[2]}: ${arr[3]}` });
    } else {
      this.add({ dir: 'recv', text: raw });
    }
    this.pending.delete(id);
  }

  private add(line: Omit<LogLine, 'time'>) {
    const time = new Date().toLocaleTimeString();
    this.log.update(l => [{ ...line, time }, ...l].slice(0, 200)); // newest first, capped
  }
  private info(text: string) { this.add({ dir: 'info', text }); }

  clearLog() { this.log.set([]); }
}
