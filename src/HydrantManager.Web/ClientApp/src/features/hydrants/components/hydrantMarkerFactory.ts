import maplibregl from 'maplibre-gl';
import { HYDRANT_STATUS_LABELS, type HydrantMapPoint } from '../models/hydrantModels';

export function createHydrantMarker(
  point: HydrantMapPoint,
  onSelect: (hydrantId: string) => void
): maplibregl.Marker {
  const el = document.createElement('button');
  el.type = 'button';
  el.className = `hm-hydrant-marker hm-hydrant-marker--status-${point.status}${
    point.assignedToCurrentUserToday ? ' hm-hydrant-marker--assigned' : ''
  }`;
  el.title = `${point.number} · ${HYDRANT_STATUS_LABELS[point.status]}`;
  el.setAttribute('aria-label', `Hydrant ${point.number}`);
  el.addEventListener('click', () => {
    onSelect(point.id);
  });

  return new maplibregl.Marker({ element: el }).setLngLat([point.longitude, point.latitude]);
}
