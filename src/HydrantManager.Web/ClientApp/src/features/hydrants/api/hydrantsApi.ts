import {
  BaseApiController,
  type ApiRequestOptions,
  type DataSourceQueryOptions,
  type DataSourceRequest,
  type DataSourceResult
} from '@core/api';
import { httpClient, type HttpClient } from '@core/http';
import type {
  CreateHydrantPayload,
  HydrantDetail,
  HydrantMapPoint,
  HydrantStatus,
  PatchHydrantPayload,
  UpdateHydrantPayload
} from '../models/hydrantModels';

function normalizeSignalOrOptions(
  signalOrConfig?: AbortSignal | ApiRequestOptions
): ApiRequestOptions | undefined {
  if (!signalOrConfig) {
    return undefined;
  }
  if (signalOrConfig instanceof AbortSignal) {
    return { signal: signalOrConfig };
  }
  return signalOrConfig;
}

/**
 * Typsicherer API-Controller fuer Hydranten-Stammdaten, Kartenpunkte, RFC-7396-PATCH und Telerik-Grids.
 */
export class HydrantsApiController extends BaseApiController {
  public constructor(basePath = '/api/hydrants', client: HttpClient = httpClient) {
    super(basePath, client);
  }

  public getMapPoints(
    onlyMineToday = false,
    status?: HydrantStatus,
    signal?: AbortSignal
  ): Promise<HydrantMapPoint[]> {
    const params: Record<string, string | boolean | number> = { onlyMineToday };
    if (status !== undefined) {
      params.status = status;
    }

    return this.get<HydrantMapPoint[]>('map-points', { params, signal });
  }

  public getById(id: string, signal?: AbortSignal): Promise<HydrantDetail> {
    return this.get<HydrantDetail>(this.buildPath(id), { signal });
  }

  public create(payload: CreateHydrantPayload, config?: ApiRequestOptions): Promise<HydrantDetail> {
    return this.post<HydrantDetail, CreateHydrantPayload>('', payload, config);
  }

  public update(
    id: string,
    payload: UpdateHydrantPayload,
    signalOrConfig?: AbortSignal | ApiRequestOptions
  ): Promise<HydrantDetail> {
    const baseConfig = normalizeSignalOrOptions(signalOrConfig);
    return this.put<HydrantDetail, UpdateHydrantPayload>(
      this.buildPath(id),
      payload,
      this.withIfMatch(payload.expectedRowVersion, baseConfig)
    );
  }

  public patch(
    id: string,
    patch: PatchHydrantPayload,
    rowVersion?: string,
    config?: ApiRequestOptions
  ): Promise<HydrantDetail> {
    return this.patchMerge<HydrantDetail, PatchHydrantPayload>(this.buildPath(id), patch, {
      ...config,
      expectedRowVersion: rowVersion
    });
  }

  public remove(id: string, rowVersion?: string, config?: ApiRequestOptions): Promise<void> {
    return this.delete<void>(this.buildPath(id), {
      ...config,
      expectedRowVersion: rowVersion
    });
  }

  public queryGrid(
    request: DataSourceRequest,
    config?: DataSourceQueryOptions
  ): Promise<DataSourceResult<HydrantDetail>> {
    return this.queryDataSource<HydrantDetail>('grid', request, config);
  }
}

export const hydrantsApi = new HydrantsApiController();
