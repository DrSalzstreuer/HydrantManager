import { httpClient } from '@core/http';
import type {
  HydrantDetail,
  HydrantMapPoint,
  HydrantStatus,
  UpdateHydrantPayload
} from '../models/hydrantModels';

export const hydrantsApi = {
  async getMapPoints(onlyMineToday = false, status?: HydrantStatus): Promise<HydrantMapPoint[]> {
    const params: Record<string, string | boolean | number> = { onlyMineToday };
    if (status !== undefined) {
      params.status = status;
    }
    const { data } = await httpClient.get<HydrantMapPoint[]>('/api/hydrants/map-points', {
      params
    });
    return data;
  },

  async getById(id: string): Promise<HydrantDetail> {
    const { data } = await httpClient.get<HydrantDetail>(`/api/hydrants/${encodeURIComponent(id)}`);
    return data;
  },

  async update(id: string, payload: UpdateHydrantPayload): Promise<HydrantDetail> {
    const { data } = await httpClient.put<HydrantDetail>(
      `/api/hydrants/${encodeURIComponent(id)}`,
      payload
    );
    return data;
  }
};
