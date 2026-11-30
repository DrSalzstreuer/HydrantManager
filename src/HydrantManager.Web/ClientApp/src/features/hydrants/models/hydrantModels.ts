import type { MergePatch } from '@core/api';

export type HydrantType = 1 | 2 | 3 | 4;
export type HydrantStatus = 1 | 2 | 3 | 4;

export const HYDRANT_STATUS_LABELS: Record<HydrantStatus, string> = {
  1: 'Betriebsbereit',
  2: 'Wartung erforderlich',
  3: 'Defekt',
  4: 'Außer Betrieb'
};

export const HYDRANT_TYPE_LABELS: Record<HydrantType, string> = {
  1: 'Unterflurhydrant',
  2: 'Überflurhydrant',
  3: 'Wandhydrant',
  4: 'Saugstelle'
};

export interface HydrantMapPoint {
  id: string;
  number: string;
  type: HydrantType;
  status: HydrantStatus;
  latitude: number;
  longitude: number;
  street: string | null;
  locationHint: string | null;
  assignedToCurrentUserToday: boolean;
}

export interface HydrantDetail {
  id: string;
  number: string;
  type: HydrantType;
  status: HydrantStatus;
  latitude: number;
  longitude: number;
  nominalDiameterMm: number | null;
  flowRateLitersPerMin: number | null;
  street: string | null;
  locationHint: string | null;
  notes: string | null;
  lastInspectedAtUtc: string | null;
  createdAtUtc: string;
  updatedAtUtc: string | null;
  rowVersion: string;
}

export interface HydrantBaseSnapshot {
  number: string;
  type: HydrantType;
  status: HydrantStatus;
  latitude: number;
  longitude: number;
  nominalDiameterMm: number | null;
  flowRateLitersPerMin: number | null;
  street: string | null;
  locationHint: string | null;
  notes: string | null;
}

export type CreateHydrantPayload = HydrantBaseSnapshot;

export interface UpdateHydrantPayload extends HydrantBaseSnapshot {
  expectedRowVersion: string;
  baseSnapshot?: HydrantBaseSnapshot;
  forceOverwrite?: boolean;
}

export interface PatchHydrantPayload extends MergePatch<HydrantBaseSnapshot> {
  baseSnapshot?: HydrantBaseSnapshot;
  forceOverwrite?: boolean;
}

export function toHydrantSnapshot(hydrant: HydrantDetail): HydrantBaseSnapshot {
  return {
    number: hydrant.number,
    type: hydrant.type,
    status: hydrant.status,
    latitude: hydrant.latitude,
    longitude: hydrant.longitude,
    nominalDiameterMm: hydrant.nominalDiameterMm,
    flowRateLitersPerMin: hydrant.flowRateLitersPerMin,
    street: hydrant.street,
    locationHint: hydrant.locationHint,
    notes: hydrant.notes
  };
}
