'use client';

import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { API_BASE } from './api';
import { getToken } from './auth';

let connection: HubConnection | null = null;
let starting: Promise<void> | null = null;

export async function getHub(): Promise<HubConnection> {
  if (connection && connection.state === HubConnectionState.Connected) return connection;
  if (starting) {
    await starting;
    return connection!;
  }

  connection = new HubConnectionBuilder()
    .withUrl(`${API_BASE}/hubs/activity`, {
      accessTokenFactory: () => getToken() ?? '',
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .configureLogging(LogLevel.Warning)
    .build();

  starting = connection.start();
  try {
    await starting;
  } finally {
    starting = null;
  }
  return connection;
}

export async function stopHub() {
  if (connection) {
    try { await connection.stop(); } catch { /* ignore */ }
    connection = null;
  }
}
