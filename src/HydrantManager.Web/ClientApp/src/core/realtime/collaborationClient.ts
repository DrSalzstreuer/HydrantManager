import * as signalR from '@microsoft/signalr';

export interface ActiveEditorInfo {
  userName: string;
  startedAtUtc: string;
}

export interface ResourceUpdatedEvent {
  resourceKey: string;
  updatedBy: string;
}

export class CollaborationClient {
  private connection: signalR.HubConnection | null = null;
  private currentResourceKey: string | null = null;

  public async connect(
    onActiveEditorsChanged: (resourceKey: string, editors: ActiveEditorInfo[]) => void,
    onResourceUpdated: (evt: ResourceUpdatedEvent) => void
  ): Promise<void> {
    if (this.connection) {
      return;
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/collaboration')
      .withAutomaticReconnect()
      .build();

    this.connection.on('ActiveEditorsChanged', onActiveEditorsChanged);
    this.connection.on('ResourceUpdated', onResourceUpdated);

    try {
      await this.connection.start();
    } catch {
      // Hub stays optional when offline or unauthenticated
    }
  }

  public async joinResourceEdit(resourceKey: string): Promise<void> {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }

    if (this.currentResourceKey) {
      await this.leaveCurrentEdit();
    }

    this.currentResourceKey = resourceKey;
    await this.connection.invoke('EnterResource', resourceKey);
  }

  public async leaveCurrentEdit(): Promise<void> {
    if (
      !this.connection ||
      this.connection.state !== signalR.HubConnectionState.Connected ||
      !this.currentResourceKey
    ) {
      this.currentResourceKey = null;
      return;
    }

    const key = this.currentResourceKey;
    this.currentResourceKey = null;
    await this.connection.invoke('LeaveResource', key);
  }
}
