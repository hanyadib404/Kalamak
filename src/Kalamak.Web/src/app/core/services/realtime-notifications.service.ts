import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';

@Injectable({ providedIn: 'root' })
export class RealtimeNotificationsService {
  private connection?: signalR.HubConnection;

  connect(accessToken: string): void {
    if (this.connection) return;
    this.connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/notifications', {
        accessTokenFactory: () => accessToken
      })
      .withAutomaticReconnect()
      .build();
    void this.connection.start();
  }

  disconnect(): void {
    if (!this.connection) return;
    void this.connection.stop();
    this.connection = undefined;
  }
}
