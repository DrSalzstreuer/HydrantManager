import 'maplibre-gl/dist/maplibre-gl.css';
import maplibregl from 'maplibre-gl';
import { createHydrantMarker } from '../components/hydrantMarkerFactory';
import type { HydrantMapPoint } from '../models/hydrantModels';

export interface DotNetObjectRef {
  invokeMethodAsync: (methodName: string, ...args: unknown[]) => Promise<unknown>;
}

export interface HydrantMapHandle {
  map: maplibregl.Map;
  markers: maplibregl.Marker[];
  dotNetRef: DotNetObjectRef;
}

export function mountHydrantMap(
  container: HTMLElement,
  dotNetRef: DotNetObjectRef,
  initialPoints: HydrantMapPoint[]
): HydrantMapHandle {
  const map = new maplibregl.Map({
    container,
    style: 'https://tiles.openfreemap.org/styles/liberty',
    center: [13.404954, 52.520008],
    zoom: 13.5
  });

  map.addControl(new maplibregl.NavigationControl(), 'bottom-right');
  map.addControl(
    new maplibregl.GeolocateControl({
      positionOptions: { enableHighAccuracy: true },
      trackUserLocation: true
    }),
    'bottom-right'
  );

  const handle: HydrantMapHandle = {
    map,
    markers: [],
    dotNetRef
  };

  map.on('load', () => {
    updateHydrantMarkers(handle, initialPoints);
  });

  return handle;
}

export function updateHydrantMarkers(handle: HydrantMapHandle, points: HydrantMapPoint[]): void {
  for (const marker of handle.markers) {
    marker.remove();
  }
  handle.markers.length = 0;

  for (const point of points) {
    const marker = createHydrantMarker(point, (hydrantId) => {
      void handle.dotNetRef.invokeMethodAsync('OnHydrantSelected', hydrantId);
    });
    marker.addTo(handle.map);
    handle.markers.push(marker);
  }
}

export function disposeHydrantMap(handle: HydrantMapHandle): void {
  for (const marker of handle.markers) {
    marker.remove();
  }
  handle.markers.length = 0;
  handle.map.remove();
}
