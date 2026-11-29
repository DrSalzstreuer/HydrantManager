import { httpClient } from '@core/http';
import type { AssignedRoute } from '../models/routeModels';

export const routesApi = {
  async getMyToday(): Promise<AssignedRoute[]> {
    const { data } = await httpClient.get<AssignedRoute[]>('/api/routes/my-today');
    return data;
  }
};
