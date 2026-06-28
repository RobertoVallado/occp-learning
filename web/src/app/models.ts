// TypeScript shapes mirroring the API DTOs (OcppLearning/Api/ApiDtos.cs).

export interface Summary {
  chargePoints: number;
  online: number;
  activeTransactions: number;
  totalEnergyWh: number;
}

export interface Connector {
  connectorId: number;
  status: string;
  errorCode: string | null;
  updatedAt: string;
}

export interface ChargePoint {
  id: string;
  vendor: string | null;
  model: string | null;
  lastBootAt: string | null;
  lastSeenAt: string;
  online: boolean;
  connectors: Connector[];
}

export interface Transaction {
  id: number;
  chargePointId: string;
  connectorId: number;
  idTag: string | null;
  startedAt: string;
  stoppedAt: string | null;
  meterStart: number;
  meterStop: number | null;
  energyWh: number | null;
  active: boolean;
}

export interface LogEntry {
  id: string;
  chargePointId: string;
  direction: string; // "In" | "Out"
  messageType: number | null; // 2=CALL, 3=CALLRESULT, 4=CALLERROR
  action: string | null;
  timestamp: string;
  payload: string;
}
