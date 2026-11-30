import { BaseApiController } from '@core/api';
import { httpClient, type HttpClient } from '@core/http';
import type { AssignedRoute } from '../models/routeModels';

/**
 * Typsicherer API-Controller fuer Wartungsrouten des aktuellen Benutzers.
 */
export class RoutesApiController extends BaseApiController {
  public constructor(basePath = '/api/routes', client: HttpClient = httpClient) {
    super(basePath, client);
  }

  public getMyToday(signal?: AbortSignal): Promise<AssignedRoute[]> {
    return this.get<AssignedRoute[]>('my-today', { signal });
  }
}

export const routesApi = new RoutesApiController();
